using System.Diagnostics;
using System.Text.Json;
using SD2.Experiments.Determinism;

static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}
static void Throws<T>(Action action) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}");
}
static string Hash(Simulation s) => StateCodec.Hash(s.Capture());

static void NumericTests()
{
    Check((Fix.Ratio(1, 3) * Fix.Units(3)).Raw == 999_999, "multiply");
    Check(Fix.Ratio(-1, 3).Raw == -333_333, "negative truncation");
    Check((Fix.Units(-2) / Fix.Units(3)).Raw == -666_666, "divide");
    Check((Fix.Units(4096) * Fix.Units(4096)).Raw == 16_777_216_000_000L, "wide multiply");
    var dist = Fix.SquaredDistance(Fix.Units(0), Fix.Units(0), Fix.Units(4096), Fix.Units(4096));
    Check(dist == (Int128)2 * 4096 * 4096 * Fix.Scale * Fix.Scale && dist > long.MaxValue, "map diagonal");
    Throws<OverflowException>(() => _ = new Fix(long.MaxValue) + new Fix(1));
    Throws<OverflowException>(() => _ = new Fix(long.MaxValue) * Fix.Units(2));
    Throws<DivideByZeroException>(() => _ = Fix.Units(1) / new Fix(0));
    foreach (long rate in new long[] {1, -1, 1_000_003, -1_000_003, 100 * Fix.Scale})
    {
        int rem = 0; long total = 0;
        for (int i = 0; i < 30; i++) total += Fix.PerTick(rate, ref rem, 30);
        Check(total == rate && rem == 0, "flow conservation");
    }
    var pcg = new Pcg32(42, 54);
    uint[] known = [0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e];
    foreach (uint k in known) Check(pcg.Next() == k, "PCG reference vector");
    var restored = Pcg32.FromState(pcg.State, pcg.Increment);
    for (int i = 0; i < 1000; i++) Check(pcg.Bounded(7) == restored.Bounded(7), "RNG restore");
    var spawnA = new Pcg32(123, 1); var spawnB = new Pcg32(123, 1);
    var combat = new Pcg32(123, 2);
    for (int i = 0; i < 1000; i++)
    {
        combat.Next(); combat.Next();
        Check(spawnA.Next() == spawnB.Next(), "separate RNG streams");
    }
    Throws<ArgumentException>(() => Pcg32.FromState(0, 2));
    Throws<ArgumentOutOfRangeException>(() => pcg.Bounded(0));
    Console.WriteLine($"NUMERIC_PASS diagonalRawSquared={dist} pcgReference=6 flowTests=5");
}

static Command[] Commands(int endTick)
{
    var list = new List<Command>();
    for (int t = 0; t < endTick; t += 13)
    {
        for (int p = 0; p < 8; p++)
        {
            list.Add(new(t, p * 3, p, "spawn", 0, 0));
            list.Add(new(t, p * 3 + 1, p, "boost", (ulong)p + 1, (t + p) % 201 - 100));
            // Unauthorized or nonexistent agent, must not modify state.
            list.Add(new(t, p * 3 + 2, p, "boost", (ulong)((p + 1) % 8) + 1, 42));
        }
    }
    return list.ToArray();
}

static string PlayReplay(Replay replay, bool reverse)
{
    Check(replay.Format == "sd2-t03-replay-1" && replay.EndTick >= replay.Initial.Tick &&
        replay.Hashes.Length == replay.EndTick - replay.Initial.Tick + 1 &&
        replay.Commands.All(x => x.Tick >= replay.Initial.Tick && x.Tick < replay.EndTick),
        "replay bounds");
    using var sim = Simulation.From(reverse ? replay.Initial with { Agents = replay.Initial.Agents.Reverse().ToArray() } : replay.Initial);
    Check(Hash(sim) == replay.Hashes[0], "replay initial hash");
    var lookup = replay.Commands.ToLookup(x => x.Tick);
    while (sim.Tick < replay.EndTick)
    {
        var batch = lookup[sim.Tick];
        sim.Step(reverse ? batch.Reverse() : batch);
        Check(Hash(sim) == replay.Hashes[sim.Tick - replay.Initial.Tick], $"replay hash at tick {sim.Tick}");
    }
    return Hash(sim);
}

if (args is ["--replay", var file])
{
    var r = JsonSerializer.Deserialize<Replay>(File.ReadAllText(file), StateCodec.Json)!;
    Console.WriteLine($"REPLAY_PASS ticks={r.EndTick - r.Initial.Tick} hash={PlayReplay(r, true)}");
    return;
}
if (args.Length != 1) throw new ArgumentException("Use output-directory or --replay replay.json");
string dir = args[0]; Directory.CreateDirectory(dir);
NumericTests();
const int end = 600, checkpoint = 217;
const int agents = 2048;
var control = Simulation.Initial(7, 8) with { Gold = [8, 0, 0, 0, 0, 0, 0, 0] };
using (var validation = Simulation.From(control))
{
    var conflicting = new Command[] { new(0, 4, 0, "spawn", 0, 0), new(0, 3, 0, "spawn", 0, 0),
        new(0, 2, 1, "boost", 1, 100), new(0, 1, 0, "boost", 1, -30) };
    validation.Step(conflicting);
    var result = validation.Capture();
    Check(result.Gold[0] == 0 && result.Agents.Length == 9 && validation.Rejected == 2 &&
        result.Agents.Single(a => a.Id == 1).RateX == -3 * Fix.Scale, "owner and resource validation");
    Console.WriteLine("COMMAND_PASS conflict=1 acceptedSpawn=1 rejectedSpawn=1 rejectedForeignBoost=1");
}
var initial = Simulation.Initial(20261218, agents);
var commands = Commands(end);
var grouped = commands.ToLookup(c => c.Tick);
using var simA = Simulation.From(initial);
using var simB = Simulation.From(initial with { Agents = initial.Agents.Reverse().ToArray() });
string[] hashes = new string[end + 1];
hashes[0] = Hash(simA);
Check(hashes[0] == Hash(simB), "initial order");
Throws<ArgumentException>(() => simA.Step([new(0, 0, 0, "spawn", 0, 0), new(0, 0, 1, "spawn", 0, 0)]));
Check(Hash(simA) == hashes[0], "malformed batch atomicity");
Simulation? resumed = null;
Snapshot? saved = null;
var sw = Stopwatch.StartNew();
try
{
    for (int t = 0; t < end; t++)
    {
        simA.Step(grouped[t]);
        simB.Step(grouped[t].Reverse());
        hashes[t + 1] = Hash(simA);
        Check(Hash(simB) == hashes[t + 1], $"reverse order at {t + 1}");
        if (resumed != null)
        {
            resumed.Step(grouped[t]);
            Check(Hash(resumed) == hashes[t + 1], $"resume at {t + 1}");
        }
        if (simA.Tick == checkpoint)
        {
            saved = simA.Capture();
            string json = JsonSerializer.Serialize(saved, StateCodec.Json);
            File.WriteAllText(Path.Combine(dir, "snapshot.json"), json);
            resumed = Simulation.From(JsonSerializer.Deserialize<Snapshot>(json, StateCodec.Json)!);
            Check(Hash(resumed) == hashes[t + 1], "snapshot roundtrip");
        }
    }
    Check(simA.Rejected > 0 && simB.Rejected == simA.Rejected && simA.Count != agents, "commands and churn");
    Console.WriteLine($"SIM_PASS ticks={end} checkpoint={checkpoint} initialAgents={agents} finalAgents={simA.Count} commands={commands.Length} rejected={simA.Rejected} elapsedMs={sw.Elapsed.TotalMilliseconds:F1} hash={hashes[end]}");
}
finally { resumed?.Dispose(); }

var replay = new Replay("sd2-t03-replay-1", initial, commands, end, hashes);
var path = Path.Combine(dir, "replay.json");
File.WriteAllText(path, JsonSerializer.Serialize(replay, StateCodec.Json));
Check(PlayReplay(JsonSerializer.Deserialize<Replay>(File.ReadAllText(path), StateCodec.Json)!, true) == hashes[end], "replay");
var fromSave = new Replay(replay.Format, saved!, commands.Where(x => x.Tick >= checkpoint).ToArray(), end, hashes[checkpoint..]);
Check(PlayReplay(fromSave, true) == hashes[end], "loaded-game replay");
Console.WriteLine($"REPLAY_PASS fullTicks={end} fromSaveTicks={end - checkpoint} hash={hashes[end]}");
var final = simA.Capture();
var altered = final with { Agents = final.Agents.ToArray() };
altered.Agents[0] = altered.Agents[0] with { Hp = altered.Agents[0].Hp + 1 };
Check(StateCodec.Hash(final) != StateCodec.Hash(altered), "desync detection");
Check(StateCodec.FirstDifference(final, altered) == $"Entity[{final.Agents[0].Id}].Vital.Hp", "desync location");
Check(StateCodec.Hash(final with { NextId = final.NextId + 1 }) != hashes[end], "allocator hash");
Check(StateCodec.Hash(final with { Combat = final.Combat with { State = final.Combat.State ^ 1 } }) != hashes[end], "rng hash");
Console.WriteLine($"DESYNC_PASS firstDifference={StateCodec.FirstDifference(final, altered)}");

using var perf = Simulation.From(Simulation.Initial(42, 10_000));
double[] ms = new double[300];
for (int t = 0; t < 60; t++) perf.Step([]);
long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < ms.Length; i++)
{
    long start = Stopwatch.GetTimestamp();
    perf.Step([]);
    ms[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
}
long bytes = GC.GetAllocatedBytesForCurrentThread() - bytesBefore;
Array.Sort(ms);
Console.WriteLine(JsonSerializer.Serialize(new { test = "10k-arch-step", samples = ms.Length, initialAgents = 10_000,
    finalAgents = perf.Count, medianMs = ms[ms.Length / 2], p95Ms = ms[(int)Math.Ceiling(ms.Length * .95) - 1],
    managedBytesPerTick = bytes / ms.Length, hashAfter = Hash(perf) }));
