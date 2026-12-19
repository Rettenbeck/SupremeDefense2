using SD2.Experiments.ModApi;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SD2.Experiments.Rules;

public sealed record EntityDefinition(string[] Tags, Dictionary<string, JsonNode> Components, string[] Children);
public sealed record ResourceDefinition(string Label);
public sealed record MapDefinition(string[] Capabilities);
public sealed record FactionDefinition(string Hq, string[] Requires);
public sealed record RuleDocument(int SchemaVersion, string Id, Dictionary<string, ResourceDefinition> Resources,
    Dictionary<string, EntityDefinition> Entities, Dictionary<string, MapDefinition> Maps,
    Dictionary<string, FactionDefinition> Factions);

public sealed class RuleBook
{
    private readonly byte[] canonical;
    public string Hash { get; }
    // Immutable by copying at API boundary in this prototype (not optimized for hot-path access).
    public JsonObject Export() => DataJson.Parse(canonical).AsObject();
    public RuleDocument Definitions => DataJson.Read<RuleDocument>(Export());
    private RuleBook(JsonNode normalized)
    {
        canonical = DataJson.Canonical(normalized);
        if (canonical.Length > DataJson.LimitBytes) throw new ArgumentException("effective rules exceed size limit");
        Hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(canonical));
    }
    public static JsonObject Embedded(string name)
    {
        var a = Assembly.GetExecutingAssembly();
        string key = a.GetManifestResourceNames().Single(x => x.EndsWith(".Data." + name, StringComparison.Ordinal));
        using var s = a.GetManifestResourceStream(key)!;
        using var m = new MemoryStream(); s.CopyTo(m); return DataJson.Parse(m.ToArray()).AsObject();
    }
    public static RuleBook Build(JsonObject basis, IEnumerable<JsonObject> patches, Registry registry)
    {
        if (!registry.Frozen) throw new InvalidOperationException("register all mods before rules");
        // Validate schema version before patches; only object-root merges, no schema rewrite.
        if (basis["schemaVersion"]?.GetValue<int>() != 1) throw new ArgumentException("rules schema version");
        var candidate = (JsonObject)basis.DeepClone();
        foreach (var patch in patches)
        {
            if (patch.ContainsKey("schemaVersion")) throw new ArgumentException("patch cannot change schema version");
            Merge(candidate, patch);
        }
        var doc = DataJson.Read<RuleDocument>(candidate);
        if (doc.SchemaVersion != 1 || !DataJson.Id(doc.Id)) throw new ArgumentException("rules schema/id");
        if (doc.Entities.Count is < 1 or > 2048) throw new ArgumentException("entity definition count");
        CheckIds(doc.Entities.Keys); CheckIds(doc.Resources.Keys); CheckIds(doc.Maps.Keys); CheckIds(doc.Factions.Keys);
        foreach (var (id, r) in doc.Resources)
            if (r is null || string.IsNullOrWhiteSpace(r.Label)) throw new ArgumentException($"resource {id}");
        foreach (var (id, entity) in doc.Entities)
        {
            if (entity is null || entity.Components.Count == 0) throw new ArgumentException($"missing components {id}");
            CheckIds(entity.Tags); CheckIds(entity.Components.Keys);
            foreach (string child in entity.Children)
                if (!doc.Entities.ContainsKey(child)) throw new ArgumentException($"unresolved child {id} -> {child}");
            foreach (string key in entity.Components.Keys.ToArray())
            {
                try { entity.Components[key] = registry[key].Normalize(entity.Components[key]); }
                catch (Exception ex) when (ex is ArgumentException or JsonException)
                { throw new ArgumentException($"definition {id} component {key}: {ex.Message}", ex); }
            }
            if (entity.Components.TryGetValue("core:cost", out var cost) &&
                !doc.Resources.ContainsKey(DataJson.Read<Cost>(cost).Resource))
                throw new ArgumentException($"unresolved cost resource {id}");
            if (entity.Components.TryGetValue("core:weapon", out var weapon))
            {
                string projectile = DataJson.Read<Weapon>(weapon).Projectile;
                if (!doc.Entities.TryGetValue(projectile, out var p) || !p.Components.ContainsKey("core:projectile"))
                    throw new ArgumentException($"unresolved or incompatible projectile {id} -> {projectile}");
            }
        }
        // DFS with bounded depth (includes duplicate child instances as valid).
        var visiting = new HashSet<string>(StringComparer.Ordinal);
        var done = new Dictionary<string, int>(StringComparer.Ordinal);
        int Height(string id)
        {
            if (done.TryGetValue(id, out int h)) return h;
            if (visiting.Count >= 48 || !visiting.Add(id)) throw new ArgumentException($"child cycle or depth limit at {id}");
            int height = 1;
            foreach (string child in doc.Entities[id].Children) height = Math.Max(height, 1 + Height(child));
            if (height > 48) throw new ArgumentException($"child depth limit at {id}");
            visiting.Remove(id); done.Add(id,height); return height;
        }
        foreach (var id in doc.Entities.Keys) Height(id);
        foreach (var (id, m) in doc.Maps)
        {
            if (m is null) throw new ArgumentException($"map {id}");
            CheckIds(m.Capabilities);
        }
        foreach (var (id, f) in doc.Factions)
        {
            if (f is null || !doc.Entities.ContainsKey(f.Hq)) throw new ArgumentException($"invalid HQ {id}");
            CheckIds(f.Requires);
        }
        return new(DataJson.Node(doc));
    }
    private static void CheckIds(IEnumerable<string> ids)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ids) if (id is null || !DataJson.Id(id) || !set.Add(id)) throw new ArgumentException($"invalid/duplicate id {id}");
    }
    // RFC 7396-style object merge subset: object recurse, null delete, arrays/scalars replace.
    private static void Merge(JsonObject target, JsonObject patch)
    {
        foreach (var (key, value) in patch)
        {
            if (value is null) { target.Remove(key); continue; }
            if (value is JsonObject obj)
            {
                if (target[key] is not JsonObject nested) { nested = new JsonObject(); target[key] = nested; }
                Merge(nested, obj);
            }
            else target[key] = value.DeepClone();
        }
    }
    public string[] MissingCapabilities(string faction, string map)
    {
        var d = Definitions;
        return d.Factions[faction].Requires.Except(d.Maps[map].Capabilities, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    }
}
