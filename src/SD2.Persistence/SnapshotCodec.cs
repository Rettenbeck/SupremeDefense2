// SPDX-License-Identifier: Apache-2.0
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SD2.Core.Random;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Simulation;
using static SD2.Persistence.SnapshotJson;

namespace SD2.Persistence;

/// <summary>Versioned, self-contained boundary format; no session or UI state.</summary>
public static class SnapshotCodec
{
    public const int FormatVersion=1, MaxDocumentBytes=64*1024*1024, MaxJsonDepth=64, MaxEntities=100_000, MaxPending=100_000;
    private static readonly JsonSerializerOptions Pretty=new(JsonSerializerOptions.Default){WriteIndented=true};
    public static byte[] Encode(MatchCheckpoint data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if(data.Entities.Count>MaxEntities||data.Pending.Count>MaxPending)throw Fail(SnapshotError.LimitExceeded,"/state","Too many rows.");
        Verify(data);
        var wallets=data.Wallets.ToDictionary(x=>x.Player,x=>x.Balances);
        var entities=new JsonArray();
        foreach(var row in data.Entities.OrderBy(x=>x.Id))entities.Add(SnapshotComponentRegistry.Encode(row,wallets.GetValueOrDefault(row.Id)));
        var pending=new JsonArray();
        foreach(var x in data.Pending)pending.Add(new JsonObject{["type"]="sd2.echo",["version"]=1,["dueTick"]=S(x.DueTick.Value),["source"]=S(x.Source.Value)});
        var root=new JsonObject{
            ["kind"]="sd2.snapshot",["formatVersion"]=FormatVersion,["simulationCompatibilityId"]=data.SimulationCompatibilityId,
            ["simulationMods"]=new JsonArray(),["rulesHash"]=data.Rules?.RulesHash,
            ["effectiveRules"]=data.Rules is null?null:JsonNode.Parse(data.Rules.ExportJson()),["stateHash"]=data.StateHash,
            ["state"]=new JsonObject{
                ["completedTick"]=S(data.Tick.Value),["ticksPerSecond"]=data.TicksPerSecond,["seed"]=S(data.Seed),["nextEntityId"]=S(data.NextEntityId),
                ["rng"]=new JsonObject{["algorithm"]=Pcg32.AlgorithmId,["streamId"]=S(data.Random.StreamId),["state"]=S(data.Random.State),["increment"]=S(data.Random.Increment)},
                ["pending"]=pending,["entities"]=entities}};
        byte[] bytes=Encoding.UTF8.GetBytes(root.ToJsonString(Pretty)+"\n");
        if(bytes.Length>MaxDocumentBytes)throw Fail(SnapshotError.LimitExceeded,"","Encoded snapshot too large.");
        return bytes;
    }

    public static MatchCheckpoint Decode(ReadOnlyMemory<byte> bytes)
    {
        using var doc=Parse(bytes);
        var root=doc.RootElement;
        Envelope(root);
        var compatibility=Text(root.GetProperty("simulationCompatibilityId"),"/simulationCompatibilityId");
        if(compatibility is not (CanonicalState.SimulationCompatibilityId or CanonicalState.RulesCompatibilityId or CanonicalState.CommandCompatibilityId))
            throw Fail(SnapshotError.IncompatibleSimulation,"/simulationCompatibilityId","Unsupported simulation compatibility.");
        if(root.GetProperty("simulationMods").GetArrayLength()!=0)throw Fail(SnapshotError.UnsupportedMods,"/simulationMods","Executable mods are not supported.");
        var rules=Rules(root);
        var s=root.GetProperty("state");
        const string p="/state";
        Exact(s,p,"completedTick","ticksPerSecond","seed","nextEntityId","rng","pending","entities");
        ulong U(string key)=>U64(s.GetProperty(key),P(p,key));
        var rng=s.GetProperty("rng");const string rp=p+"/rng";
        Exact(rng,rp,"algorithm","streamId","state","increment");
        if(Text(rng.GetProperty("algorithm"),rp+"/algorithm")!=Pcg32.AlgorithmId)
            throw Fail(SnapshotError.IncompatibleSimulation,rp,"Unsupported RNG algorithm.");
        ulong R(string key)=>U64(rng.GetProperty(key),P(rp,key));
        var pending=new List<PendingEcho>();var a=s.GetProperty("pending");const string ap=p+"/pending";
        Array(a,ap,MaxPending);
        foreach(var x in a.EnumerateArray())
        {
            string q=P(ap,S((ulong)pending.Count));Exact(x,q,"type","version","dueTick","source");
            if(Text(x.GetProperty("type"),P(q,"type"))!="sd2.echo"||Int(x.GetProperty("version"),P(q,"version"))!=1)
                throw Fail(SnapshotError.UnsupportedFormat,q,"Unknown pending intent type/version.");
            pending.Add(new(new Tick(U64(x.GetProperty("dueTick"),P(q,"dueTick"))),Entity(x.GetProperty("source"),P(q,"source"))));
        }
        var rows=new List<EntityState>();var wallets=new List<PlayerWallet>();
        a=s.GetProperty("entities");const string ep=p+"/entities";Array(a,ep,MaxEntities);
        foreach(var x in a.EnumerateArray())
        {
            var (row,wallet)=SnapshotComponentRegistry.Decode(x,P(ep,S((ulong)rows.Count)));
            rows.Add(row);if(wallet is not null)wallets.Add(new(row.Id,wallet));
        }
        var checkpoint=new MatchCheckpoint(compatibility,rules,new Tick(U("completedTick")),Int(s.GetProperty("ticksPerSecond"),p+"/ticksPerSecond"),
            U("seed"),U("nextEntityId"),new(R("streamId"),R("state"),R("increment")),pending,rows.OrderBy(x=>x.Id),wallets.OrderBy(x=>x.Player),
            Hash(root.GetProperty("stateHash"),"/stateHash"));
        Verify(checkpoint);
        return checkpoint;
    }

    /// <summary>Only validates the known envelope and embedded Rules. Does not
    /// validate state or activate mods; useful even with an unavailable simulation.</summary>
    public static RulesPackage ExtractRules(ReadOnlyMemory<byte> bytes)
    {
        using var doc=Parse(bytes);Envelope(doc.RootElement);
        return Rules(doc.RootElement)??throw Fail(SnapshotError.NoRules,"/effectiveRules","Legacy diagnostic has no Rules.");
    }

    private static void Envelope(JsonElement root)
    {
        Exact(root,"","kind","formatVersion","simulationCompatibilityId","simulationMods","rulesHash","effectiveRules","stateHash","state");
        if(Text(root.GetProperty("kind"),"/kind")!="sd2.snapshot"||Int(root.GetProperty("formatVersion"),"/formatVersion")!=FormatVersion)
            throw Fail(SnapshotError.UnsupportedFormat,"/formatVersion","Unknown snapshot kind/version.");
        _=Text(root.GetProperty("simulationCompatibilityId"),"/simulationCompatibilityId");
        Array(root.GetProperty("simulationMods"),"/simulationMods",256);
        _=Hash(root.GetProperty("stateHash"),"/stateHash");Object(root.GetProperty("state"),"/state");
    }
    private static RulesPackage? Rules(JsonElement root)
    {
        var rules=root.GetProperty("effectiveRules");var hash=root.GetProperty("rulesHash");
        if(rules.ValueKind==JsonValueKind.Null&&hash.ValueKind==JsonValueKind.Null)return null;
        Object(rules,"/effectiveRules");string expected=Hash(hash,"/rulesHash");
        RulesPackage parsed;
        try { parsed=RulesLoader.Load(JsonSerializer.SerializeToUtf8Bytes(rules)); }
        catch(RulesValidationException ex){throw Fail(SnapshotError.RulesInvalid,"/effectiveRules",ex.Message);}
        if(parsed.RulesHash!=expected)throw Fail(SnapshotError.RulesHashMismatch,"/rulesHash","Embedded Rules differ from stored hash.");
        return parsed;
    }
    private static void Verify(MatchCheckpoint data)
    {
        try { using var restored=SimulationMatch.RestoreCheckpoint(data); }
        catch(CheckpointException ex)
        {
            throw Fail(ex.Error switch{CheckpointError.HashMismatch=>SnapshotError.StateHashMismatch,
                CheckpointError.IncompatibleSimulation=>SnapshotError.IncompatibleSimulation,_=>SnapshotError.InvalidState},"/state",ex.Message);
        }
    }
}
