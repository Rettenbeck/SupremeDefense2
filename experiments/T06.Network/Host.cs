using SD2.Experiments.Determinism;
using SD2.Experiments.ModApi;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace SD2.Experiments.Network;

public sealed record SessionReport(int Generation, string Scenario, int Participants, int StartTick, int EndTick,
    int Batches, int ForwardedRequests, int GameplayRejected, int DeniedPlayer, int DuplicateRequests, int ConflictingSequences,
    int SimulatedDrops, int PauseChecks, double MedianMs, double P95Ms, long TotalSent, long TotalReceived, long TickSent, long TickReceived,
    string FinalHash, string? FirstDifference);

internal sealed record Peer(int Slot,int Player,Channel Channel);
public static class Host
{
    private static string? AdmissionError(Hello hello, Compatibility expected, int generation, int slots, IEnumerable<int> occupied)
    {
        if (hello.Compatibility != expected) return "incompatible content/protocol";
        if (hello.Generation != generation || hello.Slot < 0 || hello.Slot >= slots || occupied.Contains(hello.Slot))
            return "unavailable slot/generation";
        return null;
    }
    public static async Task RejectHandshake(CancellationToken token)
    {
        var listener = new TcpListener(IPAddress.Loopback,0); listener.Start();
        try
        {
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using var connector = new TcpClient();
            await connector.ConnectAsync(IPAddress.Loopback,port,token);
            using var server = new Channel(await listener.AcceptTcpClientAsync(token));
            using var client = new Channel(connector);
            var expected = Compatibility.For(Simulation.Initial(42,0));
            foreach (var bad in new[]
                     {
                         expected with { RulesHash = "mismatch" },
                         expected with { ModsHash = "mismatch" },
                         expected with { Protocol = "other" },
                         expected with { Engine = "other" }
                     })
            {
                await client.Send("hello",new Hello(0,1,bad),token);
                var h = await server.Read<Hello>("hello",token);
                string? reason = AdmissionError(h,expected,1,1,[]);
                Check(reason != null,"mismatch identified");
                await server.Send("reject",new Error(reason!),token);
                _ = await client.Read<Error>("reject",token);
            }
            Console.WriteLine("HANDSHAKE_PASS rules/mods/protocol/engine mismatch rejected (no snapshot sent)");
        }
        finally { listener.Stop(); }
    }
    public static async Task FrameLimitTest(CancellationToken token)
    {
        var listener = new TcpListener(IPAddress.Loopback,0); listener.Start();
        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Loopback,((IPEndPoint)listener.LocalEndpoint).Port,token);
            using var server = new Channel(await listener.AcceptTcpClientAsync(token));
            byte[] header = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header,Channel.Limit + 1);
            await tcp.GetStream().WriteAsync(header,token);
            try { await server.Receive(token); }
            catch (InvalidDataException) { Console.WriteLine("FRAME_LIMIT_PASS oversized frame rejected before body allocation"); return; }
            throw new Exception("oversize accepted");
        }
        finally { listener.Stop(); }
    }
    public static async Task<(SessionReport Report, Snapshot Final, Command[] Commands)> Run(
        Snapshot initial, int[] mapping, int endTick, int generation, string scenario, CancellationToken token)
    {
        var listener = new TcpListener(IPAddress.Loopback,0); listener.Start();
        var peers = new List<Peer>();
        var processes = new List<Process>();
        var outputs = new List<Task<string>>();
        var errors = new List<Task<string>>();
        var all = new List<Command>();
        var durations = new List<double>();
        int denied = 0, duplicate = 0, conflicts = 0, retries = 0, pauseChecks = 0;
        long tickSent = 0, tickReceived = 0;
        string? diff = null;
        using var sim = Simulation.From(initial);
        try
        {
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            for (int slot = 0; slot < mapping.Length; slot++)
            {
                var psi = new ProcessStartInfo("dotnet") { UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true };
                foreach (string arg in new[] { typeof(Host).Assembly.Location, "--client", port.ToString(), slot.ToString(), generation.ToString(), scenario })
                    psi.ArgumentList.Add(arg);
                Process p = Process.Start(psi) ?? throw new Exception("could not start peer");
                processes.Add(p); outputs.Add(p.StandardOutput.ReadToEndAsync(token)); errors.Add(p.StandardError.ReadToEndAsync(token));
            }
            var expected = Compatibility.For(initial);
            for (int i = 0; i < mapping.Length; i++)
            {
                var connection = new Channel(await listener.AcceptTcpClientAsync(token));
                try
                {
                    Hello hello = await connection.Read<Hello>("hello",token);
                    string? reason = AdmissionError(hello,expected,generation,mapping.Length,peers.Select(p=>p.Slot));
                    if (reason != null)
                    {
                        await connection.Send("reject",new Error(reason),token);
                        throw new InvalidDataException("handshake refused");
                    }
                    int player = mapping[hello.Slot];
                    await connection.Send("welcome",new Welcome(hello.Slot,player,generation,initial,StateCodec.Hash(initial)),token);
                    peers.Add(new(hello.Slot,player,connection));
                }
                catch { connection.Dispose(); throw; }
            }
            peers.Sort((a,b) => a.Slot.CompareTo(b.Slot));
            while (sim.Tick < endTick)
            {
                int tick = sim.Tick;
                if (scenario != "desync" && tick == initial.Tick + 10)
                {
                    var before = new Control(tick,StateCodec.Hash(sim.Capture()));
                    foreach (string kind in new[] {"pause","ping","resume"})
                    {
                        await Task.WhenAll(peers.Select(p => p.Channel.Send(kind,before,token)));
                        var checks = await Task.WhenAll(peers.Select(p => p.Channel.Read<Status>("status",token)));
                        Check(checks.All(c => c.Tick == tick && c.Hash == before.Hash),"pause hash/tick");
                        pauseChecks += checks.Length;
                        await Task.Delay(10,token);
                    }
                    Check(sim.Tick == tick && StateCodec.Hash(sim.Capture()) == before.Hash,"host pause no tick");
                }
                long sentBefore = peers.Sum(p => p.Channel.Sent), receivedBefore = peers.Sum(p => p.Channel.Received);
                long start = Stopwatch.GetTimestamp();
                await Task.WhenAll(peers.Select(p => p.Channel.Send("collect",new TickRequest(tick),token)));
                var inputFrames = await Task.WhenAll(peers.Select(async p =>
                {
                    var frame = await p.Channel.Read<InputFrame>("input",token);
                    if (frame.Tick != tick || frame.Requests.Length > 8) throw new InvalidDataException("input bounds");
                    // Artificial application-message drop AFTER TCP delivery. Retry identical request.
                    if (scenario == "fault" && p.Slot == 3 && tick % 11 == 0)
                    {
                        await Task.Delay(12,token);
                        await p.Channel.Send("retry",new TickRequest(tick),token);
                        InputFrame again = await p.Channel.Read<InputFrame>("input",token);
                        if (DataJson.Hash(DataJson.Node(again)) != DataJson.Hash(DataJson.Node(frame)))
                            throw new InvalidDataException("retry changed input");
                        Interlocked.Increment(ref retries);
                        frame = again;
                    }
                    return frame;
                }));
                var commands = new List<Command>();
                for (int i = 0; i < peers.Count; i++)
                {
                    var p = peers[i];
                    foreach (var group in inputFrames[i].Requests.GroupBy(r => r.Sequence).OrderBy(g => g.Key))
                    {
                        if (group.Key is < 0 or > 31) throw new InvalidDataException("sequence range");
                        var first = group.First();
                        if (group.Any(r => r != first)) { conflicts++; continue; }
                        duplicate += group.Count() - 1;
                        if (first.Player != p.Player) { denied++; continue; }
                        if (first.Kind is not ("spawn" or "boost")) throw new InvalidDataException("request kind");
                        commands.Add(new(tick,commands.Count,p.Player,first.Kind,first.Target,first.Value));
                    }
                }
                var batch = new Batch(tick,commands.ToArray());
                all.AddRange(commands);
                await Task.WhenAll(peers.Select(p => p.Channel.Send("batch",batch,token)));
                sim.Step(batch.Commands);
                string hash = StateCodec.Hash(sim.Capture());
                var status = await Task.WhenAll(peers.Select(p => p.Channel.Read<Status>("status",token)));
                for (int i = 0; i < status.Length; i++)
                {
                    if (status[i].Tick != sim.Tick) throw new InvalidDataException("wrong status tick");
                    if (status[i].Hash == hash) continue;
                    await peers[i].Channel.Send("diagnostic",new Empty(),token);
                    var remote = await peers[i].Channel.Read<Snapshot>("diagnostic",token);
                    diff = StateCodec.FirstDifference(sim.Capture(),remote);
                    Console.WriteLine($"DESYNC_DETECTED tick={sim.Tick} slot={peers[i].Slot} difference={diff}");
                    break;
                }
                durations.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                tickSent += peers.Sum(p => p.Channel.Sent) - sentBefore;
                tickReceived += peers.Sum(p => p.Channel.Received) - receivedBefore;
                if (diff != null) break;
                // Assert shared-player contention in initial tick: player 0 can pay for only one spawn.
                if (tick == 0 && generation == 1)
                    Check(sim.Capture().Gold[0] == 0 && sim.Capture().Agents.Count(b => b.Id >= initial.NextId && b.Owner == 0) == 1,
                        "shared player atomic spending");
            }
            Snapshot final = sim.Capture();
            string finalHash = StateCodec.Hash(final);
            await Task.WhenAll(peers.Select(p=>p.Channel.Send("stop",new Control(sim.Tick,finalHash),token)));
            var stopped = await Task.WhenAll(peers.Select(p=>p.Channel.Read<Status>("stopped",token)));
            Check(stopped.All(s=>s.Tick==sim.Tick) && (diff != null || stopped.All(s=>s.Hash==finalHash)),"stop consensus");
            for (int i=0;i<processes.Count;i++)
            {
                await processes[i].WaitForExitAsync(token);
                string so=await outputs[i], se=await errors[i];
                if (processes[i].ExitCode != 0 || !so.Contains("CLIENT_PASS",StringComparison.Ordinal))
                    throw new Exception($"peer {i} failed: {so} {se}");
                Console.Write(so);
            }
            durations.Sort();
            var report = new SessionReport(generation,scenario,peers.Count,initial.Tick,sim.Tick,durations.Count,
                all.Count,sim.Rejected,denied,duplicate,conflicts,retries,pauseChecks,durations[durations.Count/2],
                durations[(int)Math.Ceiling(durations.Count*.95)-1],peers.Sum(p=>p.Channel.Sent),
                peers.Sum(p=>p.Channel.Received),tickSent,tickReceived,finalHash,diff);
            Console.WriteLine(DataJson.Pretty(DataJson.Node(report)).ReplaceLineEndings(" "));
            return (report,final,all.ToArray());
        }
        finally
        {
            listener.Stop();
            foreach (var p in peers) p.Channel.Dispose();
            foreach (var p in processes)
            {
                try { if (!p.HasExited) { p.Kill(entireProcessTree:true); await p.WaitForExitAsync(); } }
                finally { p.Dispose(); }
            }
        }
    }
    public static void Check(bool success,string what)
    { if (!success) throw new InvalidOperationException("FAIL " + what); }
}
