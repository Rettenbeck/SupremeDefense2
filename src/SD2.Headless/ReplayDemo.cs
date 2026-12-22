// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Persistence;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Headless;

internal static class ReplayDemo
{
    private static DefinitionId D(string id)=>DefinitionId.Parse(id);
    private static EntityId E(ulong id)=>new(id);
    private static ParticipantId P(ulong id)=>new(id);
    private static string N(int n)=>n.ToString(CultureInfo.InvariantCulture);
    private static void Check(bool success,string detail){if(!success)throw new InvalidOperationException(detail);}
    private static bool FileArg(string path)=>path.Length>0&&!path.StartsWith("--",StringComparison.Ordinal);

    // Reuses the 02.3 schedule, enabling an independent comparison with the
    // earlier state hashes, while recording actual canonical LocalSession inputs.
    internal static void Run(TextWriter output,string? destination=null,bool fromSave=false)
    {
        using var stream=typeof(ReplayDemo).Assembly.GetManifestResourceStream("SD2.Headless.SessionPatch")!;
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
        var entire=new ReplayRecorder(original.CaptureCheckpoint());
        ReplayRecorder? suffix=null;
        LocalSession? resumed=null;
        try
        {
            for(ulong t=1;t<=600;t++)
            {
                var session=resumed??original;
                (ulong participant,ulong sequence,ulong player,ulong source)? action=t switch{
                    1=>(101,1,3,7),217=>(103,1,4,9),218=>(201,1,3,8),219=>(202,1,3,8),400=>(203,1,5,10),_=>null};
                var tick=new Tick(t);
                if(action is { } a)
                    Check(session.Submit(P(a.participant),new DeployRequest(a.sequence,tick,E(a.player),E(a.source),Vec2.Zero)).Accepted,"Admission failed.");
                var step=session.Advance();
                Check(step.Committed,"Commit failed.");
                if(action is not null)Check(step.Result!.Commands.Single().Error==(t==219?CommandError.InsufficientResources:CommandError.None),"Incorrect receipt.");
                entire.Append(step.Batch!,step.Result!);
                suffix?.Append(step.Batch!,step.Result!);
                if(t!=217)continue;
                // The old request is admitted but never committed. Pause attempts
                // and the unsealed request must not appear in replay.
                Check(original.Submit(P(102),new DeployRequest(80,new Tick(218),E(3),E(11),Vec2.Zero)).Accepted,"Queue probe failed.");
                Check(original.SetPaused(P(101),true)==SessionError.None,"Pause failed.");
                Check(!original.Advance().Committed,"Paused session advanced.");
                var checkpoint=SnapshotCodec.Decode(SnapshotCodec.Encode(original.CaptureCheckpoint()));
                suffix=new ReplayRecorder(checkpoint);
                resumed=LocalSession.Resume(checkpoint,after,P(201));
                Check(resumed.PendingCount==0&&!resumed.IsPaused,"Unexpected resume state.");
            }
            var full=entire.Finish();
            var tail=suffix!.Finish();
            var fullBytes=ReplayCodec.Encode(full);
            var tailBytes=ReplayCodec.Encode(tail);
            var fullDecoded=ReplayCodec.Decode(fullBytes);
            var tailDecoded=ReplayCodec.Decode(tailBytes);
            var fullReport=ReplayPlayer.Verify(fullDecoded);
            var tailReport=ReplayPlayer.Verify(tailDecoded);
            Check(fullBytes.SequenceEqual(ReplayCodec.Encode(fullDecoded))&&tailBytes.SequenceEqual(ReplayCodec.Encode(tailDecoded)),"Noncanonical replay export.");
            Check(fullReport.Final.StateHash==tailReport.Final.StateHash&&fullReport.Final.StateHash==resumed!.CurrentFrame.StateHash,"Final state mismatch.");
            Check(fullReport.Commands==5&&tailReport.Commands==3&&fullReport.RejectedCommands==1&&tailReport.RejectedCommands==1,"Lost rejected or uncommitted command.");
            Check(fullDecoded.Entries.Skip(217).Select(e=>e.StateHash).SequenceEqual(tailDecoded.Entries.Select(e=>e.StateHash)),"Suffix boundary mismatch.");
            Check(ReplayCodec.ExtractRules(fullBytes).RulesHash==rules.RulesHash&&ReplayCodec.ExtractRules(tailBytes).RulesHash==rules.RulesHash,"Rules extraction failed.");
            if(destination is not null)
            {
                ReplayFiles.Save(destination,fromSave?tail:full);
                Check(SnapshotFiles.Read(destination).SequenceEqual(fromSave?tailBytes:fullBytes),"Disk bytes differ.");
            }
            output.WriteLine("Supreme Defense 2 - Replay (02.4)");
            output.WriteLine("rules_sha256="+rules.RulesHash);
            Print("full",fullDecoded,fullReport,output);
            Print("save_start",tailDecoded,tailReport,output);
            output.WriteLine("suffix_hashes=384/384");
            output.WriteLine("final_state_hash="+fullReport.Final.StateHash);
            output.WriteLine("gameplay_rejection_recorded=InsufficientResources");
            output.WriteLine("uncommitted_session_input_excluded=ok");
            output.WriteLine("rules_extract=ok");
            output.WriteLine("SD2_REPLAY_PASS");
        }
        finally{resumed?.Dispose();}
    }

    private static void Print(string label,ReplayLog log,ReplayReport report,TextWriter output)
    {
        output.WriteLine(label+"_start_tick="+log.Start.Tick);
        output.WriteLine(label+"_end_tick="+log.EndTick);
        output.WriteLine(label+"_verified_boundaries="+N(report.Boundaries));
        output.WriteLine(label+"_commands="+N(report.Commands)+" rejected="+N(report.RejectedCommands)+" empty_ticks="+N(log.Entries.Count(x=>x.Batch.Commands.Count==0)));
        output.WriteLine(label+"_chain_sha256="+report.ChainHash);
    }

    internal static int Cli(string[] args,TextWriter output,TextWriter error)
    {
        try
        {
            switch(args)
            {
                case ["--replay-demo"]:Run(output);break;
                case ["--replay-demo",var path] when FileArg(path):Run(output,path);break;
                case ["--replay-demo","--from-save",var path] when FileArg(path):Run(output,path,true);break;
                case ["--replay-check",var path] when FileArg(path):
                    var log=ReplayFiles.Load(path);var report=ReplayPlayer.Verify(log);
                    Print("replay",log,report,output);
                    output.WriteLine("rules_sha256="+(log.Start.Rules?.RulesHash??"none"));
                    output.WriteLine("final_state_hash="+report.Final.StateHash);
                    output.WriteLine("system_receipts="+N(report.SystemReceipts));
                    output.WriteLine("SD2_REPLAY_CHECK_PASS");break;
                case ["--replay-chain",var path] when FileArg(path):
                    var c=ReplayFiles.Load(path);var verified=ReplayPlayer.Verify(c);
                    output.WriteLine(c.Start.Tick+"="+c.Start.StateHash);
                    foreach(var row in c.Entries)output.WriteLine(row.Batch.Tick+"="+row.StateHash);
                    output.WriteLine("chain_sha256="+verified.ChainHash);
                    output.WriteLine("SD2_REPLAY_CHAIN_PASS");break;
                case ["--replay-extract-rules",var path,var destination] when FileArg(path)&&FileArg(destination):
                    ReplayFiles.ExtractRules(path,destination);output.WriteLine("SD2_REPLAY_EXTRACT_PASS");break;
                default:error.WriteLine("Invalid replay arguments. Use --help.");return 2;
            }
            return 0;
        }
        catch(Exception ex){error.WriteLine("Replay failed: "+ex.Message);return 1;}
    }
}
