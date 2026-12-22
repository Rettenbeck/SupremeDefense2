// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Random;
using SD2.Core.Time;
using SD2.Rules;

namespace SD2.Simulation;

/// <summary>Detached immutable boundary data, no file format or live world reference.
/// The restore factory validates every field and the expected committed hash.</summary>
public sealed class MatchCheckpoint
{
    public MatchCheckpoint(string simulationCompatibilityId, RulesPackage? rules, Tick tick, int ticksPerSecond,
        ulong seed, ulong nextEntityId, RandomStreamState random, IEnumerable<PendingEcho> pending,
        IEnumerable<EntityState> entities, IEnumerable<PlayerWallet> wallets, string stateHash)
    {
        SimulationCompatibilityId = simulationCompatibilityId;
        Rules = rules;
        Tick = tick; TicksPerSecond = ticksPerSecond; Seed = seed; NextEntityId = nextEntityId; Random = random;
        Pending = Array.AsReadOnly(pending.ToArray());
        Entities = Array.AsReadOnly(entities.ToArray());
        Wallets = Array.AsReadOnly(wallets.ToArray());
        StateHash = stateHash;
    }
    public string SimulationCompatibilityId { get; }
    public RulesPackage? Rules { get; }
    public Tick Tick { get; }
    public int TicksPerSecond { get; }
    public ulong Seed { get; }
    public ulong NextEntityId { get; }
    public RandomStreamState Random { get; }
    public IReadOnlyList<PendingEcho> Pending { get; }
    public IReadOnlyList<EntityState> Entities { get; }
    public IReadOnlyList<PlayerWallet> Wallets { get; }
    public string StateHash { get; }
}

public enum CheckpointError { IncompatibleSimulation, InvalidState, HashMismatch }
public sealed class CheckpointException(CheckpointError error, string message) : InvalidOperationException(message)
{
    public CheckpointError Error { get; } = error;
}

public sealed partial class SimulationMatch
{
    /// <summary>Save only a healthy, completed tick. A faulted/disposed match's
    /// last frame is still inspectable, but may not be saved as a live match.</summary>
    public MatchCheckpoint CaptureCheckpoint()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (faulted || stepping) throw new InvalidOperationException("Checkpoint requires a healthy committed boundary.");
        var f = CurrentFrame;
        return new(f.CommandEnabled ? CanonicalState.CommandCompatibilityId :
            f.RulesHash is not null ? CanonicalState.RulesCompatibilityId : CanonicalState.SimulationCompatibilityId,
            Rules, f.Tick, f.TicksPerSecond, f.Seed, f.NextEntityId, f.Random, f.Pending, f.Entities, f.Wallets, f.StateHash);
    }

    /// <summary>New independent world; never mutates an existing match. IDs,
    /// RNG, pending effects, rates and wallets are restored, not re-bootstrapped.
    /// No candidate is returned before the committed hash matches.</summary>
    public static SimulationMatch RestoreCheckpoint(MatchCheckpoint data)
    {
        ArgumentNullException.ThrowIfNull(data);
        bool commands = data.SimulationCompatibilityId == CanonicalState.CommandCompatibilityId;
        bool legacy = data.SimulationCompatibilityId == CanonicalState.SimulationCompatibilityId;
        if (!commands && !legacy && data.SimulationCompatibilityId != CanonicalState.RulesCompatibilityId)
            throw new CheckpointException(CheckpointError.IncompatibleSimulation, "Unknown simulation compatibility ID.");
        var rules = data.Rules;
        if (legacy != (rules is null) || (!commands && rules is not null &&
            rules.Definitions.Any(d => d.InitialWallet is not null || d.Deploy is not null)))
            throw Bad("Rules and simulation compatibility do not agree.");
        if (data.TicksPerSecond <= 0 ||
            data.Random.StreamId != MarkerRandomStream || data.Random.Increment != ((MarkerRandomStream << 1) | 1))
            throw Bad("Invalid tick rate or RNG stream identity.");
        if (data.StateHash is null || data.StateHash.Length != 64 || data.StateHash.Any(c => c is not (>= '0' and <= '9' or >= 'a' and <= 'f')))
            throw Bad("Expected lowercase SHA256 state hash.");

        var rows = new Dictionary<EntityId, EntitySpec>();
        foreach (var row in data.Entities)
        {
            if (row.Id.IsNone || !rows.TryAdd(row.Id, row.Spec)) throw Bad("Invalid or duplicate live entity ID.");
            var s = row.Spec;
            if (s.Motion is { } m &&
                (m.RemainderX <= -data.TicksPerSecond || m.RemainderX >= data.TicksPerSecond ||
                 m.RemainderY <= -data.TicksPerSecond || m.RemainderY >= data.TicksPerSecond))
                throw Bad("Motion remainder outside tick rate.");
            if (legacy)
            {
                if (!s.Definition.IsNone) throw Bad("Legacy state has a definition reference.");
            }
            else
            {
                if (s.Definition.IsNone || !rules!.TryGet(s.Definition, out var definition) ||
                    definition is null || DefinitionBootstrap.MapKind(definition.Kind) != s.Kind)
                    throw Bad("Missing definition or definition role mismatch.");
                if (s.Motion is { EmitEcho: true }) throw Bad("Legacy echo flag in Rules state.");
            }
        }
        var wallets = new Dictionary<EntityId, ResourceAmounts>();
        foreach (var wallet in data.Wallets)
        {
            if (!commands || !rows.TryGetValue(wallet.Player, out var row) || row.Kind != EntityKind.Player ||
                wallet.Balances is null || !wallets.TryAdd(wallet.Player, wallet.Balances))
                throw Bad("Invalid or duplicate wallet owner.");
        }
        if (commands)
            foreach (var (id, s) in rows)
            {
                var initial = rules!.Get(s.Definition).InitialWallet;
                var actual = wallets.GetValueOrDefault(id);
                if ((initial is null) != (actual is null) ||
                    (initial is not null && !initial.Items.Select(x=>x.Resource).SequenceEqual(actual!.Items.Select(x=>x.Resource))))
                    throw Bad("Wallet presence or account IDs do not agree with the definition.");
            }

        EntityId previous = EntityId.None;
        foreach (var intent in data.Pending)
        {
            if (!legacy || data.Tick.Value == ulong.MaxValue || intent.DueTick != data.Tick.Next() ||
                intent.Source <= previous || !rows.TryGetValue(intent.Source, out var s) ||
                s.Kind != EntityKind.Marker || s.Position is null || s.Motion is not { EmitEcho: false })
                throw Bad("Invalid pending echo at committed boundary.");
            previous = intent.Source;
        }
        SimulationWorld world;
        try { world = SimulationWorld.Restore(data.Entities, data.NextEntityId); }
        catch (WorldRuleException ex) { throw Bad("Invalid ECS graph: " + ex.Error + ": " + ex.Message); }
        try
        {
            foreach (var (player, balances) in wallets.OrderBy(x=>x.Key)) world.SetWallet(player, balances);
            var candidate = new SimulationMatch(world, data.Seed, data.TicksPerSecond, rules, commands,
                data.Tick, Pcg32.FromState(data.Random.State, data.Random.Increment), data.Pending.ToArray());
            if (candidate.CurrentFrame.StateHash != data.StateHash)
                throw new CheckpointException(CheckpointError.HashMismatch, "Restored state differs from the stored hash.");
            return candidate;
        }
        catch { world.Dispose(); throw; }
    }
    private static CheckpointException Bad(string message) => new(CheckpointError.InvalidState, message);
}
