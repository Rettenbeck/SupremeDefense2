using SD2.Experiments.Determinism;
using SD2.Experiments.ModApi;
using SD2.Experiments.Network;
using System.Text.Json;

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(120));
var token = timeout.Token;
if (args is ["--client",var port,var slot,var generation,var scenario])
{
    await PeerClient.Run(int.Parse(port),int.Parse(slot),int.Parse(generation),scenario,token);
    return;
}
if (args is ["--verify-replay",var file])
{
    var recorded = DataJson.Read<NetworkReplay>(File.ReadAllBytes(file));
    Host.Check(recorded.Format=="sd2-t06-replay-1" && recorded.EndTick>=recorded.Initial.Tick &&
        recorded.Hashes.Length==recorded.EndTick-recorded.Initial.Tick+1 &&
        recorded.Commands.All(c=>c.Tick>=recorded.Initial.Tick && c.Tick<recorded.EndTick),"replay format/timeline");
    using var check = Simulation.From(recorded.Initial);
    var byTick=recorded.Commands.ToLookup(c=>c.Tick);
    Host.Check(StateCodec.Hash(check.Capture())==recorded.Hashes[0],"initial replay hash");
    while (check.Tick<recorded.EndTick)
    {
        check.Step(byTick[check.Tick].Reverse());
        Host.Check(StateCodec.Hash(check.Capture())==recorded.Hashes[check.Tick-recorded.Initial.Tick],"replay tick hash");
    }
    Console.WriteLine($"NETWORK_REPLAY_PASS ticks={check.Tick-recorded.Initial.Tick} hash={StateCodec.Hash(check.Capture())}");
    return;
}
if (args.Length != 1) throw new ArgumentException("Use <output-directory>");
string output = args[0]; Directory.CreateDirectory(output);
void Write<T>(string name,T value) => File.WriteAllText(Path.Combine(output,name),DataJson.Pretty(DataJson.Node(value)));
await Host.RejectHandshake(token);
await Host.FrameLimitTest(token);

var initial = Simulation.Initial(20261219,128);
initial.Gold[0] = 8; // two equally authorized people compete over same balance at tick 0.
var first = await Host.Run(initial,[0,0,1,1,2,2,3,3],60,1,"baseline",token);
Host.Check(first.Report.DeniedPlayer == 1 && first.Report.DuplicateRequests == 1 &&
    first.Report.ConflictingSequences == 1 && first.Report.PauseChecks == 24 &&
    first.Report.FirstDifference == null,"baseline negative cases");
// Exact same initial state and inputs under artificial delay/drop. Same authoritative timeline.
var matchedFault = await Host.Run(initial,[0,0,1,1,2,2,3,3],60,1,"fault",token);
Host.Check(matchedFault.Report.SimulatedDrops==6 && matchedFault.Report.FirstDifference==null &&
    matchedFault.Report.FinalHash==first.Report.FinalHash && matchedFault.Commands.SequenceEqual(first.Commands),
    "real TCP delay/drop must not change accepted timeline");
Console.WriteLine($"MATCHED_FAULT_PASS sameCommands={first.Commands.Length} sameHash={first.Report.FinalHash}");
var highLatency = await Host.Run(initial,[0,0,1,1,2,2,3,3],12,1,"wan",token);
using (var prefix = Simulation.From(initial))
{
    var expected = first.Commands.ToLookup(c=>c.Tick);
    while(prefix.Tick<12) prefix.Step(expected[prefix.Tick]);
    Host.Check(highLatency.Commands.SequenceEqual(first.Commands.Where(c=>c.Tick<12)) &&
        StateCodec.Hash(prefix.Capture())==highLatency.Report.FinalHash,"high latency same prefix");
}
Console.WriteLine("HIGH_LATENCY_PASS same 12-tick prefix under two 50ms application delays per tick");
Write("network-snapshot.json",first.Final);
var restored = DataJson.Read<Snapshot>(File.ReadAllBytes(Path.Combine(output,"network-snapshot.json")));
Host.Check(StateCodec.Hash(restored)==first.Report.FinalHash,"network checkpoint load");
// New listener, all new child processes, new slot-player assignment, same Ingame-Player entities.
var second = await Host.Run(restored,[3,1,0,0,2,3,6,6],120,2,"fault",token);
Host.Check(second.Report.SimulatedDrops > 0 && second.Report.PauseChecks == 24 &&
    second.Report.FirstDifference == null,"fault session");
Command[] authoritative = first.Commands.Concat(second.Commands).ToArray();
var lookup = authoritative.ToLookup(x=>x.Tick);
using var uninterrupted = Simulation.From(initial);
var hashes = new List<string>{StateCodec.Hash(initial)};
while (uninterrupted.Tick < 120)
{
    uninterrupted.Step(lookup[uninterrupted.Tick]);
    hashes.Add(StateCodec.Hash(uninterrupted.Capture()));
    if (uninterrupted.Tick==60) Host.Check(hashes[^1]==first.Report.FinalHash,"network replay checkpoint");
}
Host.Check(hashes[^1]==second.Report.FinalHash,"network replay final");
Write("network-replay.json",new NetworkReplay("sd2-t06-replay-1",initial,authoritative,120,hashes.ToArray()));
Console.WriteLine($"RESUME_REPLAY_PASS participants=8 ticks=120 commands={authoritative.Length} hash={hashes[^1]}");

// Independent virtual transport fault model: deterministic losses, out-of-order arrival,
// duplicates; the receiver applies only contiguous authoritative batches. Not TCP packet loss.
using (var receiver = Simulation.From(initial))
{
    var arrivals = new List<(int At,int Tick)>();
    int lost=0, duplicates=0, buffered=0;
    for (int t=0;t<120;t++)
    {
        if (t%7==0) { lost++; arrivals.Add((t+9,t)); } // lost first send; retransmission later
        else arrivals.Add((t+(t*11)%6,t));
        if (t%5==0) arrivals.Add((t+12,t)); // later duplicate
    }
    var pending = new SortedSet<int>();
    foreach (var (_,t) in arrivals.OrderBy(a=>a.At).ThenByDescending(a=>a.Tick))
    {
        if (t<receiver.Tick || !pending.Add(t)) { duplicates++; continue; }
        if (t>receiver.Tick) buffered++;
        while (pending.Remove(receiver.Tick))
        {
            int before=receiver.Tick;
            receiver.Step(lookup[before]);
            Host.Check(StateCodec.Hash(receiver.Capture())==hashes[receiver.Tick],"virtual transport hash");
        }
    }
    Host.Check(receiver.Tick==120 && pending.Count==0 && lost>0 && duplicates>0 && buffered>0,"virtual loss/reorder drain");
    Console.WriteLine($"VIRTUAL_LOSS_PASS lostFirstSends={lost} duplicateDeliveries={duplicates} bufferedOutOfOrder={buffered} ticks=120 hash={StateCodec.Hash(receiver.Capture())}");
}

var desync = await Host.Run(initial,[0,0],12,3,"desync",token);
Host.Check(desync.Report.EndTick==6 && desync.Report.FirstDifference?.EndsWith(".Vital.Hp",StringComparison.Ordinal)==true,"desync intentionally caught");
Write("network-results.json",new[]{first.Report,matchedFault.Report,highLatency.Report,second.Report,desync.Report});
Console.WriteLine("T06_PASS");
