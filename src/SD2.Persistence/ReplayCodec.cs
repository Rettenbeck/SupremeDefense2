// SPDX-License-Identifier: Apache-2.0
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SD2.Core.Numerics;
using SD2.Core.Time;
using SD2.Rules;
using SD2.Simulation;
using static SD2.Persistence.SnapshotJson;

namespace SD2.Persistence;

/// <summary>Replay wire v1 reuses a complete Snapshot v1 and explicit versioned
/// command codecs. Parsing is bounded and strict. Verify separately to prove
/// that the input produces the recorded hashes.</summary>
public static class ReplayCodec
{
    public const int FormatVersion=1, MaxDocumentBytes=SnapshotCodec.MaxDocumentBytes;
    private static readonly JsonSerializerOptions Pretty=new(JsonSerializerOptions.Default){WriteIndented=true};

    public static byte[] Encode(ReplayLog log)
    {
        ArgumentNullException.ThrowIfNull(log);
        var ticks=new JsonArray();
        foreach(var entry in log.Entries)
        {
            var a=new JsonArray();
            foreach(var item in entry.Batch.Commands)a.Add(EncodeCommand(item));
            ticks.Add(new JsonObject{["tick"]=S(entry.Batch.Tick.Value),["commands"]=a,["stateHash"]=entry.StateHash});
        }
        var root=new JsonObject{["kind"]="sd2.replay",["formatVersion"]=FormatVersion,
            ["start"]=JsonNode.Parse(SnapshotCodec.Encode(log.Start)),["endTick"]=S(log.EndTick.Value),["ticks"]=ticks};
        var bytes=Encoding.UTF8.GetBytes(root.ToJsonString(Pretty)+"\n");
        if(bytes.Length>MaxDocumentBytes)throw new ReplayException(ReplayError.LimitExceeded,log.Start.Tick,"Encoded replay too large.");
        return bytes;
    }

    public static ReplayLog Decode(ReadOnlyMemory<byte> bytes)
    {
        using var doc=Parse(bytes);
        var root=doc.RootElement;
        Envelope(root);
        var start=SnapshotCodec.Decode(JsonSerializer.SerializeToUtf8Bytes(root.GetProperty("start")));
        var entries=new List<ReplayEntry>();
        int total=0;
        foreach(var item in root.GetProperty("ticks").EnumerateArray())
        {
            string p="/ticks/"+S((ulong)entries.Count);
            Exact(item,p,"tick","commands","stateHash");
            var tick=new Tick(U64(item.GetProperty("tick"),P(p,"tick")));
            var commands=item.GetProperty("commands");
            Array(commands,P(p,"commands"),ReplayLog.MaxCommandsPerTick);
            total+=commands.GetArrayLength();
            if(total>ReplayLog.MaxCommands)throw new ReplayException(ReplayError.LimitExceeded,tick,"Too many commands.");
            var rows=new List<SequencedCommand>();
            foreach(var command in commands.EnumerateArray())rows.Add(DecodeCommand(command,P(P(p,"commands"),S((ulong)rows.Count))));
            entries.Add(new(new CommandBatch(tick,rows),Hash(item.GetProperty("stateHash"),P(p,"stateHash"))));
        }
        var log=new ReplayLog(start,entries);
        if(log.EndTick.Value!=U64(root.GetProperty("endTick"),"/endTick"))
            throw new ReplayException(ReplayError.InvalidTimeline,log.EndTick,"Declared end tick differs from recorded timeline.");
        return log;
    }

    /// <summary>Extracts embedded rules without interpreting commands, state,
    /// simulation compatibility or mods. The known container shape is still checked.</summary>
    public static RulesPackage ExtractRules(ReadOnlyMemory<byte> bytes)
    {
        using var doc=Parse(bytes);Envelope(doc.RootElement);
        return SnapshotCodec.ExtractRules(JsonSerializer.SerializeToUtf8Bytes(doc.RootElement.GetProperty("start")));
    }
    private static void Envelope(JsonElement root)
    {
        Exact(root,"","kind","formatVersion","start","endTick","ticks");
        if(Text(root.GetProperty("kind"),"/kind")!="sd2.replay"||Int(root.GetProperty("formatVersion"),"/formatVersion")!=FormatVersion)
            throw Fail(SnapshotError.UnsupportedFormat,"/formatVersion","Unknown replay kind/version.");
        _=U64(root.GetProperty("endTick"),"/endTick");
        Object(root.GetProperty("start"),"/start");Array(root.GetProperty("ticks"),"/ticks",ReplayLog.MaxTicks);
    }
    private static JsonObject EncodeCommand(SequencedCommand item)
    {
        var c=item.Command!;
        string type=c switch {DeployDefinitionCommand=>"sd2.deploy-definition",DeployMarkerCommand=>"sd2.deploy-marker",RemoveMarkerCommand=>"sd2.remove-marker",_=>throw new InvalidOperationException("Unsupported command.")};
        var o=new JsonObject{["type"]=type,["version"]=1,["sequence"]=item.Sequence,["actingPlayer"]=S(c.ActingPlayer.Value),["source"]=S(c.Source.Value)};
        void Offset(Vec2 v){o["offsetX"]=v.X.ToString();o["offsetY"]=v.Y.ToString();}
        if(c is DeployDefinitionCommand d)Offset(d.Offset);
        if(c is DeployMarkerCommand m){Offset(m.Offset);o["emitEcho"]=m.EmitEcho;}
        return o;
    }
    private static SequencedCommand DecodeCommand(JsonElement e,string p)
    {
        Object(e,p);
        if(!e.TryGetProperty("type",out var t))throw Fail(SnapshotError.InvalidShape,P(p,"type"),"Required field missing.");
        string type=Text(t,P(p,"type"));
        string[] fields=["type","version","sequence","actingPlayer","source"];
        switch(type)
        {
            case "sd2.deploy-definition":Exact(e,p,[..fields,"offsetX","offsetY"]);break;
            case "sd2.deploy-marker":Exact(e,p,[..fields,"offsetX","offsetY","emitEcho"]);break;
            case "sd2.remove-marker":Exact(e,p,fields);break;
            default:throw Fail(SnapshotError.UnsupportedFormat,P(p,"type"),"Unknown command type.");
        }
        if(Int(e.GetProperty("version"),P(p,"version"))!=1)
            throw Fail(SnapshotError.UnsupportedFormat,P(p,"version"),"Unknown command version.");
        var sequence=e.GetProperty("sequence");
        if(sequence.ValueKind!=JsonValueKind.Number||!sequence.TryGetUInt32(out uint seq)||seq==0)
            throw Fail(SnapshotError.InvalidValue,P(p,"sequence"),"Expected nonzero UInt32.");
        var actor=Entity(e.GetProperty("actingPlayer"),P(p,"actingPlayer"));
        var source=Entity(e.GetProperty("source"),P(p,"source"));
        Vec2 Offset()=>new(Fixed(e.GetProperty("offsetX"),P(p,"offsetX")),Fixed(e.GetProperty("offsetY"),P(p,"offsetY")));
        SimulationCommand c=type switch
        {
            "sd2.deploy-definition"=>new DeployDefinitionCommand(actor,source,Offset()),
            "sd2.deploy-marker"=>new DeployMarkerCommand(actor,source,Offset(),Bool(e.GetProperty("emitEcho"),P(p,"emitEcho"))),
            _=>new RemoveMarkerCommand(actor,source)
        };
        return new(seq,c);
    }
}
