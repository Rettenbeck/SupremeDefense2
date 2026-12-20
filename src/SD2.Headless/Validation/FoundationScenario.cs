// SPDX-License-Identifier: Apache-2.0
using System.Security.Cryptography;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Simulation;

namespace SD2.Headless.Validation;

// Diagnostic fixture only. Every state transition uses the real production
// SimulationMatch; no parallel simulation or gameplay system is introduced.
internal static class FoundationScenario
{
    internal const int ChainAgents = 64, ChainTicks = 600, Warmup = 90, Samples = 300;
    internal const ulong DefaultSeed = 42, AlternateSeed = 99;
    private static EntityId Id(ulong n) => new(n);
    private static Vec2 Raw(long x, long y) => new(new Fixed6(x), new Fixed6(y));
    private static Vec2 Units(long x, long y) => new(Fixed6.FromInt64(x), Fixed6.FromInt64(y));

    internal static SimulationMatch Start(int agents, ulong seed, bool reverse)
    {
        EntityState[] initial = new EntityState[agents + 7];
        initial[0] = new(Id(1), new(EntityKind.Team));
        initial[1] = new(Id(2), new(EntityKind.Player, Team: Id(1)));
        initial[2] = new(Id(3), new(EntityKind.Player, Team: Id(1)));
        initial[3] = new(Id(4), new(EntityKind.Tower, Ownership: Ownership.Explicit(Id(2)),
            Position: Units(100, 200), Target: Id(8)));
        initial[4] = new(Id(5), new(EntityKind.Weapon, Parent: Id(4), Ownership: Ownership.Inherited, Target: Id(8)));
        initial[5] = new(Id(6), new(EntityKind.Projectile, Ownership: Ownership.Explicit(Id(2)),
            Target: Id(8), Attribution: new(Id(5), Id(2), Id(1)), Position: Units(101, 200)));
        initial[6] = new(Id(7), new(EntityKind.Tower, Ownership: Ownership.Explicit(Id(3)), Position: Units(300, 400)));
        for (int i = 0; i < agents; i++)
            initial[i + 7] = new(Id((ulong)i + 8), Agent(i));
        if (reverse) Array.Reverse(initial);
        return SimulationMatch.Start(seed, initial, (ulong)initial.Length + 1);
    }

    private static EntitySpec Agent(int index)
    {
        int sign = index % 2 == 0 ? 1 : -1;
        return new(Ownership: Ownership.Explicit(Id(3)), Target: Id(4),
            Position: Units(1000 + index % 128 * 3, 1000 + index / 128 * 3),
            Motion: new(Raw(sign * (1_000_001 + index % 29), -sign * (1_000_001 + index % 23))));
    }

    // One deterministic typed input cycle every simulated second. The first
    // valid deploy wins, RNG is used once, its echo is due at the next tick,
    // both entities are removed at the third tick. No persistent growth.
    internal static CommandBatch Batch(int agents, int tick, bool perturb = false)
    {
        int phase = (tick - 1) % 30 + 1;
        var marker = Id((ulong)(agents + 8 + 2 * ((tick - 1) / 30)));
        var t = new Tick((ulong)tick);
        if (phase == 1)
        {
            var deploy = new DeployMarkerCommand(Id(2), Id(4), Raw(1_000_000 + (perturb ? 1 : 0), 0), EmitEcho: true);
            return new(t, [new(1, new DeployMarkerCommand(Id(3), Id(4), Vec2.Zero)),
                new(2, deploy), new(3, deploy)]);
        }
        if (phase == 3)
            return new(t, [new(1, new RemoveMarkerCommand(Id(2), marker)),
                new(2, new RemoveMarkerCommand(Id(2), Id(marker.Value + 1)))]);
        return CommandBatch.Empty(t);
    }

    internal static void CheckStep(StepResult step, int agents, int tick)
    {
        int phase = (tick - 1) % 30 + 1;
        ulong marker = (ulong)(agents + 8 + 2 * ((tick - 1) / 30));
        int extra = phase == 1 ? 1 : phase == 2 ? 2 : 0;
        Check(step.Committed && step.Frame.Tick.Value == (ulong)tick &&
              step.Frame.Entities.Count == agents + 7 + extra &&
              step.Frame.NextEntityId == marker + (ulong)(phase == 1 ? 1 : 2), "tick/count/allocator");
        if (phase == 1)
        {
            Check(step.Commands.Count == 3 && step.Commands[0].Error == CommandError.Unauthorized &&
                  step.Commands[1] == new CommandReceipt(2, CommandError.None, Id(marker)) &&
                  step.Commands[2].Error == CommandError.SourceAlreadyUsed && step.System.Count == 0 &&
                  step.Frame.Pending.Count == 1 && step.Frame.Pending[0] == new PendingEcho(new Tick((ulong)tick + 1), Id(marker)),
                  "deploy receipts/pending");
        }
        else if (phase == 2)
        {
            Check(step.Commands.Count == 0 && step.System.Count == 1 && step.System[0].Succeeded &&
                  step.System[0].Intent == new PendingEcho(new Tick((ulong)tick), Id(marker)) &&
                  step.System[0].Entity == Id(marker + 1) && step.Frame.Pending.Count == 0, "echo receipt");
        }
        else if (phase == 3)
        {
            Check(step.Commands.Count == 2 && step.Commands[0] == new CommandReceipt(1, CommandError.None, Id(marker)) &&
                  step.Commands[1] == new CommandReceipt(2, CommandError.None, Id(marker + 1)) &&
                  step.System.Count == 0 && step.Frame.Pending.Count == 0, "remove receipts");
        }
        else
            Check(step.Commands.Count == 0 && step.System.Count == 0 && step.Frame.Pending.Count == 0, "empty tick");
    }

    // Independent closed-form endpoint check (not the movement system or
    // RateAccumulator). This also verifies no agent was lost/reidentified.
    internal static void CheckAgents(SimulationFrame frame, int agents)
    {
        for (int i = 0; i < agents; i++)
        {
            var start = Agent(i);
            var position = start.Position!.Value;
            var motion = start.Motion!.Value;
            long rx = checked(motion.VelocityPerSecond.X.Raw * (long)frame.Tick.Value);
            long ry = checked(motion.VelocityPerSecond.Y.Raw * (long)frame.Tick.Value);
            var expected = start with
            {
                Position = Raw(position.X.Raw + rx / 30, position.Y.Raw + ry / 30),
                Motion = motion with { RemainderX = (int)(rx % 30), RemainderY = (int)(ry % 30) }
            };
            Check(frame.TryInspect(Id((ulong)i + 8), out var state) && state.Spec == expected, "agent endpoint");
        }
    }

    internal static void Check(bool success, string detail)
    {
        if (!success) throw new InvalidOperationException("Foundation validation failed: " + detail);
    }
}

// Digest of the concatenation of the raw 32-byte state hashes S0 through SN
// (not a hash of text/line endings). This is validation evidence, not replay data.
internal sealed class ChainDigest : IDisposable
{
    private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    internal void Add(SimulationFrame frame) => hash.AppendData(Convert.FromHexString(frame.StateHash));
    internal string Finish() => Convert.ToHexStringLower(hash.GetHashAndReset());
    public void Dispose() => hash.Dispose();
}
