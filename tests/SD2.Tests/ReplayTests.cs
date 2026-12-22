// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Persistence;
using SD2.Rules;
using SD2.Simulation;

namespace SD2.Tests;

public sealed class ReplayTests
{
    private static EntityId E(ulong id)=>new(id);
    private static DefinitionId D(string id)=>DefinitionId.Parse(id);
    private static byte[] Bytes(JsonNode root)=>Encoding.UTF8.GetBytes(root.ToJsonString());
    private static JsonObject Root()=>JsonNode.Parse(ReplayCodec.Encode(Command()))!.AsObject();
    private static ReplayLog Command()
    {
        using var m=SimulationMatch.StartCommandMatch(42,RulesLoader.LoadDefault(),[new(D("core:player")),new(D("core:fixture_agent"))]);
        var recorder=new ReplayRecorder(m.CaptureCheckpoint());
        // Missing ability and invalid actor are valid gameplay-rejected commands.
        var b=new CommandBatch(new Tick(1),[new(1,new DeployDefinitionCommand(E(1),E(2),Vec2.Zero)),new(7,new DeployDefinitionCommand(E(0),E(2),new(Fixed6.Parse("-0.000001"),Fixed6.Parse("10.000001"))))]);
        var result=m.Step(b);Assert.True(result.Committed);Assert.All(result.Commands,r=>Assert.False(r.Succeeded));recorder.Append(b,result);
        b=CommandBatch.Empty(new Tick(2));recorder.Append(b,m.Step(b));
        b=CommandBatch.Empty(new Tick(3));recorder.Append(b,m.Step(b));
        return recorder.Finish();
    }
    private static (int Exit,string Output,string Error) Invoke(params string[] args)
    {
        using var o=new StringWriter(CultureInfo.InvariantCulture);using var e=new StringWriter(CultureInfo.InvariantCulture);
        int status=Headless.Program.Run(args,o,e);
        return (status,o.ToString(),e.ToString());
    }
    [Fact]
    public void DemoUnderDifferentCulturesIsIdentical()
    {
        var a=Invoke("--replay-demo");var culture=CultureInfo.CurrentCulture;
        try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");Assert.Equal(a,Invoke("--replay-demo"));}
        finally{CultureInfo.CurrentCulture=culture;}
        Assert.Equal(0,a.Exit);Assert.Empty(a.Error);
        Assert.Contains("full_verified_boundaries=601",a.Output);
        Assert.Contains("save_start_verified_boundaries=384",a.Output);
        Assert.Contains("full_commands=5 rejected=1 empty_ticks=595",a.Output);
        Assert.Contains("SD2_REPLAY_PASS",a.Output);
    }
    [Fact]
    public void CommandRoundTripKeepsSequenceOffsetsAndRejectedInputs()
    {
        var log=Command();var bytes=ReplayCodec.Encode(log);var x=ReplayCodec.Decode(bytes);
        Assert.Equal(bytes,ReplayCodec.Encode(x));
        Assert.Equal(log.Entries[0].Batch.Commands,x.Entries[0].Batch.Commands);
        Assert.Equal(7u,x.Entries[0].Batch.Commands[1].Sequence);
        var report=ReplayPlayer.Verify(x);Assert.Equal(4,report.Boundaries);
        Assert.Equal(2,report.Commands);Assert.Equal(2,report.RejectedCommands);
        Assert.Equal(log.Entries[^1].StateHash,report.Final.StateHash);
        Assert.Equal(log.Start.Rules!.RulesHash,ReplayCodec.ExtractRules(bytes).RulesHash);
    }
    [Fact]
    public void SameTickOrderingAndPermissionCostRejectAreReplayed()
    {
        using var stream=typeof(Headless.Program).Assembly.GetManifestResourceStream("SD2.Headless.SessionPatch")!;
        using var bytes=new MemoryStream();stream.CopyTo(bytes);
        var rules=RulesLoader.LoadDefault(bytes.ToArray());
        using var m=SimulationMatch.StartCommandMatch(42,rules,[new(D("lab:controller")),new(D("lab:owner_gate"),Owner:E(1))]);
        var recorder=new ReplayRecorder(m.CaptureCheckpoint());
        var b=new CommandBatch(new Tick(1),[new(1,new DeployDefinitionCommand(E(1),E(2),Vec2.Zero)),new(2,new DeployDefinitionCommand(E(1),E(2),new(Fixed6.One,Fixed6.Zero)))]);
        var r=m.Step(b);Assert.True(r.Commands[0].Succeeded);Assert.Equal(CommandError.SourceAlreadyUsed,r.Commands[1].Error);
        recorder.Append(b,r);var log=ReplayCodec.Decode(ReplayCodec.Encode(recorder.Finish()));
        Assert.Equal(1,ReplayPlayer.Verify(log).RejectedCommands);
        var root=JsonNode.Parse(ReplayCodec.Encode(log))!.AsObject();
        var commands=root["ticks"]![0]!["commands"]!;
        commands[0]!["offsetX"]="1";commands[1]!["offsetX"]="0";
        var ex=Assert.Throws<ReplayException>(()=>ReplayPlayer.Verify(ReplayCodec.Decode(Bytes(root))));
        Assert.Equal(ReplayError.StateHashMismatch,ex.Error);Assert.Equal(new Tick(1),ex.Tick);
    }
    [Fact]
    public void LegacyMarkerAndRemoveWithPendingRngFromRestoredBoundary()
    {
        EntityState[] rows=[
            new(E(1),new(EntityKind.Team)),new(E(2),new(EntityKind.Player,Team:E(1))),
            new(E(3),new(EntityKind.Tower,Ownership:Ownership.Explicit(E(2)),Position:Vec2.Zero))];
        using var m=SimulationMatch.Start(99,rows,10);
        Assert.True(m.Step(new(new Tick(1),[new(1,new DeployMarkerCommand(E(2),E(3),Vec2.Zero,true))])).Committed);
        var cp=SnapshotCodec.Decode(SnapshotCodec.Encode(m.CaptureCheckpoint()));
        Assert.Single(cp.Pending);
        var recorder=new ReplayRecorder(cp);
        var b=new CommandBatch(new Tick(2),[new(uint.MaxValue,new DeployMarkerCommand(E(2),E(3),Vec2.Zero))]);
        var r=m.Step(b);Assert.Single(r.System);Assert.True(r.System[0].Succeeded);recorder.Append(b,r);
        b=new(new Tick(3),[new(1,new RemoveMarkerCommand(E(2),E(10)))]);r=m.Step(b);Assert.True(r.Commands[0].Succeeded);recorder.Append(b,r);
        var bytes=ReplayCodec.Encode(recorder.Finish());var x=ReplayCodec.Decode(bytes);
        Assert.Equal(bytes,ReplayCodec.Encode(x));
        Assert.Equal(uint.MaxValue,x.Entries[0].Batch.Commands[0].Sequence);
        var verified=ReplayPlayer.Verify(x);
        Assert.Equal(m.CurrentFrame.StateHash,verified.Final.StateHash);Assert.Equal(1,verified.SystemReceipts);
        Assert.Equal(m.CurrentFrame.Random,verified.Final.Random);
        Assert.Equal(SnapshotError.NoRules,Assert.Throws<SnapshotException>(()=>ReplayCodec.ExtractRules(bytes)).Error);
    }
    [Fact]
    public void RulesV2AndEmptyReplay()
    {
        using var m=SimulationMatch.StartFromRules(42,RulesLoader.LoadDefault(),[new(D("core:fixture_agent"))]);
        var recorder=new ReplayRecorder(m.CaptureCheckpoint());
        var empty=recorder.Finish();Assert.Empty(empty.Entries);
        Assert.Equal(1,ReplayPlayer.Verify(ReplayCodec.Decode(ReplayCodec.Encode(empty))).Boundaries);
        var b=CommandBatch.Empty(new Tick(1));recorder.Append(b,m.Step(b));
        var verified=ReplayPlayer.Verify(ReplayCodec.Decode(ReplayCodec.Encode(recorder.Finish())));
        Assert.Equal(2,verified.Boundaries);
        Assert.Equal(m.CurrentFrame.StateHash,verified.Final.StateHash);
        Assert.Empty(empty.Entries); // Finish is detached from subsequent recording.
    }
    [Fact]
    public void RecorderRejectsUncommittedMismatchedAndRepeatedResults()
    {
        using var m=SimulationMatch.StartCommandMatch(42,RulesLoader.LoadDefault(),[]);
        var rec=new ReplayRecorder(m.CaptureCheckpoint());
        var wrong=CommandBatch.Empty(new Tick(2));var rejected=m.Step(wrong);
        Assert.Throws<ReplayException>(()=>rec.Append(wrong,rejected));
        var b=CommandBatch.Empty(new Tick(1));var r=m.Step(b);
        Assert.Throws<ReplayException>(()=>rec.Append(wrong,r));
        rec.Append(b,r);Assert.Throws<ReplayException>(()=>rec.Append(b,r));
        Assert.Single(rec.Finish().Entries);
    }
    [Theory]
    [InlineData("tailMissing")][InlineData("wrongEnd")][InlineData("gap")][InlineData("repeated")][InlineData("reordered")][InlineData("missing")][InlineData("duplicateSequence")][InlineData("decreasingSequence")][InlineData("wrongCompatibility")]
    public void RejectsMalformedTimeline(string change)
    {
        var root=Root();var ticks=root["ticks"]!.AsArray();var commands=ticks[0]!["commands"]!.AsArray();
        switch(change)
        {
            case "tailMissing":ticks.RemoveAt(ticks.Count-1);break;
            case "wrongEnd":root["endTick"]="100";break;
            case "gap":ticks[1]!["tick"]="4";break;
            case "repeated":ticks[1]!["tick"]="1";break;
            case "reordered":var a=ticks[0]!.DeepClone();ticks[0]=ticks[1]!.DeepClone();ticks[1]=a;break;
            case "missing":ticks.RemoveAt(1);break;
            case "duplicateSequence":commands[1]!["sequence"]=1;break;
            case "decreasingSequence":commands[0]!["sequence"]=9;break;
            case "wrongCompatibility":commands[0]=new JsonObject{["type"]="sd2.remove-marker",["version"]=1,["sequence"]=1,["actingPlayer"]="1",["source"]="2"};break;
        }
        var ex=Assert.Throws<ReplayException>(()=>ReplayCodec.Decode(Bytes(root)));
        Assert.Equal(change is "duplicateSequence" or "decreasingSequence" or "wrongCompatibility"?ReplayError.InvalidBatch:ReplayError.InvalidTimeline,ex.Error);
    }
    [Theory]
    [InlineData("format",SnapshotError.UnsupportedFormat)]
    [InlineData("kind",SnapshotError.UnsupportedFormat)]
    [InlineData("unknownField",SnapshotError.UnknownField)]
    [InlineData("commandType",SnapshotError.UnsupportedFormat)]
    [InlineData("commandVersion",SnapshotError.UnsupportedFormat)]
    [InlineData("commandField",SnapshotError.UnknownField)]
    [InlineData("missingField",SnapshotError.InvalidShape)]
    [InlineData("sequenceZero",SnapshotError.InvalidValue)]
    [InlineData("sequenceOverflow",SnapshotError.InvalidValue)]
    [InlineData("idNumber",SnapshotError.InvalidShape)]
    [InlineData("tickLeadingZero",SnapshotError.InvalidValue)]
    [InlineData("offsetInvalid",SnapshotError.InvalidValue)]
    [InlineData("hashInvalid",SnapshotError.InvalidValue)]
    [InlineData("badStartHash",SnapshotError.StateHashMismatch)]
    [InlineData("badStartRules",SnapshotError.RulesHashMismatch)]
    [InlineData("mods",SnapshotError.UnsupportedMods)]
    [InlineData("compat",SnapshotError.IncompatibleSimulation)]
    public void StrictWireValidation(string change,SnapshotError code)
    {
        var root=Root();var first=root["ticks"]![0]!;var c=first["commands"]![0]!;
        switch(change)
        {
            case "format":root["formatVersion"]=2;break;
            case "kind":root["kind"]="other";break;
            case "unknownField":root["extra"]=true;break;
            case "commandType":c["type"]="new";break;
            case "commandVersion":c["version"]=2;break;
            case "commandField":c["extra"]=true;break;
            case "missingField":c.AsObject().Remove("offsetX");break;
            case "sequenceZero":c["sequence"]=0;break;
            case "sequenceOverflow":c["sequence"]=4294967296L;break;
            case "idNumber":c["actingPlayer"]=1;break;
            case "tickLeadingZero":first["tick"]="01";break;
            case "offsetInvalid":c["offsetY"]="1.0000001";break;
            case "hashInvalid":first["stateHash"]="abc";break;
            case "badStartHash":root["start"]!["stateHash"]=new string('0',64);break;
            case "badStartRules":root["start"]!["rulesHash"]=new string('0',64);break;
            case "mods":root["start"]!["simulationMods"]=new JsonArray("test:mod");break;
            case "compat":root["start"]!["simulationCompatibilityId"]="future";break;
        }
        Assert.Equal(code,Assert.Throws<SnapshotException>(()=>ReplayCodec.Decode(Bytes(root))).Error);
    }
    [Theory]
    [InlineData("{\"a\":1,\"a\":2}",SnapshotError.DuplicateKey)]
    [InlineData("{\"n\":1.0}",SnapshotError.InvalidValue)]
    [InlineData("{",SnapshotError.InvalidJson)]
    public void UsesStrictParser(string json,SnapshotError code)=>Assert.Equal(code,Assert.Throws<SnapshotException>(()=>ReplayCodec.Decode(Encoding.UTF8.GetBytes(json))).Error);
    [Fact]
    public void MismatchStopsAtFirstBadBoundaryAndReportsBothHashes()
    {
        var root=Root();var ticks=root["ticks"]!.AsArray();ticks[1]!["stateHash"]=new string('0',64);ticks[2]!["stateHash"]=new string('1',64);
        var log=ReplayCodec.Decode(Bytes(root));var ex=Assert.Throws<ReplayException>(()=>ReplayPlayer.Verify(log));
        Assert.Equal(ReplayError.StateHashMismatch,ex.Error);Assert.Equal(new Tick(2),ex.Tick);
        Assert.Equal(new string('0',64),ex.ExpectedHash);Assert.Equal(Command().Entries[1].StateHash,ex.ActualHash);
    }
    [Fact]
    public void ExtractionIndependentOfFutureStateCommandsAndMods()
    {
        var root=Root();var expected=ReplayCodec.ExtractRules(Bytes(root));
        root["start"]!["simulationCompatibilityId"]="future";
        root["start"]!["simulationMods"]=new JsonArray("future:mod");
        root["start"]!["state"]=new JsonObject{["future"]=1};
        root["ticks"]=new JsonArray(new JsonObject{["futureCommand"]="anything"});
        Assert.Equal(expected.RulesHash,ReplayCodec.ExtractRules(Bytes(root)).RulesHash);
        Assert.Throws<SnapshotException>(()=>ReplayCodec.Decode(Bytes(root)));
        root["start"]!["rulesHash"]=new string('0',64);
        Assert.Equal(SnapshotError.RulesHashMismatch,Assert.Throws<SnapshotException>(()=>ReplayCodec.ExtractRules(Bytes(root))).Error);
    }
    [Fact]
    public void FileCommandsAndAtomicOverwriteRefusal()
    {
        var dir=Directory.CreateTempSubdirectory("sd2-replay-");
        try
        {
            string file=Path.Combine(dir.FullName,"replay.json"),rules=Path.Combine(dir.FullName,"rules.json");
            var log=Command();ReplayFiles.Save(file,log);
            Assert.Equal(ReplayPlayer.Verify(log).ChainHash,ReplayPlayer.Verify(ReplayFiles.Load(file)).ChainHash);
            var contents=File.ReadAllBytes(file);
            Assert.Throws<IOException>(()=>ReplayFiles.Save(file,log));
            var root=Root();root["ticks"]![0]!["stateHash"]=new string('0',64);
            Assert.Throws<ReplayException>(()=>ReplayFiles.Save(file,ReplayCodec.Decode(Bytes(root)),overwrite:true));
            Assert.Equal(contents,File.ReadAllBytes(file));
            Assert.Equal(0,Invoke("--replay-check",file).Exit);
            Assert.Contains("SD2_REPLAY_CHAIN_PASS",Invoke("--replay-chain",file).Output);
            Assert.Equal(0,Invoke("--replay-extract-rules",file,rules).Exit);
            Assert.Equal(log.Start.Rules!.RulesHash,RulesLoader.Load(File.ReadAllBytes(rules)).RulesHash);
            Assert.Equal(1,Invoke("--replay-extract-rules",file,rules).Exit);
            Assert.Equal(2,Invoke("--replay-check").Exit);
            Assert.Equal(2,dir.GetFiles().Length);
            File.WriteAllBytes(file,Bytes(root));
            var bad=Invoke("--replay-check",file);Assert.Equal(1,bad.Exit);Assert.Contains("StateHashMismatch at tick 1",bad.Error);Assert.DoesNotContain("PASS",bad.Output);
        }
        finally{dir.Delete(true);}
    }
    [Fact]
    public void CommandAndTickLimitsAreEnforced()
    {
        var log=Command();var entry=log.Entries[0];
        var tooMany=new ReplayEntry(new CommandBatch(entry.Batch.Tick,Enumerable.Range(1,ReplayLog.MaxCommandsPerTick+1).Select(i=>new SequencedCommand((uint)i,entry.Batch.Commands[0].Command))),entry.StateHash);
        Assert.Equal(ReplayError.LimitExceeded,Assert.Throws<ReplayException>(()=>new ReplayLog(log.Start,[tooMany])).Error);
        Assert.Equal(ReplayError.LimitExceeded,Assert.Throws<ReplayException>(()=>new ReplayLog(log.Start,Enumerable.Repeat(entry,ReplayLog.MaxTicks+1))).Error);
    }
}
