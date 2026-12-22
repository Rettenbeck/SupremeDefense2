// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Security.Cryptography;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Persistence;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Headless;

internal static class SnapshotDemo
{
    private static DefinitionId D(string id)=>DefinitionId.Parse(id);
    private static EntityId E(ulong id)=>new(id);
    private static ParticipantId P(ulong id)=>new(id);
    private static void Check(bool test,string detail){if(!test)throw new InvalidOperationException(detail);}
    private static string N(ulong n)=>n.ToString(CultureInfo.InvariantCulture);
    private static string Chain(IncrementalHash h)=>Convert.ToHexStringLower(h.GetHashAndReset());
    internal static void Run(TextWriter output,string? destination=null)
    {
        using var stream=typeof(SnapshotDemo).Assembly.GetManifestResourceStream("SD2.Headless.SessionPatch")!;
        using var bytes=new MemoryStream();stream.CopyTo(bytes);
        var rules=RulesLoader.LoadDefault(bytes.ToArray());
        DefinitionSpawn[] roots=[
            new(D("core:team")),new(D("core:team")),
            new(D("lab:controller"),Team:E(1)),new(D("lab:controller"),Team:E(1)),
            new(D("lab:controller"),Team:E(2)),new(D("core:player")),
            new(D("lab:owner_gate"),Owner:E(3)),new(D("lab:owner_gate"),Owner:E(3)),
            new(D("lab:team_gate"),Owner:E(3)),new(D("lab:enemy_gate"),Owner:E(3)),
            new(D("lab:any_gate")),new(D("core:fixture_agent"))];
        ParticipantBinding[] before=[new(P(101),E(3)),new(P(102),E(3)),new(P(103),E(4)),new(P(104),E(5))];
        ParticipantBinding[] after=[new(P(201),E(3)),new(P(202),E(3)),new(P(203),E(5))];
        using var original=LocalSession.Start(42,rules,roots,before,P(101));
        using var direct=SimulationMatch.StartCommandMatch(42,rules,roots);
        using var chain=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        LocalSession? resumed=null;
        try
        {
            void Compare(SimulationFrame frame)
            {Check(frame.StateHash==direct.CurrentFrame.StateHash,"Snapshot continuation mismatch at "+frame.Tick);chain.AppendData(Convert.FromHexString(frame.StateHash));}
            Compare(original.CurrentFrame);
            output.WriteLine("Supreme Defense 2 - Snapshot & Restore (02.3)");
            output.WriteLine("rules_sha256="+rules.RulesHash);
            for(ulong t=1;t<=600;t++)
            {
                var session=resumed??original;
                (ulong participant,ulong sequence,ulong player,ulong source)? action=t switch{
                    1=>(101,1,3,7),217=>(103,1,4,9),218=>(201,1,3,8),219=>(202,1,3,8),400=>(203,1,5,10),_=>null};
                var tick=new Tick(t);
                CommandBatch batch=CommandBatch.Empty(tick);
                if(action is { } a)
                {
                    Check(session.Submit(P(a.participant),new DeployRequest(a.sequence,tick,E(a.player),E(a.source),Vec2.Zero)).Accepted,"Submission failed.");
                    batch=new(tick,[new(1,new DeployDefinitionCommand(E(a.player),E(a.source),Vec2.Zero))]);
                }
                var step=session.Advance();var expected=direct.Step(batch);
                Check(step.Committed&&expected.Committed&&step.Result!.Commands.SequenceEqual(expected.Commands),"Receipt mismatch.");
                if(action is not null)Check(expected.Commands.Single().Error==(t==219?CommandError.InsufficientResources:CommandError.None),"Incorrect action outcome.");
                Compare(step.Result!.Frame);
                if(t!=217)continue;
                // Uncommitted request and pause are deliberately excluded.
                Check(original.Submit(P(102),new DeployRequest(80,new Tick(218),E(3),E(11),Vec2.Zero)).Accepted,"Queue probe failed.");
                Check(original.SetPaused(P(101),true)==SessionError.None,"Pause probe failed.");
                var checkpoint=original.CaptureCheckpoint();
                byte[] encoded=SnapshotCodec.Encode(checkpoint);
                Check(encoded.SequenceEqual(SnapshotCodec.Encode(original.CaptureCheckpoint())),"Snapshot bytes differ.");
                if(destination is not null){SnapshotFiles.Save(destination,checkpoint);Check(encoded.SequenceEqual(SnapshotFiles.Read(destination)),"Disk bytes differ.");}
                var decoded=SnapshotCodec.Decode(encoded);
                Check(SnapshotCodec.ExtractRules(encoded).RulesHash==rules.RulesHash,"Rules extraction failed.");
                resumed=LocalSession.Resume(decoded,after,P(201));
                Check(resumed.CurrentFrame.StateHash==checkpoint.StateHash&&resumed.PendingCount==0&&!resumed.IsPaused,"Resume boundary/epoch mismatch.");
                Check(resumed.Submit(P(101),new DeployRequest(81,new Tick(218),E(3),E(11),Vec2.Zero)).Error==SessionError.UnknownParticipant,"Old participant accepted.");
                Check(original.IsPaused&&original.PendingCount==1&&original.CurrentFrame.StateHash==checkpoint.StateHash,"Original changed.");
                Check(resumed.Rules.RulesHash==rules.RulesHash,"Rules differ after restore.");
                var mover=checkpoint.Entities.Single(x=>x.Id==E(12)).Spec.Motion!.Value;
                output.WriteLine("saved_tick=217 entities="+N((ulong)checkpoint.Entities.Count)+" next_id="+N(checkpoint.NextEntityId));
                output.WriteLine("saved_motion_remainder="+mover.RemainderX.ToString(CultureInfo.InvariantCulture)+","+mover.RemainderY.ToString(CultureInfo.InvariantCulture));
                output.WriteLine("state_hash_217="+checkpoint.StateHash);
                output.WriteLine("snapshot_bytes="+N((ulong)encoded.Length)+" rules_extract=ok");
                output.WriteLine("session_reset=participants_rebound,unassigned_player:4,pause_cleared,queue_discarded,sequence_reset");
            }
            output.WriteLine("canonical_boundary_hashes=601/601");
            output.WriteLine("state_hash_600="+direct.CurrentFrame.StateHash);
            output.WriteLine("chain_sha256="+Chain(chain));
        }
        finally{resumed?.Dispose();}
        Legacy(output);
        output.WriteLine("SD2_SNAPSHOT_PASS");
    }

    private static void Legacy(TextWriter output)
    {
        EntityState[] rows=[
            new(E(1),new(EntityKind.Team)),new(E(2),new(EntityKind.Player,Team:E(1))),
            new(E(3),new(EntityKind.Tower,Ownership:Ownership.Explicit(E(2)),Target:E(4),Position:Vec2.Zero)),
            new(E(4),new(EntityKind.Weapon,Parent:E(3),Ownership:Ownership.Inherited))];
        using var original=SimulationMatch.Start(99,rows,10);
        using var chain=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        SimulationMatch? restored=null;
        try
        {
            chain.AppendData(Convert.FromHexString(original.CurrentFrame.StateHash));
            for(ulong t=1;t<=600;t++)
            {
                var tick=new Tick(t);
                var batch=t is 217 or 218?new CommandBatch(tick,[new(1,new DeployMarkerCommand(E(2),E(3),Vec2.Zero,EmitEcho:t==217))]):CommandBatch.Empty(tick);
                var a=original.Step(batch);Check(a.Committed,"Legacy step failed.");
                if(restored is not null)
                {
                    var b=restored.Step(batch);
                    Check(b.Committed&&a.Frame.StateHash==b.Frame.StateHash&&a.Commands.SequenceEqual(b.Commands)&&a.System.SequenceEqual(b.System),"Legacy continuation mismatch.");
                    if(t==218)Check(b.System.Single().Succeeded,"Pending echo lost.");
                }
                chain.AppendData(Convert.FromHexString(a.Frame.StateHash));
                if(t!=217)continue;
                var cp=original.CaptureCheckpoint();Check(cp.Pending.Count==1,"Expected pending echo.");
                restored=SimulationMatch.RestoreCheckpoint(SnapshotCodec.Decode(SnapshotCodec.Encode(cp)));
                Check(restored.CurrentFrame.StateHash==cp.StateHash,"Legacy checkpoint hash mismatch.");
                output.WriteLine("legacy_pending_at_217=1 seed=99");
                output.WriteLine("legacy_state_hash_217="+cp.StateHash);
            }
            output.WriteLine("legacy_continuation_hashes=384/384");
            output.WriteLine("legacy_state_hash_600="+original.CurrentFrame.StateHash);
            output.WriteLine("legacy_chain_sha256="+Chain(chain));
        }
        finally{restored?.Dispose();}
    }

    internal static int Cli(string[] args,TextWriter output,TextWriter error)
    {
        try
        {
            switch(args)
            {
                case ["--snapshot-demo"]:Run(output);break;
                case ["--snapshot-demo",var path] when FileArg(path):Run(output,path);break;
                case ["--snapshot-check",var path] when FileArg(path):
                    var c=SnapshotFiles.Load(path);
                    output.WriteLine("completed_tick="+c.Tick);
                    output.WriteLine("entities="+N((ulong)c.Entities.Count));
                    output.WriteLine("rules_sha256="+(c.Rules?.RulesHash??"none"));
                    output.WriteLine("state_hash="+c.StateHash);
                    output.WriteLine("SD2_SNAPSHOT_CHECK_PASS");break;
                case ["--snapshot-extract-rules",var path,var destination] when FileArg(path)&&FileArg(destination):
                    SnapshotFiles.ExtractRules(path,destination);output.WriteLine("SD2_SNAPSHOT_EXTRACT_PASS");break;
                case ["--snapshot-resume",var path,var count] when FileArg(path)&&uint.TryParse(count,NumberStyles.None,CultureInfo.InvariantCulture,out var ticks)&&ticks<=10000:
                    using(var m=SimulationMatch.RestoreCheckpoint(SnapshotFiles.Load(path)))
                    {
                        for(uint i=0;i<ticks;i++)Check(m.Step(CommandBatch.Empty(m.CurrentFrame.Tick.Next())).Committed,"Resume step failed.");
                        output.WriteLine("completed_tick="+m.CurrentFrame.Tick);
                        output.WriteLine("state_hash="+m.CurrentFrame.StateHash);
                        output.WriteLine("SD2_SNAPSHOT_RESUME_PASS");
                    }
                    break;
                default:error.WriteLine("Invalid snapshot arguments. Use --help.");return 2;
            }
            return 0;
        }
        catch(Exception ex){error.WriteLine("Snapshot failed: "+ex.Message);return 1;}
    }
    private static bool FileArg(string path)=>path.Length>0&&!path.StartsWith("--",StringComparison.Ordinal);
}
