// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;

namespace SD2.Simulation;

// Typed sample actions. ActingPlayer has already been resolved by the future
// trusted Session layer; this is not participant authentication/authorization.
public abstract record SampleCommand(EntityId ActingPlayer, EntityId Source);

public sealed record DeployMarkerCommand(EntityId ActingPlayer, EntityId Source,
    Vec2 Offset, bool EmitEcho = false) : SampleCommand(ActingPlayer, Source);

public sealed record RemoveMarkerCommand(EntityId ActingPlayer, EntityId Source)
    : SampleCommand(ActingPlayer, Source);

public readonly record struct SequencedCommand(uint Sequence, SampleCommand? Command);

public sealed class CommandBatch
{
    public CommandBatch(Tick tick, IEnumerable<SequencedCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        Tick = tick;
        Commands = Array.AsReadOnly(commands.ToArray());
    }

    public Tick Tick { get; }
    public IReadOnlyList<SequencedCommand> Commands { get; }
    public static CommandBatch Empty(Tick tick) => new(tick, []);
}

public enum BatchError { None, MissingBatch, WrongTick, InvalidSequence, UnsupportedCommand, TickExhausted }
public enum CommandError
{
    None, InvalidActor, MissingSource, Unauthorized, WrongKind, MissingPosition,
    SourceAlreadyUsed, PositionOverflow, IdExhausted
}

public readonly record struct CommandReceipt(uint Sequence, CommandError Error, EntityId Entity)
{
    public bool Succeeded => Error == CommandError.None;
}

// One small example of a future-relevant internal intent. It is not another
// external input and is never placed in the externally supplied CommandBatch.
public readonly record struct PendingEcho(Tick DueTick, EntityId Source);

public readonly record struct SystemReceipt(PendingEcho Intent, CommandError Error, EntityId Entity)
{
    public bool Succeeded => Error == CommandError.None;
}

public sealed class StepResult
{
    internal StepResult(BatchError error, SimulationFrame frame,
        CommandReceipt[] commands, SystemReceipt[] system)
    {
        Error = error;
        Frame = frame;
        Commands = Array.AsReadOnly(commands);
        System = Array.AsReadOnly(system);
    }

    public BatchError Error { get; }
    public bool Committed => Error == BatchError.None;
    public SimulationFrame Frame { get; }
    public IReadOnlyList<CommandReceipt> Commands { get; }
    public IReadOnlyList<SystemReceipt> System { get; }
}
