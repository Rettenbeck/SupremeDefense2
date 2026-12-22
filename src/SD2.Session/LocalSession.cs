// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Simulation;

namespace SD2.Session;

// ParticipantId has its own identity domain; no implicit conversion from EntityId.
public readonly record struct ParticipantId(ulong Value);
public readonly record struct ParticipantBinding(ParticipantId Participant, EntityId Player);

/// <summary>Untrusted intent data; participant is supplied separately by the trusted
/// local adapter (future network authentication is not implemented here).</summary>
public abstract record SessionRequest(ulong ClientSequence, Tick Tick, EntityId ActingPlayer, EntityId Source);
public sealed record DeployRequest(ulong ClientSequence, Tick Tick, EntityId ActingPlayer, EntityId Source, Vec2 Offset)
    : SessionRequest(ClientSequence, Tick, ActingPlayer, Source);

public enum SessionError
{
    None, UnknownParticipant, PlayerMismatch, InvalidClientSequence, WrongTick, UnsupportedRequest,
    Paused, QueueFull, NotPauseAuthority, TickExhausted
}
public readonly record struct SubmissionReceipt(SessionError Error, Tick Tick, uint Sequence)
{
    public bool Accepted => Error == SessionError.None;
}

// Contains the exact immutable canonical batch so future replay/transport consumes
// the same gameplay input, including gameplay-rejected commands and empty ticks.
public sealed record SessionAdvance(SessionError Error, CommandBatch? Batch, StepResult? Result)
{
    public bool Committed => Error == SessionError.None && Result is { Committed: true };
}

/// <summary>Local single-writer coordinator; controls the private match through
/// sealed tick batches. Participant assignment, high watermarks, pending unsealed
/// requests and pause are session state, not authoritative gameplay state.</summary>
public sealed class LocalSession : IDisposable
{
    public const int MaxCommandsPerTick = 1024;
    public const int MaxParticipants = 64;
    private readonly SimulationMatch match;
    private readonly Dictionary<ParticipantId, EntityId> players;
    private readonly Dictionary<ParticipantId, ulong> acceptedSequences = [];
    private readonly List<SequencedCommand> pending = [];
    private readonly ParticipantId pauseAuthority;
    private bool disposed;

    private LocalSession(SimulationMatch match, ParticipantBinding[] bindings, ParticipantId pauseAuthority)
    {
        this.match = match;
        players = [];
        foreach (var binding in bindings)
        {
            if (binding.Participant.Value == 0 || !match.CurrentFrame.TryInspect(binding.Player, out var row) ||
                row.Spec.Kind != EntityKind.Player || !players.TryAdd(binding.Participant, binding.Player))
                throw new ArgumentException("Unique nonzero participant IDs must map to live Players.", nameof(bindings));
            acceptedSequences.Add(binding.Participant, 0);
        }
        if (!players.ContainsKey(pauseAuthority))
            throw new ArgumentException("Pause authority must be an assigned participant.", nameof(pauseAuthority));
        this.pauseAuthority = pauseAuthority;
        Bindings = Array.AsReadOnly(bindings.OrderBy(x => x.Participant.Value).ToArray());
    }

    public static LocalSession Start(ulong seed, RulesPackage rules, IEnumerable<DefinitionSpawn> roots,
        IEnumerable<ParticipantBinding> bindings, ParticipantId pauseAuthority,
        int ticksPerSecond = RateAccumulator.DefaultTicksPerSecond)
    {
        ArgumentNullException.ThrowIfNull(bindings);
        var rows = bindings.Take(MaxParticipants + 1).ToArray();
        if (rows.Length is < 1 or > MaxParticipants)
            throw new ArgumentException("Participant count outside local session limit.", nameof(bindings));
        var match = SimulationMatch.StartCommandMatch(seed, rules, roots, ticksPerSecond);
        try { return new(match, rows, pauseAuthority); }
        catch { match.Dispose(); throw; }
    }

    // A resumed session starts a new participant epoch. Pending unsealed
    // requests, client sequence watermarks, and pause are not imported.
    public static LocalSession Resume(MatchCheckpoint checkpoint, IEnumerable<ParticipantBinding> bindings,
        ParticipantId pauseAuthority)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        ArgumentNullException.ThrowIfNull(bindings);
        if (checkpoint.SimulationCompatibilityId != CanonicalState.CommandCompatibilityId)
            throw new ArgumentException("Local sessions require a command-compatible checkpoint.", nameof(checkpoint));
        var rows = bindings.Take(MaxParticipants + 1).ToArray();
        if (rows.Length is < 1 or > MaxParticipants)
            throw new ArgumentException("Participant count outside local session limit.", nameof(bindings));
        var restored = SimulationMatch.RestoreCheckpoint(checkpoint);
        try { return new(restored, rows, pauseAuthority); }
        catch { restored.Dispose(); throw; }
    }

    public MatchCheckpoint CaptureCheckpoint()
    {
        EnsureActive();
        return match.CaptureCheckpoint();
    }

    public IReadOnlyList<ParticipantBinding> Bindings { get; }
    public SimulationFrame CurrentFrame => match.CurrentFrame;
    public RulesPackage Rules => match.Rules!;
    public bool IsPaused { get; private set; }
    public bool IsFaulted => match.IsFaulted;
    public int PendingCount => pending.Count;

    public SubmissionReceipt Submit(ParticipantId participant, SessionRequest? request)
    {
        EnsureActive();
        SubmissionReceipt Reject(SessionError error) => new(error, request?.Tick ?? Tick.Zero, 0);
        if (!players.TryGetValue(participant, out var player)) return Reject(SessionError.UnknownParticipant);
        if (request is not DeployRequest deploy) return Reject(SessionError.UnsupportedRequest);
        if (deploy.ActingPlayer != player) return Reject(SessionError.PlayerMismatch);
        if (deploy.ClientSequence <= acceptedSequences[participant]) return Reject(SessionError.InvalidClientSequence);
        if (CurrentFrame.Tick.Value == ulong.MaxValue) return Reject(SessionError.TickExhausted);
        if (deploy.Tick != CurrentFrame.Tick.Next()) return Reject(SessionError.WrongTick);
        if (IsPaused) return Reject(SessionError.Paused);
        if (pending.Count == MaxCommandsPerTick) return Reject(SessionError.QueueFull);

        uint seq = checked((uint)pending.Count + 1);
        pending.Add(new(seq, new DeployDefinitionCommand(player, deploy.Source, deploy.Offset)));
        acceptedSequences[participant] = deploy.ClientSequence;
        return new(SessionError.None, deploy.Tick, seq);
    }

    // Pausing is deliberately separate from gameplay commands. Only the local
    // designated pause authority can change it at a committed tick boundary.
    // Already accepted requests remain queued; new requests are rejected while paused.
    public SessionError SetPaused(ParticipantId participant, bool paused)
    {
        EnsureActive();
        if (!players.ContainsKey(participant)) return SessionError.UnknownParticipant;
        if (participant != pauseAuthority) return SessionError.NotPauseAuthority;
        IsPaused = paused;
        return SessionError.None;
    }

    public SessionAdvance Advance()
    {
        EnsureActive();
        if (IsPaused) return new(SessionError.Paused, null, null);
        if (CurrentFrame.Tick.Value == ulong.MaxValue) return new(SessionError.TickExhausted, null, null);
        var batch = new CommandBatch(CurrentFrame.Tick.Next(), pending);
        var result = match.Step(batch);
        if (!result.Committed) throw new InvalidOperationException("Session produced a malformed canonical batch.");
        pending.Clear();
        return new(SessionError.None, batch, result);
    }

    private void EnsureActive()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (match.IsFaulted) throw new InvalidOperationException("Session match is faulted.");
    }
    public void Dispose()
    {
        if (disposed) return;
        match.Dispose();
        disposed = true;
        pending.Clear();
    }
}
