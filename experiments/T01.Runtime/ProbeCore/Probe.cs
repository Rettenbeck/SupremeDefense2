using Arch.Core;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;

namespace SD2.Experiments.Runtime;

// Not gameplay code. Verifies that both hosts use the same plain .NET assembly,
// embedded data and integer logic.
public static class Probe
{
    public static string Fingerprint()
    {
        using var stream = typeof(Probe).Assembly.GetManifestResourceStream("SD2.Probe.Rules.json")
                           ?? throw new InvalidOperationException("Embedded rules missing");
        using var document = JsonDocument.Parse(stream);
        var rules = document.RootElement;
        long value = rules.GetProperty("seed").GetInt64();
        int ticks = rules.GetProperty("ticks").GetInt32();
        int increment = rules.GetProperty("increment").GetInt32();
        for (int tick = 0; tick < ticks; tick++)
            value = checked(value + (long)tick * increment);
        return Hash(value);
    }

    private record struct Counter(long Value);
    private record struct Increment(int Value);

    // Independent check that the shortlisted ECS package is usable inside Godot's CLR as well.
    public static string ArchFingerprint()
    {
        using var stream = typeof(Probe).Assembly.GetManifestResourceStream("SD2.Probe.Rules.json")!;
        using var document = JsonDocument.Parse(stream);
        var rules = document.RootElement;
        using var world = World.Create();
        var e = world.Create(new Counter(rules.GetProperty("seed").GetInt64()),
                             new Increment(rules.GetProperty("increment").GetInt32()));
        var query = new QueryDescription().WithAll<Counter, Increment>();
        int ticks = rules.GetProperty("ticks").GetInt32();
        for (int tick = 0; tick < ticks; tick++)
        {
            int t = tick;
            world.Query(in query, (ref Counter c, ref Increment i) => c.Value = checked(c.Value + (long)t * i.Value));
        }
        return Hash(world.Get<Counter>(e).Value);
    }

    private static string Hash(long value)
    {
        Span<byte> data = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(data, value);
        return Convert.ToHexString(SHA256.HashData(data));
    }
}
