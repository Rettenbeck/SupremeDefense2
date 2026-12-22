// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Random;
using SD2.Core.Time;
using SD2.Rules;

namespace SD2.Simulation;

/// <summary>One authoritative single-writer match. Only a sealed batch advances the
/// simulation, exactly one tick. No timers, wall clock, network or rendering.</summary>
public sealed partial class SimulationMatch : IDisposable
{
    public const ulong MarkerRandomStream = 1;
    private readonly SimulationWorld world;
    private readonly int ticksPerSecond;
    private readonly ulong seed;
    private Pcg32 random;
    private PendingEcho[] pending = [];
    private bool disposed, faulted, stepping;

    private SimulationMatch(SimulationWorld world, ulong seed, int ticksPerSecond, RulesPackage? rules = null, bool commandEnabled = false,
        Tick tick = default, Pcg32? restoredRandom = null, PendingEcho[]? restoredPending = null)
    {
        this.world = world;
        this.seed = seed;
        this.ticksPerSecond = ticksPerSecond;
        Rules = rules;
        CommandEnabled = commandEnabled;
        random = restoredRandom ?? new Pcg32(seed, MarkerRandomStream);
        pending = restoredPending ?? [];
        CurrentFrame = Capture(tick);
    }

    // S0 bootstrap: copy the caller's explicit entities and validate them before
    // creating the privately owned world. This is not a full match restore API.
    public static SimulationMatch Start(ulong seed, IEnumerable<EntityState> initial,
        ulong nextEntityId, int ticksPerSecond = RateAccumulator.DefaultTicksPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        ArgumentNullException.ThrowIfNull(initial);
        var rows = initial.ToArray();
        foreach (var row in rows)
        {
            if (!row.Spec.Definition.IsNone)
                throw new ArgumentException("Definition references require a Rules-bound match.", nameof(initial));
            if (row.Spec.Motion is { } m)
            {
                _ = new RateAccumulator(ticksPerSecond, m.RemainderX);
                _ = new RateAccumulator(ticksPerSecond, m.RemainderY);
            }
        }

        var world = SimulationWorld.Restore(rows, nextEntityId);
        try { return new(world, seed, ticksPerSecond); }
        catch { world.Dispose(); throw; }
    }

    /// <summary>Bind the immutable effective rules before constructing S0. Only
    /// validated definition-derived entities enter this match. With the new
    /// action or wallet components, use the commands compatibility version.</summary>
    public static SimulationMatch StartFromRules(ulong seed, RulesPackage rules,
        IEnumerable<DefinitionSpawn> roots, int ticksPerSecond = RateAccumulator.DefaultTicksPerSecond)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return StartDefined(seed, rules, roots, ticksPerSecond,
            rules.Definitions.Any(d => d.InitialWallet is not null || d.Deploy is not null));
    }

    // Explicit command compatibility for Session and future replay, even when
    // the selected package contains no action (then all deploys reject normally).
    public static SimulationMatch StartCommandMatch(ulong seed, RulesPackage rules,
        IEnumerable<DefinitionSpawn> roots, int ticksPerSecond = RateAccumulator.DefaultTicksPerSecond)
        => StartDefined(seed, rules, roots, ticksPerSecond, true);

    private static SimulationMatch StartDefined(ulong seed, RulesPackage rules,
        IEnumerable<DefinitionSpawn> roots, int ticksPerSecond, bool commandEnabled)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        var rows = DefinitionBootstrap.Plan(rules, roots);
        var world = SimulationWorld.Restore(rows, checked((ulong)rows.Length + 1));
        try
        {
            foreach (var row in rows)
                if (rules.Get(row.Spec.Definition).InitialWallet is { } wallet)
                    world.SetWallet(row.Id, wallet);
            return new(world, seed, ticksPerSecond, rules, commandEnabled);
        }
        catch { world.Dispose(); throw; }
    }

    public RulesPackage? Rules { get; }
    public bool CommandEnabled { get; }

    // Last complete boundary is always available as a detached diagnostic snapshot,
    // even after an unexpected internal failure or disposal.
    public SimulationFrame CurrentFrame { get; private set; }
    public bool IsFaulted => faulted;

    public StepResult Step(CommandBatch? batch)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (faulted || stepping) throw new InvalidOperationException("Match is faulted or already stepping.");

        BatchError shape = ValidateBatch(batch);
        if (shape != BatchError.None) return new(shape, CurrentFrame, [], []);

        stepping = true;
        try
        {
            var tick = batch!.Tick;
            var usedSources = new HashSet<EntityId>(); // per Input phase, not persistent state
            var commandReceipts = new List<CommandReceipt>(batch.Commands.Count);
            // 1. Input: ascending sequence, validate-plan-apply one command at a time.
            foreach (var item in batch.Commands)
                commandReceipts.Add(Apply(item, usedSources));

            // 2. System-origin inputs from the previous tick, already canonically
            // sorted. External actions are first; a destroyed source is revalidated.
            var systemReceipts = new List<SystemReceipt>(pending.Length);
            foreach (var intent in pending)
            {
                if (intent.DueTick != tick) throw new InvalidOperationException("Unexpected pending-intent tick.");
                systemReceipts.Add(ApplyEcho(intent));
            }

            // 4. Movement: all input spawns are visible here, no new structural
            // changes during the query; emitted intents become eligible at t+1 only.
            var echoes = world.AdvanceMovement(ticksPerSecond);
            pending = echoes.Length == 0 ? [] : echoes.Select(id => new PendingEcho(tick.Next(), id)).ToArray();

            // 8. Publish only after state capture and hash succeeded.
            var frame = Capture(tick);
            var result = new StepResult(BatchError.None, frame, [.. commandReceipts], [.. systemReceipts]);
            CurrentFrame = frame;
            return result;
        }
        catch
        {
            // Expected gameplay rejection is a typed receipt, not an exception.
            // Any unexpected internal error invalidates this instance. Never publish
            // partial state or claim a generic rollback; retain last good frame.
            faulted = true;
            throw;
        }
        finally { stepping = false; }
    }

    private BatchError ValidateBatch(CommandBatch? batch)
    {
        if (batch is null) return BatchError.MissingBatch;
        if (CurrentFrame.Tick.Value == ulong.MaxValue) return BatchError.TickExhausted;
        if (batch.Tick != CurrentFrame.Tick.Next()) return BatchError.WrongTick;
        uint previous = 0;
        foreach (var item in batch.Commands)
        {
            if (item.Sequence <= previous) return BatchError.InvalidSequence;
            previous = item.Sequence;
            bool supported = CommandEnabled ? item.Command is DeployDefinitionCommand :
                Rules is null && item.Command is (DeployMarkerCommand or RemoveMarkerCommand);
            if (!supported) return BatchError.UnsupportedCommand;
        }
        return BatchError.None;
    }

    private CommandReceipt Apply(SequencedCommand item, HashSet<EntityId> usedSources)
    {
        var command = item.Command!;
        if (command is DeployDefinitionCommand deployDefinition)
            return ApplyDefinedDeploy(item.Sequence, deployDefinition, usedSources);
        CommandReceipt Reject(CommandError error) => new(item.Sequence, error, EntityId.None);
        if (!world.TryGet(command.ActingPlayer, out var actor) || actor.Spec.Kind != EntityKind.Player)
            return Reject(CommandError.InvalidActor);
        if (!world.TryGet(command.Source, out var source))
            return Reject(CommandError.MissingSource);
        if (world.EffectiveOwner(source.Id) != actor.Id)
            return Reject(CommandError.Unauthorized);

        if (command is RemoveMarkerCommand)
        {
            if (source.Spec.Kind != EntityKind.Marker) return Reject(CommandError.WrongKind);
            world.Destroy(source.Id);
            return new(item.Sequence, CommandError.None, source.Id);
        }

        var deploy = (DeployMarkerCommand)command;
        if (source.Spec.Position is not { } origin) return Reject(CommandError.MissingPosition);
        if (usedSources.Contains(source.Id)) return Reject(CommandError.SourceAlreadyUsed);
        if (world.NextEntityId == ulong.MaxValue) return Reject(CommandError.IdExhausted);

        // Plan against a local RNG copy. Nothing authoritative changes until all
        // regular validation checks, including first movement, have passed.
        Vec2 position;
        MotionState motion;
        var plannedRandom = random;
        try
        {
            position = origin + deploy.Offset;
            // Deliberately fractional deterministic speed to exercise the exact rate
            // remainder; the RNG affects only the first sample velocity component.
            var velocity = new Vec2(new Fixed6(1_000_001 + plannedRandom.NextBounded(30)), new Fixed6(-1_000_001));
            motion = new(velocity, EmitEcho: deploy.EmitEcho);
            _ = Movement.Advance(position, motion, ticksPerSecond);
        }
        catch (OverflowException) { return Reject(CommandError.PositionOverflow); }

        var id = world.Spawn(new(EntityKind.Marker, Ownership: Ownership.Explicit(actor.Id),
            Attribution: world.CaptureSource(source.Id), Position: position, Motion: motion));
        random = plannedRandom;
        usedSources.Add(source.Id);
        return new(item.Sequence, CommandError.None, id);
    }

    private SystemReceipt ApplyEcho(PendingEcho intent)
    {
        SystemReceipt Reject(CommandError error) => new(intent, error, EntityId.None);
        if (!world.TryGet(intent.Source, out var source)) return Reject(CommandError.MissingSource);
        if (source.Spec.Kind != EntityKind.Marker) return Reject(CommandError.WrongKind);
        if (source.Spec.Position is not { } position) return Reject(CommandError.MissingPosition);
        var snapshot = world.CaptureSource(source.Id);
        if (snapshot.Owner.IsNone) return Reject(CommandError.Unauthorized);
        if (world.NextEntityId == ulong.MaxValue) return Reject(CommandError.IdExhausted);
        var id = world.Spawn(new(EntityKind.Marker, Ownership: Ownership.Explicit(snapshot.Owner),
            Attribution: snapshot, Position: position));
        return new(intent, CommandError.None, id);
    }

    private SimulationFrame Capture(Tick tick) =>
        new(tick, ticksPerSecond, seed, world.NextEntityId,
            new(MarkerRandomStream, random.State, random.Increment),
            [.. pending], world.Snapshot(), Rules?.RulesHash, CommandEnabled,
            CommandEnabled ? world.SnapshotWallets() : null);

    public void Dispose()
    {
        if (disposed) return;
        if (stepping) throw new InvalidOperationException("Cannot dispose during a tick.");
        disposed = true;
        world.Dispose();
    }
}
