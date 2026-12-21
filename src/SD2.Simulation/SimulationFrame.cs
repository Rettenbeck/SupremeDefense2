// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Time;

namespace SD2.Simulation;

public readonly record struct RandomStreamState(ulong StreamId, ulong State, ulong Increment);

/// <summary>Detached, immutable, committed boundary snapshot. No Arch handle,
/// mutable component reference, observer state or wall-time crosses this boundary.</summary>
public sealed class SimulationFrame
{
    internal SimulationFrame(Tick tick, int ticksPerSecond, ulong seed, ulong nextEntityId,
        RandomStreamState random, PendingEcho[] pending, EntityState[] entities, string? rulesHash = null, bool commandEnabled = false, PlayerWallet[]? wallets = null)
    {
        Tick = tick;
        TicksPerSecond = ticksPerSecond;
        Seed = seed;
        NextEntityId = nextEntityId;
        Random = random;
        RulesHash = rulesHash;
        CommandEnabled = commandEnabled;
        Wallets = Array.AsReadOnly(wallets ?? []);
        // Match passes newly allocated owned arrays; no other writer retains them.
        Pending = Array.AsReadOnly(pending);
        Entities = Array.AsReadOnly(entities);
        StateHash = CanonicalState.Hash(this);
    }

    public Tick Tick { get; }
    public int TicksPerSecond { get; }
    public ulong Seed { get; }
    public ulong NextEntityId { get; }
    public RandomStreamState Random { get; }
    // Null only for legacy Foundation diagnostics.
    public string? RulesHash { get; }
    public bool CommandEnabled { get; }
    public IReadOnlyList<PlayerWallet> Wallets { get; }
    public IReadOnlyList<PendingEcho> Pending { get; }
    public IReadOnlyList<EntityState> Entities { get; }
    public string StateHash { get; }

    public bool TryInspect(EntityId id, out EntityState state)
    {
        int lo = 0, hi = Entities.Count - 1;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            var candidate = Entities[mid];
            if (candidate.Id == id) { state = candidate; return true; }
            if (candidate.Id < id) lo = mid + 1;
            else hi = mid - 1;
        }
        state = default;
        return false;
    }
}
