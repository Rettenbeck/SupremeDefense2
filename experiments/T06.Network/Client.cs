using SD2.Experiments.Determinism;
using SD2.Experiments.ModApi;
using System.Net;
using System.Net.Sockets;

namespace SD2.Experiments.Network;

public static class PeerClient
{
    public static async Task Run(int port, int slot, int generation, string scenario, CancellationToken token)
    {
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(IPAddress.Loopback,port,token);
        using var channel = new Channel(tcp);
        var expected = Compatibility.For(Simulation.Initial(42,0));
        await channel.Send("hello",new Hello(slot,generation,expected),token);
        var welcome = await channel.Read<Welcome>("welcome",token);
        if (welcome.Slot != slot || welcome.Generation != generation ||
            Compatibility.For(welcome.Snapshot) != expected || StateCodec.Hash(welcome.Snapshot) != welcome.Hash)
            throw new InvalidDataException("initial snapshot mismatch");
        Simulation sim = Simulation.From(welcome.Snapshot with { Agents = welcome.Snapshot.Agents.Reverse().ToArray() });
        bool paused = false, retried = false, corrupt = false;
        InputFrame? pending = null;
        int retries = 0, batches = 0;
        try
        {
            while (true)
            {
                Packet packet = await channel.Receive(token);
                switch (packet.Kind)
                {
                    case "collect":
                    {
                        var need = DataJson.Read<TickRequest>(packet.Body);
                        if (paused || need.Tick != sim.Tick || pending != null) throw new InvalidDataException("collect phase");
                        pending = MakeInput(sim.Tick,slot,welcome.Player,generation);
                        retried = false;
                        await Delay(scenario,slot,token);
                        await channel.Send("input",pending,token);
                        break;
                    }
                    case "retry":
                    {
                        var need = DataJson.Read<TickRequest>(packet.Body);
                        if (pending == null || need.Tick != pending.Tick || retried) throw new InvalidDataException("unexpected retry");
                        retried = true; retries++;
                        await Delay(scenario,slot,token);
                        await channel.Send("input",pending,token); break;
                    }
                    case "batch":
                    {
                        var b = DataJson.Read<Batch>(packet.Body);
                        if (paused || pending == null || b.Tick != sim.Tick || b.Tick != pending.Tick)
                            throw new InvalidDataException("batch gap/order");
                        sim.Step(b.Commands.Reverse()); pending = null; batches++;
                        // Controlled desync experiment: genuinely mutate local state before hashing.
                        if (scenario == "desync" && slot == 1 && sim.Tick == 6 && !corrupt)
                        {
                            Snapshot s = sim.Capture();
                            s.Agents[0] = s.Agents[0] with { Hp = s.Agents[0].Hp + 1 };
                            var altered = Simulation.From(s); sim.Dispose(); sim = altered; corrupt = true;
                        }
                        await Delay(scenario,slot,token);
                        await channel.Send("status",new Status(sim.Tick,StateCodec.Hash(sim.Capture())),token); break;
                    }
                    case "pause":
                    case "ping":
                    case "resume":
                    {
                        var c = DataJson.Read<Control>(packet.Body);
                        if (pending != null || c.Tick != sim.Tick || StateCodec.Hash(sim.Capture()) != c.Hash ||
                            (packet.Kind == "pause" ? paused : !paused)) throw new InvalidDataException("pause control");
                        if (packet.Kind == "pause") paused = true;
                        if (packet.Kind == "resume") paused = false;
                        await channel.Send("status",new Status(sim.Tick,StateCodec.Hash(sim.Capture())),token); break;
                    }
                    case "diagnostic":
                        await channel.Send("diagnostic",sim.Capture(),token); break;
                    case "stop":
                    {
                        var stop = DataJson.Read<Control>(packet.Body);
                        if (stop.Tick != sim.Tick || pending != null) throw new InvalidDataException("stop phase");
                        string hash = StateCodec.Hash(sim.Capture());
                        if (!corrupt && stop.Hash != hash) throw new InvalidDataException("stop hash mismatch");
                        await channel.Send("stopped",new Status(sim.Tick,hash),token);
                        Console.WriteLine($"CLIENT_PASS pid={Environment.ProcessId} generation={generation} slot={slot} player={welcome.Player} ticks={batches} retries={retries} corrupt={corrupt} hash={hash}");
                        return;
                    }
                    default: throw new InvalidDataException("unexpected packet " + packet.Kind);
                }
            }
        }
        finally { sim.Dispose(); }
    }
    private static Task Delay(string scenario,int slot,CancellationToken token) =>
        slot == 7 && scenario == "fault" ? Task.Delay(8,token) :
        slot == 7 && scenario == "wan" ? Task.Delay(50,token) : Task.CompletedTask;
    private static InputFrame MakeInput(int tick,int slot,int player,int generation)
    {
        var requests = new List<Request>();
        if (tick % 5 == 0) requests.Add(new(0,player,"spawn",0,0));
        if (tick % 7 == 0) requests.Add(new(1,player,"boost",(ulong)player + 1,(tick + slot) % 17 - 8));
        if (tick == 0 && generation == 1)
        {
            if (slot == 0) requests.Add(new(4,7,"spawn",0,0)); // forged player
            if (slot == 1) requests.Add(requests[0]); // duplicate same local sequence
            if (slot == 2)
            { requests.Add(new(5,player,"spawn",0,0)); requests.Add(new(5,player,"boost",1,99)); } // conflicting duplicate
        }
        return new(tick,requests.ToArray());
    }
}
