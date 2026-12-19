using SD2.Experiments.ModApi;
using SD2.Experiments.Rules;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

static void Check(bool value, string what)
{
    if (!value) throw new Exception("FAIL " + what);
}
static void Reject(Action action, string what)
{
    try { action(); }
    catch (Exception ex) when (ex is ArgumentException or JsonException or InvalidOperationException)
    { Console.WriteLine($"REJECT_PASS {what}: {ex.Message}"); return; }
    throw new Exception("FAILED TO REJECT " + what);
}
static JsonObject Obj(string s) => DataJson.Parse(s).AsObject();
static LocalManifest Manifest(string path) => new(new("demo:mod", "1.0.0", 1,
    Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), []),
    "SD2.Experiments.ModExample.ChargeMod");
static Registry Plain()
{
    var registry = new Registry(); registry.RegisterCore(); registry.Freeze(); return registry;
}
static Registry WithMod(string path, bool negative = false)
{
    var registry = new Registry(); registry.RegisterCore();
    var m = Manifest(path);
    if (negative)
    {
        Reject(() => registry.LoadTrusted(path, m with { Identity = m.Identity with { Sha256 = new string('0',64) } }), "dll checksum");
        Reject(() => registry.LoadTrusted(path, m with { Identity = m.Identity with { Requires = ["other:mod"] } }), "dependency");
        Reject(() => registry.LoadTrusted(path, m with { Identity = m.Identity with { ApiVersion = 2 } }), "api mismatch");
    }
    registry.LoadTrusted(path, m); registry.Freeze();
    return registry;
}

if (args is ["--extract", var input, var output])
{
    var node = DataJson.Parse(File.ReadAllBytes(input)).AsObject();
    File.WriteAllText(output, DataJson.Pretty(RuleExtraction.FromDocument(node)));
    Console.WriteLine("EXTRACT_PASS no mod loaded");
    return;
}
if (args is ["--verify", var dll, var replayPath])
{
    var mods = WithMod(Path.GetFullPath(dll));
    var loadedReplay = DataJson.Read<Replay>(File.ReadAllBytes(replayPath));
    Console.WriteLine($"MOD_REPLAY_PASS hash={ProbeWorld.Play(loadedReplay,mods)}");
    return;
}
if (args.Length != 2) throw new ArgumentException("Use <explicitly trusted local T05.Mod.dll> <output-directory> or --extract / --verify");
string path = Path.GetFullPath(args[0]), outputDir = args[1];
Directory.CreateDirectory(outputDir);
void Write(string name, JsonNode n) => File.WriteAllText(Path.Combine(outputDir, name), DataJson.Pretty(n));

var plain = Plain();
var basis = RuleBook.Embedded("default-rules.json");
var patchA = RuleBook.Embedded("patch-balance.json");
var patchB = RuleBook.Embedded("patch-mod.json");
var standard = RuleBook.Build(basis, [], plain);
Check(standard.Definitions.Entities.Count == 4, "embedded defaults");
Write("default-rules.json", standard.Export());
Check(RuleBook.Build(Obj(DataJson.Pretty(standard.Export())), [], plain).Hash == standard.Hash, "export import");
Console.WriteLine($"DEFAULT_PASS embeddedEntities=4 hash={standard.Hash}");
Reject(() => RuleBook.Build(basis, [patchB], plain), "unregistered mod component");
Reject(() => DataJson.Parse("""{"id":"a","id":"b"}"""), "duplicate JSON property");
Reject(() => DataJson.Parse("""{"value":9007199254740993}"""), "unsafe JSON integer");
Reject(() => DataJson.Parse("""{"value":1.25}"""), "floating JSON number");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:shell":null}}""")], plain), "dangling projectile");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:tower":{"children":["core:tower"]}}}""")], plain), "child cycle");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:tower":{"components":{"core:health":{"maximun":4}}}}}""")], plain), "typo in typed field");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:tower":{"components":{"core:health":{"maximum":null}}}}}""")], plain), "removed required property");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:weapon_cannon":{"components":{"core:weapon":{"range":"1.0000001"}}}}}""")], plain), "fixed precision");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:tower":{"components":{"core:cost":{"resource":"core:nope"}}}}}""")], plain), "resource reference");
Reject(() => RuleBook.Build(basis, [Obj("""{"schemaVersion":2}""")], plain), "patch schema change");
Reject(() => RuleBook.Build(basis, [Obj("""{"entities":{"core:tower":{"components":{"core:cost":{"amount":null}}}}}""")], plain), "removed zero-valid property");
Check(DataJson.Hash(Obj("""{"s":"\u0041","z":3}""")) == DataJson.Hash(Obj("""{"z":3,"s":"A"}""")), "string escapes and order");
Check(DataJson.Hash(Obj("""{"x":[1,2]}""")) != DataJson.Hash(Obj("""{"x":[2,1]}""")), "array order matters");
Check(DataJson.Read<ulong>(DataJson.Node(ulong.MaxValue)) == ulong.MaxValue &&
    DataJson.Read<long>(DataJson.Node(long.MinValue)) == long.MinValue, "full 64-bit exact");
Check(Fixed6.Parse("12.500000").Raw == 12_500_000 && Fixed6.Parse("-9223372036854.775808").Raw == long.MinValue &&
    Fixed6.Parse("0.000001").Raw == 1, "fixed point exact");
Reject(() => Fixed6.Parse("9223372036854.775808"), "fixed overflow");
Console.WriteLine("JSON_PASS duplicate unsafe-int exact-int64 fixed6 canonical-order");

var modsRegistry = WithMod(path, negative:true);
Check(modsRegistry.Manifest.Length == 1, "one trusted mod");
Check(!AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "T05.Rules")
    .GetReferencedAssemblies().Any(a => a.Name == "T05.Mod"), "host has no mod assembly ref");
Reject(() => modsRegistry.LoadTrusted(path, Manifest(path)), "registry frozen");
var rules = RuleBook.Build(basis, [patchA, patchB], modsRegistry);
var reversed = RuleBook.Build(basis, [patchB, patchA], modsRegistry);
var def = rules.Definitions;
Check(!def.Entities.ContainsKey("core:obsolete") &&
    def.Entities.ContainsKey("demo:charged_tower") &&
    def.Entities["core:tower"].Tags.SequenceEqual(new[]{"core:tower","core:armored"}), "delete add and array replace");
var weapon = DataJson.Read<Weapon>(def.Entities["core:weapon_cannon"].Components["core:weapon"]);
Check(weapon.Range.Raw == 18_000_000 && weapon.CooldownTicks == 25 && weapon.Projectile == "core:shell", "patch priority and deep merge");
Check(DataJson.Read<Weapon>(reversed.Definitions.Entities["core:weapon_cannon"].Components["core:weapon"]).Range.Raw == 16_250_000 &&
    reversed.Hash != rules.Hash, "reversed patch order differs");
Check(RuleBook.Build(rules.Export(), [], modsRegistry).Hash == rules.Hash, "effective rules alone");
JsonNode Reorder(JsonNode n)
{
    if (n is JsonObject ob)
    {
        var reordered = new JsonObject();
        foreach (var (k,v) in ob.Reverse()) reordered.Add(k, v is null ? null : Reorder(v));
        return reordered;
    }
    if (n is JsonArray a)
        return new JsonArray(a.Select(x => x is null ? null : Reorder(x)).ToArray());
    return n.DeepClone();
}
Check(RuleBook.Build(Reorder(rules.Export()).AsObject(), [], modsRegistry).Hash == rules.Hash, "object order independent");
var equivalent = RuleBook.Build(basis, [patchA, patchB, Obj("""{"entities":{"core:weapon_cannon":{"components":{"core:weapon":{"range":"18.000000"}}}}}""")], modsRegistry);
Check(equivalent.Hash == rules.Hash, "normalized decimal spelling");
Check(rules.MissingCapabilities("core:example","core:maze").Length == 0 &&
    rules.MissingCapabilities("core:example","core:fixed").SequenceEqual(new[]{"core:mazing"}), "compatibility");
var exported = rules.Export(); exported["id"] = "demo:tampered";
Check(rules.Definitions.Id == "demo:custom", "immutable effective rules");
Write("patch-balance.json", patchA); Write("patch-mod.json",patchB); Write("effective-rules.json",rules.Export());
Write("local-mod-manifest.json",DataJson.Node(Manifest(path)));
Console.WriteLine($"RULES_PASS effectiveEntities={def.Entities.Count} range={weapon.Range} cooldownTicks={weapon.CooldownTicks} hash={rules.Hash} reversedHash={reversed.Hash}");
Console.WriteLine("COMPATIBILITY_PASS maze=allowed fixed=missing_core:mazing");

using var sim = new ProbeWorld(rules,modsRegistry);
sim.Spawn("core:tower");
Snapshot initial = sim.Capture();
const int end = 12, checkpoint = 5;
var commands = new SpawnCommand[] { new(3,0,"demo:charged_tower"), new(7,0,"demo:charged_tower") };
var hashes = new List<string>{ProbeWorld.Hash(initial)};
ProbeWorld? resume = null; Snapshot? saved = null;
try
{
    while (sim.Tick < end)
    {
        var batch = commands.Where(c => c.Tick == sim.Tick).ToArray();
        sim.Step(batch);
        hashes.Add(ProbeWorld.Hash(sim.Capture()));
        if (resume != null)
        {
            resume.Step(batch);
            Check(ProbeWorld.Hash(resume.Capture()) == hashes[^1], "resumed hash " + sim.Tick);
        }
        if (sim.Tick == checkpoint)
        {
            saved = sim.Capture();
            Write("snapshot.json",DataJson.Node(saved));
            var decoded = DataJson.Read<Snapshot>(File.ReadAllBytes(Path.Combine(outputDir,"snapshot.json")));
            resume = ProbeWorld.Restore(decoded with { Entities = decoded.Entities.Reverse().ToArray() },modsRegistry);
            Check(ProbeWorld.Hash(resume.Capture()) == hashes[^1], "snapshot roundtrip");
        }
    }
}
finally { resume?.Dispose(); }

var final = sim.Capture();
var total = DataJson.Read<ulong>(final.Entities[0].Components["demo:charge"]["total"]!);
Check(total == 9_007_199_254_741_029UL && final.Entities.Length == 6 &&
    final.Entities[1].Parent == final.Entities[0].Id && final.NextId == 7, "dynamic mod update and hierarchy");
Replay replay = new("sd2-t05-replay-1",initial,commands,end,hashes.ToArray());
Write("replay.json",DataJson.Node(replay));
Check(ProbeWorld.Play(DataJson.Read<Replay>(File.ReadAllBytes(Path.Combine(outputDir,"replay.json"))),modsRegistry) == hashes[^1], "mod replay");
Check(DataJson.Hash(RuleExtraction.FromDocument(DataJson.Node(saved!).AsObject())) == rules.Hash &&
    DataJson.Hash(RuleExtraction.FromDocument(DataJson.Node(replay).AsObject())) == rules.Hash, "export rules from both");
Reject(() => ProbeWorld.Restore(saved!,plain), "missing mod");
Reject(() => ProbeWorld.Restore(saved! with { Mods = [modsRegistry.Manifest[0] with { Version = "2.0.0" }] },modsRegistry), "mod version mismatch");
Reject(() => ProbeWorld.Restore(saved! with { Mods = [modsRegistry.Manifest[0] with { Sha256 = new string('0',64) }] },modsRegistry), "mod checksum mismatch");
Reject(() => ProbeWorld.Restore(saved! with { RulesHash = "changed" },modsRegistry), "rules integrity mismatch");
var bad = saved! with { Entities = saved!.Entities.ToArray() };
bad.Entities[0] = bad.Entities[0] with { Parent = bad.Entities[0].Id };
Reject(() => ProbeWorld.Restore(bad,modsRegistry), "parent cycle in save");
bad = saved! with { Entities = saved!.Entities.ToArray() };
bad.Entities[0] = bad.Entities[0] with { Components = new(bad.Entities[0].Components) };
bad.Entities[0].Components["fake:component"] = new JsonObject();
Reject(() => ProbeWorld.Restore(bad,modsRegistry), "unknown saved component");
Console.WriteLine($"MOD_STATE_PASS ticks={end} checkpoint={checkpoint} entities={final.Entities.Length} total={total} hash={hashes[^1]} rulesHash={rules.Hash} dllHash={modsRegistry.Manifest[0].Sha256}");
Console.WriteLine("T05_PASS");
