using Arch.Core;
using SD2.Experiments.ModApi;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SD2.Experiments.Rules;

public readonly record struct Meta(ulong Id, string Definition, ulong? Parent);
public sealed record EntityRow(ulong Id, string Definition, ulong? Parent, Dictionary<string, JsonNode> Components);
public sealed record Snapshot(string Format, string Engine, JsonObject Rules, string RulesHash, ModIdentity[] Mods,
    int Tick, ulong NextId, EntityRow[] Entities);
public sealed record SpawnCommand(int Tick, int Sequence, string Definition);
public sealed record Replay(string Format, Snapshot Initial, SpawnCommand[] Commands, int EndTick, string[] Hashes);

public sealed class ProbeWorld : IDisposable
{
    public const string Format = "sd2-t05-snapshot-1";
    public const string Engine = "t05-registry-arch-1";
    public const int Limit = 8192; // probe resource limit
    private readonly World world;
    private readonly Registry registry;
    private readonly RuleBook rules;
    private readonly RuleDocument definitions;
    private readonly SortedDictionary<ulong, (Entity Handle, string[] Types)> entities = [];
    private ulong nextId = 1;
    public int Tick { get; private set; }

    public ProbeWorld(RuleBook rules, Registry registry)
    {
        if (!registry.Frozen) throw new ArgumentException("registry not frozen");
        this.rules = rules; this.registry = registry; definitions = rules.Definitions;
        world = World.Create();
    }
    public void Spawn(string definition)
    {
        // Count expanded child instances before writes; cap probe at a small resource bound.
        int Count(string id)
        {
            int n = 1;
            foreach (var c in definitions.Entities[id].Children)
            { n += Count(c); if (n > Limit) throw new ArgumentException("entity expansion limit"); }
            return n;
        }
        if (!definitions.Entities.ContainsKey(definition) || Count(definition) > Limit - entities.Count)
            throw new ArgumentException("unknown definition or expansion limit");
        void Create(string id, ulong? parent)
        {
            var d = definitions.Entities[id];
            ulong eid = nextId; nextId = checked(nextId + 1);
            Attach(new(eid, id, parent, d.Components));
            foreach (var c in d.Children) Create(c, eid);
        }
        Create(definition, null);
    }
    private void Attach(EntityRow row)
    {
        var e = world.Create(new Meta(row.Id, row.Definition, row.Parent));
        string[] types = row.Components.Keys.Order(StringComparer.Ordinal).ToArray();
        foreach (var type in types) registry[type].Attach(world, e, row.Components[type]);
        entities.Add(row.Id, (e, types));
    }
    public void Step(IEnumerable<SpawnCommand> commands)
    {
        var sorted = commands.OrderBy(c => c.Sequence).ToArray();
        if (sorted.Any(c => c.Tick != Tick || c.Sequence < 0 || !definitions.Entities.ContainsKey(c.Definition)) ||
            sorted.Select(c => c.Sequence).Distinct().Count() != sorted.Length) throw new ArgumentException("invalid spawn batch");
        foreach (var cmd in sorted) Spawn(cmd.Definition);
        // Probe semantics: per-entity independent component updates, sorted ID/type.
        foreach (var entry in entities.Values)
            foreach (string type in entry.Types) registry[type].Update(world, entry.Handle);
        Tick = checked(Tick + 1);
    }
    public Snapshot Capture()
    {
        var rows = new List<EntityRow>();
        foreach (var (id, entry) in entities)
        {
            Meta m = world.Get<Meta>(entry.Handle);
            rows.Add(new(id, m.Definition, m.Parent,
                entry.Types.ToDictionary(t => t, t => registry[t].Capture(world, entry.Handle), StringComparer.Ordinal)));
        }
        return new(Format, Engine, rules.Export(), rules.Hash, registry.Manifest, Tick, nextId, rows.ToArray());
    }
    public static string Hash(Snapshot s) =>
        DataJson.Hash(DataJson.Node(s with { Entities = s.Entities.OrderBy(x => x.Id).ToArray() }));
    public static RuleBook Extract(Snapshot s, Registry registry)
    {
        // Rule-only extraction elsewhere does not activate mods. Here validate against selected local registry.
        if (s.Format != Format || s.Engine != Engine || s.Tick < 0) throw new ArgumentException("snapshot compatibility");
        if (DataJson.Hash(DataJson.Node(s.Mods)) != registry.ManifestHash) throw new ArgumentException("mod manifest mismatch");
        var r = RuleBook.Build(s.Rules, [], registry);
        if (r.Hash != s.RulesHash) throw new ArgumentException("rules hash mismatch");
        return r;
    }
    public static ProbeWorld Restore(Snapshot s, Registry registry)
    {
        var r = Extract(s, registry);
        if (s.NextId == 0 || s.Entities.Length > Limit || s.Entities.Any(x => x.Id == 0 || x.Id >= s.NextId))
            throw new ArgumentException("snapshot bounds");
        var byId = s.Entities.ToDictionary(x => x.Id);
        var definitions = r.Definitions;
        foreach (var row in s.Entities)
        {
            if (!definitions.Entities.TryGetValue(row.Definition, out var def) ||
                !row.Components.Keys.Order(StringComparer.Ordinal).SequenceEqual(def.Components.Keys.Order(StringComparer.Ordinal)))
                throw new ArgumentException($"unexpected component set for {row.Id}");
            foreach (var (id, node) in row.Components) registry[id].Normalize(node);
            // Snapshot references are stable IDs, never Arch handles.
            var seen = new HashSet<ulong> { row.Id };
            ulong? p = row.Parent;
            while (p is ulong pid)
            {
                if (!seen.Add(pid) || !byId.TryGetValue(pid, out var parent) || seen.Count > 48)
                    throw new ArgumentException($"invalid parent graph {row.Id}");
                p = parent.Parent;
            }
        }
        var sim = new ProbeWorld(r, registry);
        try
        {
            sim.Tick = s.Tick; sim.nextId = s.NextId;
            foreach (var row in s.Entities) sim.Attach(row);
            return sim;
        }
        catch { sim.Dispose(); throw; }
    }
    public static string Play(Replay replay, Registry registry)
    {
        if (replay.Format != "sd2-t05-replay-1" || replay.EndTick < replay.Initial.Tick ||
            replay.Hashes.Length != replay.EndTick - replay.Initial.Tick + 1 ||
            replay.Commands.Any(c => c.Tick < replay.Initial.Tick || c.Tick >= replay.EndTick))
            throw new ArgumentException("replay timeline");
        using var sim = Restore(replay.Initial with { Entities = replay.Initial.Entities.Reverse().ToArray() }, registry);
        if (Hash(sim.Capture()) != replay.Hashes[0]) throw new ArgumentException("replay initial hash");
        var grouped = replay.Commands.ToLookup(x => x.Tick);
        while (sim.Tick < replay.EndTick)
        {
            sim.Step(grouped[sim.Tick].Reverse());
            if (Hash(sim.Capture()) != replay.Hashes[sim.Tick - replay.Initial.Tick]) throw new ArgumentException($"replay desync at {sim.Tick}");
        }
        return Hash(sim.Capture());
    }
    public void Dispose() => world.Dispose();
}

public static class RuleExtraction
{
    // Data-only export from a recognized envelope. Never loads/activates DLL or arbitrary CLR type.
    // Hash integrity, NOT signature/trust or typed schema validation; latter needs compatible registry.
    public static JsonObject FromDocument(JsonObject doc)
    {
        JsonObject snapshot = doc["format"]?.GetValue<string>() switch
        {
            ProbeWorld.Format => doc,
            "sd2-t05-replay-1" => doc["initial"]?.AsObject() ?? throw new ArgumentException("missing initial state"),
            _ => throw new ArgumentException("unsupported container")
        };
        if (snapshot["format"]?.GetValue<string>() != ProbeWorld.Format) throw new ArgumentException("unsupported snapshot");
        var rules = snapshot["rules"]?.AsObject() ?? throw new ArgumentException("missing rules");
        if (DataJson.Hash(rules) != snapshot["rulesHash"]?.GetValue<string>()) throw new ArgumentException("rules hash mismatch");
        return (JsonObject)rules.DeepClone();
    }
}
