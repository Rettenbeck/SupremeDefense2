using SD2.Experiments.Ecs;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length == 4 && args[0] == "--mod")
{
    ModProbe.Run(args[1], args[2], args[3]);
    return;
}

const int enemies = 10_000, projectiles = 5_000, churn = 100, samples = 300, warmup = 60;
var factories = new (string Name, Func<IStore> Make)[]
{
    ("SimpleColumns", () => new SimpleStore()), ("Arch", () => new ArchStore()),
    ("Friflo", () => new FrifloStore()), ("Flecs.NET", () => new FlecsStore())
};
if (args.Length != 0 && args[0] == "--candidate")
    factories = factories.Where(x => x.Name == args[1]).ToArray();
if (factories.Length == 0) throw new ArgumentException("Unknown candidate");

Row[] start = Initial();
string? baseline = null;
Console.WriteLine($"SDK runtime: {Environment.Version}; OS: {Environment.OSVersion}; logical CPU: {Environment.ProcessorCount}");
Console.WriteLine($"Entities={start.Length}; enemies={enemies}; projectiles={projectiles}; churn={churn}/tick; warmup={warmup}; samples={samples}");

foreach (var (name, make) in factories)
{
    using var a = make();
    using var b = make();
    Fill(a, start);
    Fill(b, start.Reverse());
    bool rawEqual = a.QueryIds().SequenceEqual(b.QueryIds());
    Require(Hash(a) == Hash(b), name + " initial hash");
    for (int tick = 0; tick < warmup; ++tick) { Step(a, tick); Step(b, tick); }
    Require(Hash(a) == Hash(b), name + " ordered canonical state");
    var json = JsonSerializer.Serialize(a.Snapshot());
    using var restored = make();
    Fill(restored, JsonSerializer.Deserialize<Row[]>(json) ?? throw new Exception("null state"));
    Require(Hash(restored) == Hash(a), name + " roundtrip");
    for (int tick = warmup; tick < warmup + 50; ++tick) { Step(a, tick); Step(restored, tick); }
    Require(Hash(a) == Hash(restored), name + " continued roundtrip");
    // Transfer is a regular component mutation. Then cascade a weapon manually by
    // stable parent ID; projectile source is not parented to the tower.
    a.Transfer(20_001, 2);
    var snapshot = a.Snapshot();
    Require(snapshot.Single(r => r.Meta.Id == 20_001).Meta.Owner == 2, "transfer");
    Require(snapshot.Single(r => r.Meta.Id == 30_001).Meta.Parent == 20_001, "parent unchanged");
    foreach (var child in snapshot.Where(r => r.Meta.Parent == 20_001))
        a.Delete(child.Meta.Id);
    a.Delete(20_001);
    var after = a.Snapshot();
    Require(!after.Any(r => r.Meta.Parent == 20_001), "cascade");
    Require(after.Count(r => r.Meta.Kind == 6) == projectiles, "independent projectiles");

    using var timed = make();
    Fill(timed, start);
    for (int tick = 0; tick < warmup; ++tick) Step(timed, tick);
    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    var times = new double[samples];
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    int gc0 = GC.CollectionCount(0);
    for (int i = 0; i < samples; i++)
    {
        long t = Stopwatch.GetTimestamp();
        Step(timed, warmup + i);
        times[i] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }
    allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
    int gc0Delta = GC.CollectionCount(0) - gc0;
    string hash = Hash(timed);
    baseline ??= hash;
    Require(hash == baseline, name + " matches baseline");
    Array.Sort(times);
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        candidate = name, roundtrip = true, rawQueryOrderEqual = rawEqual, hash,
        medianMs = times[samples / 2], p95Ms = times[(int)Math.Ceiling(samples * .95) - 1],
        p99Ms = times[(int)Math.Ceiling(samples * .99) - 1],
        bytesPerTick = allocated / samples, gen0Collections = gc0Delta
    }));
}

Row[] Initial()
{
    var list = new List<Row>();
    for (int id = 1; id <= 8; id++) list.Add(new(new(id, 1, 0, 0), null, null, null));
    list.Add(new(new(9, 2, 0, 0), null, null, null)); // team
    for (int id = 1000; id < 1000 + enemies; id++)
        list.Add(new(new(id, 3, 0, 0), new(id % 4096, id / 4096), new(id % 5 + 1, 1), null));
    for (int i = 1; i <= 1000; i++)
        list.Add(new(new(20_000 + i, 4, i % 8 + 1, 0), new(i * 2, i), null, null));
    for (int i = 1; i <= 1500; i++)
        list.Add(new(new(30_000 + i, 5, i % 8 + 1, 20_001 + (i - 1) % 1000), null, null, null));
    for (int i = 0; i < projectiles; i++) list.Add(Projectile(40_000 + i));
    return list.ToArray();
}

Row Projectile(int id) => new(new(id, 6, 1, 0), new(id % 4096, 10), new(6, -2), null);
void Fill(IStore s, IEnumerable<Row> rows) { foreach (var r in rows) s.Create(r); }
void Step(IStore s, int tick)
{
    s.Move();
    for (int i = 0; i < churn; ++i)
    {
        int n = tick * churn + i;
        s.Delete(40_000 + n);
        s.Create(Projectile(40_000 + projectiles + n));
        s.SetStatus(1000 + (n % enemies), (tick / (enemies / churn)) % 2 == 0);
    }
}
static string Hash(IStore s) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(s.Snapshot())));
static void Require(bool ok, string name) { if (!ok) throw new InvalidOperationException(name); }
