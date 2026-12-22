// SPDX-License-Identifier: Apache-2.0
using System.Security.Cryptography;
using SD2.Core.Time;
using SD2.Simulation;

namespace SD2.Persistence;

public enum ReplayError { InvalidTimeline, InvalidBatch, LimitExceeded, StateHashMismatch, ExecutionFailed }
public sealed class ReplayException(ReplayError error, Tick tick, string detail, string? expected=null, string? actual=null)
    : InvalidOperationException($"{error} at tick {tick}: {detail}")
{
    public ReplayError Error { get; }=error;
    public Tick Tick { get; }=tick;
    public string? ExpectedHash { get; }=expected;
    public string? ActualHash { get; }=actual;
}

/// <summary>One committed boundary, including the precise sealed input batch.
/// Hash is of the resulting state, not of the input or the JSON bytes.</summary>
public sealed record ReplayEntry(CommandBatch Batch,string StateHash);

/// <summary>Immutable timeline beginning at an arbitrary complete checkpoint.
/// No controller assignments, session requests, UI data, or wall clock.</summary>
public sealed class ReplayLog
{
    public const int MaxTicks=250_000, MaxCommandsPerTick=1024, MaxCommands=1_000_000;
    public ReplayLog(MatchCheckpoint start,IEnumerable<ReplayEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(entries);
        Start=start;
        var rows=entries.Take(MaxTicks+1).ToArray();
        if(rows.Length>MaxTicks)throw new ReplayException(ReplayError.LimitExceeded,start.Tick,"Too many ticks.");
        Tick previous=start.Tick;
        int commands=0;
        foreach(var entry in rows)
        {
            ValidateEntry(start,previous,entry);
            previous=entry.Batch.Tick;
            commands+=entry.Batch.Commands.Count;
            if(commands>MaxCommands)throw new ReplayException(ReplayError.LimitExceeded,previous,"Too many commands.");
        }
        Entries=Array.AsReadOnly(rows);
    }
    public MatchCheckpoint Start { get; }
    public IReadOnlyList<ReplayEntry> Entries { get; }
    public Tick EndTick=>Entries.Count==0?Start.Tick:Entries[^1].Batch.Tick;

    internal static void ValidateEntry(MatchCheckpoint start,Tick previous,ReplayEntry? entry)
    {
        if(entry?.Batch is not { } batch||previous.Value==ulong.MaxValue||batch.Tick.Value!=previous.Value+1)
            throw new ReplayException(ReplayError.InvalidTimeline,previous,"Expected exactly the next committed tick.");
        if(entry.StateHash is not {Length:64} h||h.Any(c=>c is not(>= '0' and <= '9' or >= 'a' and <= 'f')))
            throw new ReplayException(ReplayError.InvalidTimeline,batch.Tick,"Expected lowercase SHA256.");
        if(batch.Commands.Count>MaxCommandsPerTick)
            throw new ReplayException(ReplayError.LimitExceeded,batch.Tick,"Too many commands in one tick.");
        uint seq=0;
        foreach(var item in batch.Commands)
        {
            if(item.Sequence<=seq)throw new ReplayException(ReplayError.InvalidBatch,batch.Tick,"Sequences must be strictly increasing and nonzero.");
            bool supported=start.SimulationCompatibilityId switch
            {
                CanonicalState.CommandCompatibilityId=>item.Command is DeployDefinitionCommand,
                CanonicalState.SimulationCompatibilityId=>item.Command is DeployMarkerCommand or RemoveMarkerCommand,
                _=>false
            };
            if(!supported)throw new ReplayException(ReplayError.InvalidBatch,batch.Tick,"Unsupported command for start compatibility.");
            seq=item.Sequence;
        }
    }
}

/// <summary>Single-writer consumer of committed results and their sealed batches.
/// A rejected session admission is not a batch; a gameplay rejection is recorded.
/// Callers keep authority over the live match; publication verifies by replay.</summary>
public sealed class ReplayRecorder
{
    private readonly MatchCheckpoint start;
    private readonly List<ReplayEntry> entries=[];
    private int commandCount;
    public ReplayRecorder(MatchCheckpoint start)
    {
        ArgumentNullException.ThrowIfNull(start);
        using var candidate=SimulationMatch.RestoreCheckpoint(start);
        this.start=start;
    }
    public void Append(CommandBatch batch,StepResult result)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(result);
        var previous=entries.Count==0?start.Tick:entries[^1].Batch.Tick;
        if(!result.Committed||result.Frame.Tick!=batch.Tick||
           !result.Commands.Select(c=>c.Sequence).SequenceEqual(batch.Commands.Select(c=>c.Sequence)))
            throw new ReplayException(ReplayError.InvalidBatch,batch.Tick,"Expected committed result for the supplied batch.");
        if(entries.Count==ReplayLog.MaxTicks||batch.Commands.Count>ReplayLog.MaxCommands-commandCount)
            throw new ReplayException(ReplayError.LimitExceeded,batch.Tick,"Recording limit exceeded.");
        var entry=new ReplayEntry(batch,result.Frame.StateHash);
        ReplayLog.ValidateEntry(start,previous,entry);
        entries.Add(entry);commandCount+=batch.Commands.Count;
    }
    public ReplayLog Finish()=>new(start,entries);
}

public sealed record ReplayReport(MatchCheckpoint Final,int Boundaries,string ChainHash,int Commands,int RejectedCommands,int SystemReceipts);

/// <summary>Replay exclusively through the production match. Verifies each
/// resulting committed boundary before advancing again. No mutation of a live match.</summary>
public static class ReplayPlayer
{
    public static ReplayReport Verify(ReplayLog log)
    {
        ArgumentNullException.ThrowIfNull(log);
        using var match=SimulationMatch.RestoreCheckpoint(log.Start);
        using var chain=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        chain.AppendData(Convert.FromHexString(match.CurrentFrame.StateHash));
        int commands=0,rejected=0,system=0;
        foreach(var entry in log.Entries)
        {
            StepResult result;
            try{result=match.Step(entry.Batch);}
            catch(Exception ex) when(ex is InvalidOperationException or ArithmeticException)
            {throw new ReplayException(ReplayError.ExecutionFailed,entry.Batch.Tick,ex.Message);}
            if(!result.Committed)throw new ReplayException(ReplayError.InvalidBatch,entry.Batch.Tick,result.Error.ToString());
            string actual=result.Frame.StateHash;
            if(actual!=entry.StateHash)
                throw new ReplayException(ReplayError.StateHashMismatch,entry.Batch.Tick,
                    $"Expected {entry.StateHash}, actual {actual}.",entry.StateHash,actual);
            chain.AppendData(Convert.FromHexString(actual));
            commands+=result.Commands.Count;
            rejected+=result.Commands.Count(c=>!c.Succeeded);
            system+=result.System.Count;
        }
        return new(match.CaptureCheckpoint(),log.Entries.Count+1,Convert.ToHexStringLower(chain.GetHashAndReset()),commands,rejected,system);
    }
}
