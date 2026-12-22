// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Persistence;
using SD2.Rules;
using SD2.Session;
using SD2.Simulation;

namespace SD2.Tests;

public sealed class SnapshotTests
{
    private static EntityId E(ulong id)=>new(id);
    private static DefinitionId D(string id)=>DefinitionId.Parse(id);
    private static JsonObject Root(byte[] bytes)=>JsonNode.Parse(bytes)!.AsObject();
    private static byte[] Bytes(JsonNode root)=>Encoding.UTF8.GetBytes(root.ToJsonString());
    private static byte[] Legacy()
    {
        EntityState[] rows=[
            new(E(1),new(EntityKind.Team)),new(E(2),new(EntityKind.Player,Team:E(1))),
            new(E(3),new(EntityKind.Tower,Ownership:Ownership.Explicit(E(2)),Target:E(4),Position:Vec2.Zero)),
            new(E(4),new(EntityKind.Weapon,Parent:E(3),Ownership:Ownership.Inherited))];
        using var m=SimulationMatch.Start(42,rows,100);
        Assert.True(m.Step(new(new Tick(1),[new(1,new DeployMarkerCommand(E(2),E(3),Vec2.Zero,true))])).Committed);
        return SnapshotCodec.Encode(m.CaptureCheckpoint());
    }
    private static RulesPackage WalletRules()=>RulesLoader.LoadDefault(Encoding.UTF8.GetBytes("""
        {"entities":{"test:player":{"components":{"core:kind":{"value":"player"},"core:wallet":{"balances":{"core:gold":"100"}}},"children":[]}}}
        """));
    private static byte[] Command()
    {
        using var m=SimulationMatch.StartCommandMatch(42,WalletRules(),[new(D("test:player")),new(D("core:fixture_agent"))]);
        Assert.True(m.Step(CommandBatch.Empty(new Tick(1))).Committed);
        return SnapshotCodec.Encode(m.CaptureCheckpoint());
    }
    private static JsonNode Row(JsonObject root,int index)=>root["state"]!["entities"]![index]!["components"]!;
    private static void Reject(JsonObject root,SnapshotError code)=>Assert.Equal(code,Assert.Throws<SnapshotException>(()=>SnapshotCodec.Decode(Bytes(root))).Error);
    [Fact]
    public void DemoIsDeterministicAndExercisesFutureCommandsPendingAndRebinding()
    {
        string Invoke(){using var o=new StringWriter(CultureInfo.InvariantCulture);using var e=new StringWriter();
            Assert.Equal(0,Headless.Program.Run(["--snapshot-demo"],o,e));Assert.Empty(e.ToString());return o.ToString();}
        var original=Invoke();var culture=CultureInfo.CurrentCulture;
        try{CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("de-DE");Assert.Equal(original,Invoke());}
        finally{CultureInfo.CurrentCulture=culture;}
        Assert.Contains("canonical_boundary_hashes=601/601",original);
        Assert.Contains("legacy_continuation_hashes=384/384",original);
        Assert.Contains("SD2_SNAPSHOT_PASS",original);
    }
    [Theory]
    [InlineData(false)][InlineData(true)]
    public void CanonicalRoundTripAndReorderedEntities(bool command)
    {
        var bytes=command?Command():Legacy();var cp=SnapshotCodec.Decode(bytes);
        Assert.Equal(bytes,SnapshotCodec.Encode(cp));
        var root=Root(bytes);var entities=root["state"]!["entities"]!.AsArray();
        var reversed=new JsonArray(entities.Reverse().Select(x=>x!.DeepClone()).ToArray());
        root["state"]!["entities"]=reversed;
        var decoded=SnapshotCodec.Decode(Bytes(root));
        Assert.Equal(cp.StateHash,decoded.StateHash);
        Assert.Equal(bytes,SnapshotCodec.Encode(decoded));
    }
    [Fact]
    public void RulesV2WithoutCommandRoundTrips()
    {
        using var m=SimulationMatch.StartFromRules(42,RulesLoader.LoadDefault(),[new(D("core:fixture_agent"))]);
        var cp=SnapshotCodec.Decode(SnapshotCodec.Encode(m.CaptureCheckpoint()));
        Assert.Equal(CanonicalState.RulesCompatibilityId,cp.SimulationCompatibilityId);
        using var loaded=SimulationMatch.RestoreCheckpoint(cp);
        Assert.Equal(m.Step(CommandBatch.Empty(new Tick(1))).Frame.StateHash,loaded.Step(CommandBatch.Empty(new Tick(1))).Frame.StateHash);
    }
    [Theory]
    [InlineData("format",SnapshotError.UnsupportedFormat)]
    [InlineData("compat",SnapshotError.IncompatibleSimulation)]
    [InlineData("mods",SnapshotError.UnsupportedMods)]
    [InlineData("hash",SnapshotError.StateHashMismatch)]
    [InlineData("rulesHash",SnapshotError.RulesHashMismatch)]
    [InlineData("rules",SnapshotError.RulesInvalid)]
    [InlineData("unknown",SnapshotError.UnknownField)]
    [InlineData("component",SnapshotError.UnknownComponent)]
    [InlineData("componentVersion",SnapshotError.UnsupportedFormat)]
    [InlineData("componentField",SnapshotError.UnknownField)]
    [InlineData("kind",SnapshotError.InvalidValue)]
    [InlineData("missingKind",SnapshotError.InvalidShape)]
    [InlineData("idNumber",SnapshotError.InvalidShape)]
    [InlineData("idLeadingZero",SnapshotError.InvalidValue)]
    [InlineData("duplicateId",SnapshotError.InvalidState)]
    [InlineData("walletNegative",SnapshotError.InvalidValue)]
    [InlineData("walletMissing",SnapshotError.InvalidState)]
    [InlineData("walletWrongAccount",SnapshotError.InvalidState)]
    [InlineData("definition",SnapshotError.InvalidState)]
    [InlineData("definitionKind",SnapshotError.InvalidState)]
    [InlineData("remainder",SnapshotError.InvalidState)]
    [InlineData("position",SnapshotError.StateHashMismatch)]
    [InlineData("rngAlgorithm",SnapshotError.IncompatibleSimulation)]
    [InlineData("rngIncrement",SnapshotError.InvalidState)]
    [InlineData("allocator",SnapshotError.InvalidState)]
    [InlineData("tickRate",SnapshotError.InvalidState)]
    [InlineData("seed",SnapshotError.StateHashMismatch)]
    public void RejectsInvalidCommandSnapshots(string change,SnapshotError code)
    {
        var r=Root(Command());var s=r["state"]!;
        switch(change)
        {
            case "format":r["formatVersion"]=2;break;
            case "compat":r["simulationCompatibilityId"]="future";break;
            case "mods":r["simulationMods"]=new JsonArray("test:mod");break;
            case "hash":r["stateHash"]=new string('0',64);break;
            case "rulesHash":r["rulesHash"]=new string('0',64);break;
            case "rules":r["effectiveRules"]!["schemaVersion"]=999;break;
            case "unknown":r["newField"]=1;break;
            case "component":Row(r,0)["unknown"]=new JsonObject();break;
            case "componentVersion":Row(r,0)["sd2.kind"]!["version"]=2;break;
            case "componentField":Row(r,0)["sd2.kind"]!["other"]=2;break;
            case "kind":Row(r,0)["sd2.kind"]!["value"]="unknown";break;
            case "missingKind":Row(r,0).AsObject().Remove("sd2.kind");break;
            case "idNumber":s["entities"]![0]!["id"]=1;break;
            case "idLeadingZero":s["entities"]![0]!["id"]="01";break;
            case "duplicateId":s["entities"]![1]!["id"]="1";break;
            case "walletNegative":Row(r,0)["sd2.wallet"]!["balances"]!["core:gold"]="-1";break;
            case "walletMissing":Row(r,0).AsObject().Remove("sd2.wallet");break;
            case "walletWrongAccount":Row(r,0)["sd2.wallet"]!["balances"]=new JsonObject{["core:other"]="100"};break;
            case "definition":Row(r,0)["sd2.definition"]!["id"]="test:missing";break;
            case "definitionKind":Row(r,0)["sd2.definition"]!["id"]="core:team";break;
            case "remainder":Row(r,1)["sd2.motion"]!["remainderX"]=30;break;
            case "position":Row(r,1)["sd2.position"]!["x"]="99";break;
            case "rngAlgorithm":s["rng"]!["algorithm"]="other";break;
            case "rngIncrement":s["rng"]!["increment"]="2";break;
            case "allocator":s["nextEntityId"]="2";break;
            case "tickRate":s["ticksPerSecond"]=0;break;
            case "seed":s["seed"]="99";break;
        }
        Reject(r,code);
    }
    [Theory]
    [InlineData("parent")][InlineData("target")][InlineData("owner")][InlineData("pendingTick")][InlineData("pendingSource")][InlineData("pendingDuplicate")][InlineData("historical")]
    public void RejectsInvalidLegacyGraphAndPending(string change)
    {
        var r=Root(Legacy());var s=r["state"]!;
        switch(change)
        {
            case "parent":Row(r,2)["sd2.parent"]=new JsonObject{["version"]=1,["parent"]="4"};break;
            case "target":Row(r,2)["sd2.target"]!["target"]="99";break;
            case "owner":Row(r,2)["sd2.ownership"]!["owner"]="4";break;
            case "pendingTick":s["pending"]![0]!["dueTick"]="3";break;
            case "pendingSource":s["pending"]![0]!["source"]="3";break;
            case "pendingDuplicate":s["pending"]!.AsArray().Add(s["pending"]![0]!.DeepClone());break;
            case "historical":Row(r,4)["sd2.attribution"]!["source"]="101";break;
        }
        Reject(r,SnapshotError.InvalidState);
    }
    [Theory]
    [InlineData("{\"a\":1,\"a\":2}",SnapshotError.DuplicateKey)]
    [InlineData("{\"a\":1,\"\\u0061\":2}",SnapshotError.DuplicateKey)]
    [InlineData("{\"a\":1.0}",SnapshotError.InvalidValue)]
    [InlineData("{\"a\":9007199254740992}",SnapshotError.InvalidValue)]
    [InlineData("{\"a\":1,}",SnapshotError.InvalidJson)]
    [InlineData("{",SnapshotError.InvalidJson)]
    public void StrictJson(string text,SnapshotError code)=>Assert.Equal(code,Assert.Throws<SnapshotException>(()=>SnapshotCodec.Decode(Encoding.UTF8.GetBytes(text))).Error);
    [Fact]
    public void InvalidUtf8Rejected()=>Assert.Equal(SnapshotError.InvalidJson,Assert.Throws<SnapshotException>(()=>SnapshotCodec.Decode(new byte[]{0xff})).Error);
    [Fact]
    public void ExtractRulesDoesNotRestoreStateOrEnableMods()
    {
        var r=Root(Command());var original=SnapshotCodec.ExtractRules(Bytes(r));
        r["simulationCompatibilityId"]="other";r["simulationMods"]=new JsonArray("future:mod");
        r["state"]=new JsonObject{["futureComponent"]=true};
        Assert.Equal(original.RulesHash,SnapshotCodec.ExtractRules(Bytes(r)).RulesHash);
        Reject(r,SnapshotError.IncompatibleSimulation);
        Assert.Equal(SnapshotError.NoRules,Assert.Throws<SnapshotException>(()=>SnapshotCodec.ExtractRules(Legacy())).Error);
        r["rulesHash"]=new string('0',64);
        Assert.Equal(SnapshotError.RulesHashMismatch,Assert.Throws<SnapshotException>(()=>SnapshotCodec.ExtractRules(Bytes(r))).Error);
    }
    [Fact]
    public void FileSaveRefusesOverwriteAndCleansStage()
    {
        var dir=Directory.CreateTempSubdirectory("sd2snapshot-");
        try
        {
            string path=Path.Combine(dir.FullName,"save.json"),rules=Path.Combine(dir.FullName,"rules.json");
            var cp=SnapshotCodec.Decode(Command());SnapshotFiles.Save(path,cp);
            var original=File.ReadAllBytes(path);
            Assert.Throws<IOException>(()=>SnapshotFiles.Save(path,SnapshotCodec.Decode(Legacy())));
            Assert.Equal(original,File.ReadAllBytes(path));
            Assert.Equal(cp.StateHash,SnapshotFiles.Load(path).StateHash);
            SnapshotFiles.ExtractRules(path,rules);
            Assert.Equal(cp.Rules!.RulesHash,RulesLoader.Load(File.ReadAllBytes(rules)).RulesHash);
            Assert.Throws<IOException>(()=>SnapshotFiles.ExtractRules(path,rules));
            Assert.Equal(2,dir.GetFiles().Length);
            SnapshotFiles.Save(path,SnapshotCodec.Decode(Legacy()),overwrite:true);
            Assert.Null(SnapshotFiles.Load(path).Rules);
            Assert.Equal(2,dir.GetFiles().Length);
        }
        finally{dir.Delete(true);}
    }
    [Fact]
    public void FailedLoadAndFailedBindingLeaveCurrentSessionUnchanged()
    {
        using var s=LocalSession.Start(42,WalletRules(),[new(D("test:player"))],[new(new(1),E(1))],new(1));
        var initial=s.CurrentFrame;
        var cp=s.CaptureCheckpoint();
        Assert.Throws<ArgumentException>(()=>LocalSession.Resume(cp,[new(new(2),E(1000))],new(2)));
        var r=Root(SnapshotCodec.Encode(cp));r["stateHash"]=new string('0',64);
        Reject(r,SnapshotError.StateHashMismatch);
        Assert.Same(initial,s.CurrentFrame);
        Assert.True(s.Advance().Committed);
    }
    [Fact]
    public void TenThousandMovingEntitiesRoundTrip()
    {
        var rows=Enumerable.Range(1,10000).Select(i=>new EntityState(E((ulong)i),new(Position:Vec2.Zero,Motion:new(new(Fixed6.Parse("1.000001"),Fixed6.Parse("-1.000001"))))));
        using var m=SimulationMatch.Start(123,rows,10001);
        Assert.True(m.Step(CommandBatch.Empty(new Tick(1))).Committed);
        var cp=SnapshotCodec.Decode(SnapshotCodec.Encode(m.CaptureCheckpoint()));
        Assert.Equal(10000,cp.Entities.Count);
        using var restored=SimulationMatch.RestoreCheckpoint(cp);
        Assert.Equal(m.Step(CommandBatch.Empty(new Tick(2))).Frame.StateHash,restored.Step(CommandBatch.Empty(new Tick(2))).Frame.StateHash);
    }
}
