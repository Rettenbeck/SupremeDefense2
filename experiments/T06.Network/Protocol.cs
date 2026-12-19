using SD2.Experiments.Determinism;
using SD2.Experiments.ModApi;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SD2.Experiments.Network;

public sealed record Compatibility(string Protocol, string Engine, string RulesHash, string ModsHash)
{
    public static Compatibility For(Snapshot s) =>
        new("sd2-t06-wire-1",s.Engine,DataJson.Hash(DataJson.Node(s.Rules)),DataJson.Hash(DataJson.Node(s.Mods)));
}
public sealed record Hello(int Slot, int Generation, Compatibility Compatibility);
public sealed record Welcome(int Slot, int Player, int Generation, Snapshot Snapshot, string Hash);
public sealed record Request(int Sequence, int Player, string Kind, ulong Target, int Value);
public sealed record InputFrame(int Tick, Request[] Requests);
public sealed record Batch(int Tick, Command[] Commands);
public sealed record Control(int Tick, string Hash);
public sealed record Status(int Tick, string Hash);
public sealed record TickRequest(int Tick);
public sealed record Error(string Reason);
public sealed record Empty();
public sealed record NetworkReplay(string Format, Snapshot Initial, Command[] Commands, int EndTick, string[] Hashes);
public sealed record Packet(string Kind, JsonNode Body);

// Reliable TCP: length-prefixed bounded messages, one reader/writer per connection.
// Bind loopback only; not a public-facing server or encrypted/authenticated protocol.
public sealed class Channel : IDisposable
{
    private readonly TcpClient client;
    private readonly NetworkStream stream;
    public const int Limit = 2 * 1024 * 1024;
    public long Sent { get; private set; }
    public long Received { get; private set; }
    public Channel(TcpClient client)
    {
        this.client = client; client.NoDelay = true; stream = client.GetStream();
    }
    public async Task Send<T>(string kind, T payload, CancellationToken token)
    {
        byte[] body = DataJson.Canonical(DataJson.Node(new Packet(kind, DataJson.Node(payload))));
        if (body.Length <= 0 || body.Length > Limit) throw new InvalidDataException("outgoing message length");
        byte[] frame = new byte[4 + body.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame.AsSpan(0,4),body.Length);
        body.CopyTo(frame,4);
        await stream.WriteAsync(frame,token); Sent += frame.Length;
    }
    public async Task<Packet> Receive(CancellationToken token)
    {
        byte[] prefix = new byte[4];
        await stream.ReadExactlyAsync(prefix,token);
        int size = BinaryPrimitives.ReadInt32BigEndian(prefix);
        if (size <= 0 || size > Limit) throw new InvalidDataException("incoming message length");
        byte[] body = new byte[size];
        await stream.ReadExactlyAsync(body,token); Received += size + 4;
        return DataJson.Read<Packet>(body);
    }
    public async Task<T> Read<T>(string expected, CancellationToken token)
    {
        Packet p = await Receive(token);
        if (p.Kind != expected) throw new InvalidDataException($"expected {expected}, received {p.Kind}");
        return DataJson.Read<T>(p.Body);
    }
    public void Dispose() => client.Dispose();
}
