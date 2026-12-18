using Arch.Core;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SD2.Experiments.Determinism;

public readonly record struct Rules(int TicksPerSecond, int DamageMax, long SpawnPrice);
public readonly record struct Body(ulong Id, int Owner, long X, long Y, long RateX, long RateY,
    int RemainderX, int RemainderY, int Hp);
public readonly record struct AgentId(ulong Value);
public record struct Motion(long X, long Y, long RateX, long RateY, int RemainderX, int RemainderY);
public record struct Vital(int Owner, int Hp);
public readonly record struct RngState(ulong State, ulong Increment);
public readonly record struct Command(int Tick, int Sequence, int Player, string Kind, ulong Target, int Value);
public sealed record Snapshot(string Format, string Engine, Rules Rules, string[] Mods, ulong Seed, int Tick,
    ulong NextId, RngState Spawn, RngState Combat, long[] Gold, Body[] Agents);
public sealed record Replay(string Format, Snapshot Initial, Command[] Commands, int EndTick, string[] Hashes);

public sealed class Simulation : IDisposable
{
    public const string Format = "sd2-t03-snapshot-1";
    public const string Engine = "t03-pcg32-decimal6-arch-1";
    private readonly World world = World.Create();
    private readonly Dictionary<ulong, Entity> entities = new();
    private readonly QueryDescription motionQuery = new QueryDescription().WithAll<Motion>();
    private readonly QueryDescription combatQuery = new QueryDescription().WithAll<AgentId, Vital>();
    private readonly List<ulong> ready = new();
    private readonly Rules rules;
    private readonly ulong seed;
    private readonly long[] gold;
    private Pcg32 spawn, combat;
    private ulong nextId;
    public int Tick { get; private set; }
    public int Rejected { get; private set; } // telemetry, not used for future gameplay
    public int Count => entities.Count;

    private Simulation(Snapshot s)
    {
        if (s.Format != Format || s.Engine != Engine || s.Mods.Length != 0 ||
            s.Rules.TicksPerSecond != 30 || s.Rules.DamageMax is < 1 or > 100 ||
            s.Rules.SpawnPrice < 0 || s.Gold.Length != 8 || s.Gold.Any(x => x < 0) ||
            s.Tick < 0 || s.NextId == 0 ||
            s.Spawn.Increment != 3 || s.Combat.Increment != 5 ||
            s.Agents.Any(x => x.Id == 0 || x.Id >= s.NextId ||
                x.Owner is < 0 or >= 8 || x.Hp <= 0 ||
                Math.Abs((long)x.RemainderX) >= 30 || Math.Abs((long)x.RemainderY) >= 30) ||
            s.Agents.Select(x => x.Id).Distinct().Count() != s.Agents.Length)
            throw new ArgumentException("Invalid T03 snapshot");
        rules = s.Rules;
        seed = s.Seed;
        Tick = s.Tick;
        nextId = s.NextId;
        gold = (long[])s.Gold.Clone();
        spawn = Pcg32.FromState(s.Spawn.State, s.Spawn.Increment);
        combat = Pcg32.FromState(s.Combat.State, s.Combat.Increment);
        foreach (var b in s.Agents) Create(b);
    }

    public static Simulation From(Snapshot s) => new(s);
    public static Snapshot Initial(ulong seed, int count)
    {
        var a = new Body[count];
        for (int i = 0; i < count; i++)
            a[i] = new((ulong)i + 1, i % 8, (i % 512) * Fix.Scale, (i / 512) * Fix.Scale,
                1_000_003 + i % 7, -(500_003 + i % 5), 0, 0, 120);
        var s = new Pcg32(seed, 1);
        var c = new Pcg32(seed, 2);
        return new(Format, Engine, new(30, 9, 8), [], seed, 0, (ulong)count + 1,
            new(s.State, s.Increment), new(c.State, c.Increment),
            Enumerable.Repeat(50L, 8).ToArray(), a);
    }
    private void Create(Body b)
    {
        var e = world.Create(new AgentId(b.Id), new Motion(b.X, b.Y, b.RateX, b.RateY, b.RemainderX, b.RemainderY),
            new Vital(b.Owner, b.Hp));
        entities.Add(b.Id, e);
    }
    private void Spawn(int player)
    {
        ulong id = nextId++;
        Create(new(id, player, spawn.Bounded(4096) * Fix.Scale, spawn.Bounded(4096) * Fix.Scale,
            Fix.Scale + spawn.Bounded(1_000), -Fix.Scale / 3, 0, 0, 120));
    }

    public void Step(IEnumerable<Command> batch)
    {
        // Host-assigned sequence, not transport arrival order. Reject malformed batch before mutation.
        var commands = batch.OrderBy(x => x.Sequence).ToArray();
        if (commands.Any(x => x.Tick != Tick || x.Sequence < 0 || x.Player is < 0 or >= 8) ||
            commands.Select(x => x.Sequence).Distinct().Count() != commands.Length)
            throw new ArgumentException("Invalid command batch");
        foreach (var c in commands)
        {
            if (c.Kind == "spawn" && c.Target == 0 && c.Value == 0 && gold[c.Player] >= rules.SpawnPrice)
            {
                gold[c.Player] -= rules.SpawnPrice;
                Spawn(c.Player);
            }
            else if (c.Kind == "boost" && c.Value is >= -100 and <= 100 &&
                entities.TryGetValue(c.Target, out var e) && world.Get<Vital>(e).Owner == c.Player)
            {
                ref var m = ref world.Get<Motion>(e);
                m.RateX = c.Value * Fix.Scale / 10;
            }
            else Rejected++;
        }

        int tps = rules.TicksPerSecond;
        // Independent mutations can use native ECS order, with no RNG or shared writes.
        world.Query(in motionQuery, (ref Motion m) =>
        {
            int rx = m.RemainderX, ry = m.RemainderY;
            m.X += Fix.PerTick(m.RateX, ref rx, tps);
            m.Y += Fix.PerTick(m.RateY, ref ry, tps);
            m.RemainderX = rx; m.RemainderY = ry;
        });
        // Side effects and combat RNG strictly stable by semantic ID.
        int tick = Tick;
        ready.Clear();
        world.Query(in combatQuery, (ref AgentId id, ref Vital v) =>
        {
            if ((id.Value + (ulong)tick) % 17 == 0) ready.Add(id.Value);
        });
        ready.Sort();
        foreach (ulong id in ready)
        {
            Entity e = entities[id];
            ref var v = ref world.Get<Vital>(e);
            v.Hp -= (int)combat.Bounded((uint)rules.DamageMax) + 1;
            if (v.Hp <= 0)
            {
                gold[v.Owner] += 3;
                world.Destroy(e);
                entities.Remove(id);
            }
        }
        Tick++;
    }

    public Snapshot Capture()
    {
        var rows = new Body[entities.Count];
        int i = 0;
        foreach (var (id, e) in entities)
        {
            var m = world.Get<Motion>(e);
            var v = world.Get<Vital>(e);
            rows[i++] = new(id, v.Owner, m.X, m.Y, m.RateX, m.RateY, m.RemainderX, m.RemainderY, v.Hp);
        }
        Array.Sort(rows, (a, b) => a.Id.CompareTo(b.Id));
        return new(Format, Engine, rules, [], seed, Tick, nextId,
            new(spawn.State, spawn.Increment), new(combat.State, combat.Increment),
            (long[])gold.Clone(), rows);
    }
    public void Dispose() => world.Dispose();
}

public static class StateCodec
{
    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static string Hash(Snapshot s)
    {
        using var buffer = new MemoryStream();
        using var w = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true);
        // Explicit typed encoding (BinaryWriter little endian); never hash object layout or JSON text.
        w.Write("SD2-T03-STATE-HASH-v1");
        w.Write(s.Format); w.Write(s.Engine);
        w.Write(s.Rules.TicksPerSecond); w.Write(s.Rules.DamageMax); w.Write(s.Rules.SpawnPrice);
        w.Write(s.Mods.Length); foreach (string mod in s.Mods) w.Write(mod);
        w.Write(s.Seed); w.Write(s.Tick); w.Write(s.NextId);
        w.Write(s.Spawn.State); w.Write(s.Spawn.Increment);
        w.Write(s.Combat.State); w.Write(s.Combat.Increment);
        w.Write(s.Gold.Length); foreach (long g in s.Gold) w.Write(g);
        w.Write(s.Agents.Length);
        foreach (var b in s.Agents.OrderBy(x => x.Id))
        {
            w.Write(b.Id); w.Write(b.Owner); w.Write(b.X); w.Write(b.Y); w.Write(b.RateX);
            w.Write(b.RateY); w.Write(b.RemainderX); w.Write(b.RemainderY); w.Write(b.Hp);
        }
        w.Flush();
        return Convert.ToHexString(SHA256.HashData(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length))));
    }

    public static string FirstDifference(Snapshot a, Snapshot b)
    {
        if (a.Format != b.Format || a.Engine != b.Engine) return "Format/Engine";
        if (a.Rules != b.Rules) return "Rules";
        if (!a.Mods.SequenceEqual(b.Mods)) return "Mods";
        if (a.Seed != b.Seed) return "Seed";
        if (a.Tick != b.Tick) return "Tick";
        if (a.NextId != b.NextId) return "Allocator.NextId";
        if (a.Spawn != b.Spawn) return "RNG.Spawn";
        if (a.Combat != b.Combat) return "RNG.Combat";
        if (!a.Gold.SequenceEqual(b.Gold)) return "Player.Gold";
        var aa = a.Agents.OrderBy(x => x.Id).ToArray();
        var bb = b.Agents.OrderBy(x => x.Id).ToArray();
        if (aa.Length != bb.Length) return "Agent count";
        for (int i = 0; i < aa.Length; i++)
        {
            var x = aa[i]; var y = bb[i];
            if (x != y)
            {
                if (x.Id != y.Id) return "Agent ID set";
                string field = x.Owner != y.Owner ? "Owner" : x.X != y.X ? "Motion.X" :
                    x.Y != y.Y ? "Motion.Y" : x.RateX != y.RateX ? "Motion.RateX" :
                    x.RateY != y.RateY ? "Motion.RateY" : x.RemainderX != y.RemainderX ? "Motion.RemainderX" :
                    x.RemainderY != y.RemainderY ? "Motion.RemainderY" : "Vital.Hp";
                return $"Entity[{x.Id}].{field}";
            }
        }
        return "equal";
    }
}
