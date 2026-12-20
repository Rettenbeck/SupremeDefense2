// SPDX-License-Identifier: Apache-2.0
using System.Buffers;
using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SD2.Core.Random;

namespace SD2.Simulation;

public readonly record struct StateField(string Path, string Value);
public readonly record struct StateDifference(string Path, string? Left, string? Right);

/// <summary>Reference hash and diagnostics share one explicitly versioned encoding
/// traversal. This is a state inspection contract, not a save-file format.</summary>
public static class CanonicalState
{
    public const uint SchemaVersion = 1;
    public const string SimulationCompatibilityId = "sd2.foundation.tick.v1";

    public static string Hash(SimulationFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var encoder = new Encoder(captureFields: false);
        Walk(frame, encoder);
        return Convert.ToHexString(SHA256.HashData(encoder.Bytes)).ToLowerInvariant();
    }

    public static IReadOnlyList<StateField> Dump(SimulationFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var encoder = new Encoder(captureFields: true);
        Walk(frame, encoder);
        return Array.AsReadOnly(encoder.Fields!.ToArray());
    }

    // Stable diagnostic order: canonical left traversal, then right-only keys.
    // None for a missing field is distinct from a string representation of zero.
    public static IReadOnlyList<StateDifference> Diff(SimulationFrame left, SimulationFrame right)
    {
        var a = Dump(left);
        var b = Dump(right);
        var aMap = a.ToDictionary(f => f.Path, f => f.Value, StringComparer.Ordinal);
        var bMap = b.ToDictionary(f => f.Path, f => f.Value, StringComparer.Ordinal);
        var result = new List<StateDifference>();
        foreach (var f in a)
        {
            if (!bMap.TryGetValue(f.Path, out var value) || f.Value != value)
                result.Add(new(f.Path, f.Value, value));
        }
        foreach (var f in b)
            if (!aMap.ContainsKey(f.Path)) result.Add(new(f.Path, null, f.Value));
        return Array.AsReadOnly(result.ToArray());
    }

    private static void Walk(SimulationFrame frame, Encoder e)
    {
        e.Text("domain", "SD2.STATE");
        e.U32("schema", SchemaVersion);
        e.Text("simulationCompatibilityId", SimulationCompatibilityId);
        e.Text("rngAlgorithm", Pcg32.AlgorithmId);
        e.U64("tick", frame.Tick.Value);
        e.I32("ticksPerSecond", frame.TicksPerSecond);
        e.U64("seed", frame.Seed);
        e.U64("nextEntityId", frame.NextEntityId);
        e.U32("rng.count", 1);
        e.Rng(frame.Random.StreamId);
        e.U64("streamId", frame.Random.StreamId);
        e.U64("state", frame.Random.State);
        e.U64("increment", frame.Random.Increment);
        e.Root();
        e.U32("pending.count", checked((uint)frame.Pending.Count));
        for (int i = 0; i < frame.Pending.Count; i++)
        {
            e.Pending(i);
            var intent = frame.Pending[i];
            e.Text("type", "sd2.echo");
            e.U32("version", 1);
            e.U64("dueTick", intent.DueTick.Value);
            e.U64("source", intent.Source.Value);
        }

        e.Root();
        e.U32("entities.count", checked((uint)frame.Entities.Count));
        foreach (var row in frame.Entities) // Frame is sorted by stable ID at capture.
        {
            e.Entity(row.Id.Value);
            e.U64("id", row.Id.Value);
            var s = row.Spec;
            // Each present component has a stable namespaced type ID, schema version,
            // and explicit field order; no padding, native handle or reflection order.
            uint components = 1; // identity kind
            if (s.Attribution is not null) components++;
            if (s.Motion is not null) components++;
            if (s.Ownership != Ownership.Neutral) components++;
            if (!s.Parent.IsNone) components++;
            if (s.Position is not null) components++;
            if (!s.Target.IsNone) components++;
            if (!s.Team.IsNone) components++;
            e.U32("components.count", components);
            // Ordinal type-ID ordering.
            if (s.Attribution is { } a)
            {
                e.Component("sd2.attribution");
                e.U64("source", a.Source.Value);
                e.U64("owner", a.Owner.Value);
                e.U64("team", a.Team.Value);
            }
            e.Component("sd2.kind");
            e.I32("value", (int)s.Kind);
            if (s.Motion is { } m)
            {
                e.Component("sd2.motion");
                e.I64("velocity.x.raw", m.VelocityPerSecond.X.Raw);
                e.I64("velocity.y.raw", m.VelocityPerSecond.Y.Raw);
                e.I32("remainderX", m.RemainderX);
                e.I32("remainderY", m.RemainderY);
                e.Bool("emitEcho", m.EmitEcho);
            }
            if (s.Ownership != Ownership.Neutral)
            {
                e.Component("sd2.ownership");
                e.U64("owner", s.Ownership.Owner.Value);
                e.Bool("inheritsParent", s.Ownership.InheritsParent);
            }
            if (!s.Parent.IsNone)
            {
                e.Component("sd2.parent");
                e.U64("parent", s.Parent.Value);
            }
            if (s.Position is { } p)
            {
                e.Component("sd2.position");
                e.I64("x.raw", p.X.Raw);
                e.I64("y.raw", p.Y.Raw);
            }
            if (!s.Target.IsNone)
            {
                e.Component("sd2.target");
                e.U64("target", s.Target.Value);
            }
            if (!s.Team.IsNone)
            {
                e.Component("sd2.team");
                e.U64("team", s.Team.Value);
            }
        }
    }

    private sealed class Encoder(bool captureFields)
    {
        private readonly ArrayBufferWriter<byte> bytes = new();
        private string prefix = "", entityPrefix = "";
        public List<StateField>? Fields { get; } = captureFields ? [] : null;
        public ReadOnlySpan<byte> Bytes => bytes.WrittenSpan;
        public void Root() { if (Fields is not null) prefix = ""; }
        public void Rng(ulong id) { if (Fields is not null) prefix = "rng[" + Format(id) + "]."; }
        public void Pending(int index) { if (Fields is not null) prefix = "pending[" + Format(index) + "]."; }
        public void Entity(ulong id)
        {
            if (Fields is not null) prefix = entityPrefix = "entities[" + Format(id) + "].";
        }
        public void Component(string type)
        {
            if (Fields is not null) prefix = entityPrefix + type + ".";
            Text("type", type);
            U32("version", 1);
        }
        private void Record(string key, string value) => Fields?.Add(new(prefix + key, value));
        private static string Format<T>(T value) where T : IFormattable =>
            value.ToString(null, CultureInfo.InvariantCulture);

        public void Text(string key, string value)
        {
            int length = Encoding.UTF8.GetByteCount(value);
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.GetSpan(4), checked((uint)length));
            bytes.Advance(4);
            Encoding.UTF8.GetBytes(value, bytes.GetSpan(length));
            bytes.Advance(length);
            if (Fields is not null) Record(key, value);
        }
        public void U32(string key, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.GetSpan(4), value); bytes.Advance(4);
            if (Fields is not null) Record(key, Format(value));
        }
        public void I32(string key, int value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes.GetSpan(4), value); bytes.Advance(4);
            if (Fields is not null) Record(key, Format(value));
        }
        public void U64(string key, ulong value)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(bytes.GetSpan(8), value); bytes.Advance(8);
            if (Fields is not null) Record(key, Format(value));
        }
        public void I64(string key, long value)
        {
            BinaryPrimitives.WriteInt64LittleEndian(bytes.GetSpan(8), value); bytes.Advance(8);
            if (Fields is not null) Record(key, Format(value));
        }
        public void Bool(string key, bool value)
        {
            bytes.GetSpan(1)[0] = value ? (byte)1 : (byte)0; bytes.Advance(1);
            if (Fields is not null) Record(key, value ? "true" : "false");
        }
    }
}
