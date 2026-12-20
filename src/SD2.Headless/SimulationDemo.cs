// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Simulation;

namespace SD2.Headless;

internal static class SimulationDemo
{
    internal static void Run(ulong seed, TextWriter output)
    {
        static EntityId Id(ulong n) => new(n);
        static Vec2 V(long x, long y) => new(Fixed6.FromInt64(x), Fixed6.FromInt64(y));

        EntityState[] initial =
        [
            new(Id(1), new(EntityKind.Player, Team: Id(2))),
            new(Id(2), new(EntityKind.Team)),
            new(Id(3), new(Ownership: Ownership.Explicit(Id(1)), Position: V(10, 20))),
            new(Id(4), new(EntityKind.Player, Team: Id(2))),
            new(Id(5), new(Ownership: Ownership.Explicit(Id(4)), Position: V(-2, 3)))
        ];
        using var match = SimulationMatch.Start(seed, initial, 6);
        output.WriteLine("Supreme Defense 2 - Simulation Loop (01.3)");
        output.WriteLine("Fixed-tick marker simulation; no tower defense gameplay yet.");
        output.WriteLine("seed=" + seed.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("ticks_per_second=30");
        var s0 = match.CurrentFrame;
        output.WriteLine("state_hash_0=" + s0.StateHash);
        var unauthorized = new DeployMarkerCommand(Id(4), Id(3), Vec2.Zero);
        var deploy = new DeployMarkerCommand(Id(1), Id(3), V(1, 0), EmitEcho: true);
        var deployOther = new DeployMarkerCommand(Id(4), Id(5), Vec2.Zero);

        var gap = match.Step(CommandBatch.Empty(new Tick(2)));
        Check(gap.Error == BatchError.WrongTick && ReferenceEquals(gap.Frame, s0));
        output.WriteLine("malformed_batch=WrongTick,state_unchanged");

        var first = match.Step(new(new Tick(1),
            [new(1, unauthorized), new(2, deploy), new(3, deploy), new(4, deployOther)]));
        Check(first.Committed && first.Commands.Select(c => c.Error).SequenceEqual(
            new[] { CommandError.Unauthorized, CommandError.None, CommandError.SourceAlreadyUsed, CommandError.None }));
        Check(first.Commands[1].Entity == Id(6) && first.Commands[3].Entity == Id(7));
        Check(first.Frame.TryInspect(Id(6), out var marker) && marker.Spec.Motion is not null &&
              marker.Spec.Position != V(11, 20));
        Check(first.Frame.Pending.SequenceEqual(new[] { new PendingEcho(new Tick(2), Id(6)) }) &&
              !first.Frame.TryInspect(Id(8), out _));
        output.WriteLine("commands_tick_1=Unauthorized,Applied:6,SourceAlreadyUsed,Applied:7");
        output.WriteLine("marker_6_after_tick_1=" + PositionText(marker.Spec.Position!.Value));
        output.WriteLine("pending_tick_2=echo:6");
        output.WriteLine("state_hash_1=" + first.Frame.StateHash);

        var second = match.Step(CommandBatch.Empty(new Tick(2)));
        Check(second.Committed && second.System.Count == 1 && second.System[0].Succeeded &&
              second.System[0].Entity == Id(8) && second.Frame.TryInspect(Id(8), out var echo) &&
              echo.Spec.Position == marker.Spec.Position && echo.Spec.Motion is null &&
              second.Frame.Pending.Count == 0);
        output.WriteLine("system_tick_2=echo:6,spawned:8");
        output.WriteLine("state_hash_2=" + second.Frame.StateHash);

        for (ulong tick = 3; tick <= 600; tick++)
        {
            var step = match.Step(CommandBatch.Empty(new Tick(tick)));
            Check(step.Committed);
            if (tick == 30) output.WriteLine("state_hash_30=" + step.Frame.StateHash);
        }
        var final = match.CurrentFrame;
        Check(final.Tick.Value == 600 && final.NextEntityId == 9 && final.Entities.Count == 8);
        Check(final.TryInspect(Id(6), out var lastMarker) && lastMarker.Spec.Motion is { });
        var motion = lastMarker.Spec.Motion!.Value;
        Check(motion.RemainderX == 0 && motion.RemainderY == 0 &&
              lastMarker.Spec.Position == V(11, 20) + motion.VelocityPerSecond * Fixed6.FromInt64(20));
        Check(first.Frame.TryInspect(Id(6), out var stillFirst) && stillFirst == marker &&
              s0.Entities.Count == 5 && s0.Tick == Tick.Zero);
        var diffs = CanonicalState.Diff(first.Frame, final);
        Check(diffs.Any(d => d.Path == "entities[6].sd2.position.x.raw"));
        output.WriteLine("completed_ticks=" + final.Tick);
        output.WriteLine("simulated_seconds=20");
        output.WriteLine("entities=" + final.Entities.Count.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("next_entity_id=" + final.NextEntityId.ToString(CultureInfo.InvariantCulture));
        output.WriteLine("marker_6_after_tick_600=" + PositionText(lastMarker.Spec.Position!.Value));
        output.WriteLine("remainder=0,0");
        output.WriteLine("immutable_frame=ok");
        output.WriteLine("field_diff=entities[6].sd2.position.x.raw");
        output.WriteLine("state_hash_600=" + final.StateHash);
        output.WriteLine("SD2_SIM_PASS");
    }

    private static string PositionText(Vec2 value) => value.X + "," + value.Y;

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Simulation fixture invariant failed.");
    }
}
