using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using SD2.Experiments.Navigation;

static void Check(bool result, string description)
{
    if (!result) throw new InvalidOperationException(description);
}
static double Timed(Action a)
{
    long start = Stopwatch.GetTimestamp(); a(); return Stopwatch.GetElapsedTime(start).TotalMilliseconds;
}
static void Print(object o) => Console.WriteLine(JsonSerializer.Serialize(o));

static int Oracle(Map m, Rect area, Cell from, Cell target)
{
    if ((m[from] & Terrain.Walk) == 0 || (m[target] & Terrain.Walk) == 0) return -1;
    var visited = new HashSet<Cell> { from };
    var q = new Queue<(Cell, int)>(); q.Enqueue((from, 0));
    while (q.TryDequeue(out var pair))
    {
        var (c, d) = pair;
        if (c == target) return d;
        Cell[] neighbors = [new(c.X - 1, c.Y), new(c.X, c.Y + 1), new(c.X + 1, c.Y), new(c.X, c.Y - 1)];
        foreach (var n in neighbors)
            if (area.Contains(n) && (m[n] & Terrain.Walk) != 0 && visited.Add(n)) q.Enqueue((n, d + 1));
    }
    return -1;
}
static string HashMap(Map map) => Convert.ToHexString(SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(map.Tiles.AsSpan())));

static void SmallChecks()
{
    var m = new Map(32, 24);
    m.Fill(new(12, 0, 1, 24), Terrain.Build);
    m[new(12, 4)] = Terrain.Walk | Terrain.Build;
    m[new(12, 19)] = Terrain.Walk | Terrain.Build;
    // Left pocket, active unit inside but no spawn.
    m.Fill(new(2, 8, 4, 1), Terrain.Build);
    m.Fill(new(2, 11, 4, 1), Terrain.Build);
    m.Fill(new(2, 9, 1, 2), Terrain.Build);
    m[new(5, 9)] = Terrain.Build;
    Cell start = new(0, 5), goal = new(26, 12), pocket = new(3, 10), otherGoal = new(24, 2);
    var v = new Validator(m, (m.Bounds, goal), (m.Bounds, otherGoal));
    Endpoint[] spawns = [new(0, start), new(1, start)];
    Endpoint[] active = [new(0, pocket), new(1, new(7, 18))];
    // Confirm local grid distances independently from a forward BFS with reverse tie order.
    int checkedCells = 0;
    for (int y = 0; y < m.Height; y++)
    for (int x = 0; x < m.Width; x++)
    {
        Cell c = new(x, y);
        Check(v.Fields[0].Distance(c) == Oracle(m, m.Bounds, c, goal), "oracle distance");
        checkedCells++;
    }
    int aStarCases = 0;
    for (int y = 0; y < m.Height; y += 3)
    for (int x = 0; x < m.Width; x += 3)
    {
        Cell c = new(x, y);
        var path = IndividualPath.Find(m, m.Bounds, c, goal);
        Check(path.Length - 1 == v.Fields[0].Distance(c), "A* shortest path");
        Check(path.SequenceEqual(IndividualPath.Find(m, m.Bounds, c, goal)), "A* stable path");
        for (int i = 1; i < path.Length; i++)
            Check(Math.Abs(path[i].X - path[i - 1].X) + Math.Abs(path[i].Y - path[i - 1].Y) == 1 &&
                (m[path[i]] & Terrain.Walk) != 0, "A* valid segment");
        aStarCases++;
    }
    string initial = HashMap(m);
    var pocketReject = v.TryWall(new(5, 10, 1, 1), spawns, active);
    Check(!pocketReject.Accepted && pocketReject.Reason == "active-cut" && HashMap(m) == initial, "active pocket rollback");
    Check(v.Fields[0].Distance(pocket) >= 0, "live field unaffected");
    var overlap = v.TryWall(new(3, 10, 1, 1), spawns, active);
    Check(!overlap.Accepted && overlap.Reason == "active-overlap", "active overlap");
    var first = v.TryWall(new(12, 4, 1, 1), spawns, active);
    Check(first.Accepted && first.FieldsRebuilt == 2, "valid closure with alternative");
    int d0 = v.Fields[0].Distance(start), d1 = v.Fields[1].Distance(start);
    string afterFirst = HashMap(m);
    var second = v.TryWall(new(12, 19, 1, 1), spawns, active);
    Check(!second.Accepted && second.Reason == "spawn-cut" && HashMap(m) == afterFirst &&
        v.Fields[0].Distance(start) == d0 && v.Fields[1].Distance(start) == d1, "reject closing last route");
    Check(v.Sell(first.Wall!) == 2 && HashMap(m) == initial, "sale restores terrain and fields");
    var route = new FixedRoute(m, new(20, 20), new(28, 20), new(28, 15));
    Check(route.Edges == 13 && route.Position(8 * Walker.Scale + Walker.Scale / 2) ==
        (28 * Walker.Scale + Walker.Scale / 2, 20 * Walker.Scale), "fixed route interpolation");
    Check(v.TryWall(new(22, 20, 2, 1), spawns, active).Reason == "not-buildable", "fixed route reserved");
    var walker = new Walker(start);
    int expected = v.Fields[0].Distance(start);
    int steps = 0;
    while (!walker.Arrived(v.Fields[0]))
    {
        walker.Advance(v.Fields[0], Walker.Scale / 4);
        Check(++steps <= expected * 4, "moving gradient");
        var p = walker.Position;
        Check((m[new((int)(p.X / Walker.Scale), (int)(p.Y / Walker.Scale))] & Terrain.Walk) != 0, "continuous movement avoids wall");
    }
    Check(steps == expected * 4, "exact movement length");
    // Reserve both endpoints of an unfinished segment to avoid blocking under a moving agent.
    var midway = new Walker(start);
    midway.Advance(v.Fields[0], Walker.Scale / 4);
    Endpoint[] inFlight = [new(0, midway.From), new(0, midway.To)];
    Check(v.TryWall(new(midway.To.X, midway.To.Y, 1, 1), spawns, inFlight).Reason == "active-overlap", "in-flight segment reservation");
    Print(new { test = "correctness", oracleCells = checkedCells, aStarCases, goals = 2, activeCut = true,
        lastRouteRejected = true, rollback = true, sale = true, fixedRoute = true, movementTicks = steps, midSegment = true });
}

static void Large(int n)
{
    var map = new Map(n, n);
    int wallX = n / 2;
    int gapY = n / 2;
    // Full-height barrier with one gap: closing last gap must reject.
    map.Fill(new(wallX, 0, 1, n), Terrain.Build | Terrain.ProjectileBlock);
    map[new(wallX, gapY)] = Terrain.Walk | Terrain.Build;
    Cell goal = new(n - 2, n - 2), start = new(1, 1);
    Validator? validator = null;
    double buildMs = Timed(() => validator = new Validator(map, (map.Bounds, goal)));
    var v = validator!;
    Check(v.Fields[0].Distance(start) == 2 * (n - 3), "large shortest distance");
    int reachable = v.Fields[0].Reachable;
    Endpoint[] spawns = [new(0, start)];
    // 10k live enemies, overlap allowed; all on left, deterministic cells.
    var walkers = new Walker[10_000];
    var endpoints = new Endpoint[walkers.Length];
    for (int i = 0; i < walkers.Length; i++)
    {
        Cell c = new(1 + i % (wallX - 2), 1 + (i * 17) % (n - 2));
        walkers[i] = new(c); endpoints[i] = new(0, c);
    }
    string hash = HashMap(map);
    double validMs = 0, rejectMs = 0, sellMs = 0;
    double[] val = new double[3], rej = new double[3], sale = new double[3];
    for (int i = 0; i < val.Length; i++)
    {
        Validator.Wall? wall = null;
        val[i] = Timed(() =>
        {
            var result = v.TryWall(new(wallX + 2, 1, 2, 2), spawns, endpoints);
            Check(result.Accepted && result.FieldsRebuilt == 1, "valid full map build"); wall = result.Wall;
        });
        rej[i] = Timed(() =>
        {
            var result = v.TryWall(new(wallX, gapY, 1, 1), spawns, endpoints);
            Check(!result.Accepted && result.Reason == "spawn-cut", "full map cut");
        });
        sale[i] = Timed(() => Check(v.Sell(wall!) == 1, "large sale"));
        Check(HashMap(map) == hash && v.Fields[0].Reachable == reachable, "large rollback/sale");
    }
    Array.Sort(val); Array.Sort(rej); Array.Sort(sale);
    validMs = val[1]; rejectMs = rej[1]; sellMs = sale[1];
    // Continuous along cardinal edges; no collision between units. Timed independently from rebuilding.
    var field = v.Fields[0];
    double[] ticks = new double[300];
    for (int t = -60; t < ticks.Length; t++)
    {
        var before = Stopwatch.GetTimestamp();
        for (int i = 0; i < walkers.Length; i++) walkers[i].Advance(field, 200_000);
        if (t >= 0) ticks[t] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
    }
    int arrived = walkers.Count(w => w.Arrived(field));
    Check(walkers.All(w => field.Distance(w.From) >= 0 && field.Distance(w.To) >= 0), "all segments reachable");
    Array.Sort(ticks);
    Print(new { test = "full-field", size = n, cells = n * n, reachable, arrayMiB = v.CoreArrayBytes / 1048576.0,
        initialBuildMs = buildMs, validBuildMs = validMs, rejectCutMs = rejectMs, sellMs, attemptsPerOperation = 3,
        walkers = walkers.Length, arrived, movementMedianMs = ticks[150], movementP95Ms = ticks[284] });
}

static void RegionBenchmark()
{
    const int n = 4096, local = 512;
    var m = new Map(n, n);
    Rect area = new(100, 100, local, local);
    Rect other = new(1000, 1000, local, local);
    // Physically isolate each arena by impassable borders outside region. Not a generic hierarchy!
    foreach (var r in new[] { area, other })
    {
        m.Fill(new(r.X - 1, r.Y - 1, r.Width + 2, 1), 0);
        m.Fill(new(r.X - 1, r.Y + r.Height, r.Width + 2, 1), 0);
        m.Fill(new(r.X - 1, r.Y, 1, r.Height), 0);
        m.Fill(new(r.X + r.Width, r.Y, 1, r.Height), 0);
    }
    // Same wall fixture inside local arena, one opening.
    int wall = area.X + local / 2, gap = area.Y + local / 2;
    m.Fill(new(wall, area.Y, 1, local), Terrain.Build | Terrain.ProjectileBlock);
    m[new(wall, gap)] = Terrain.Build | Terrain.Walk;
    var goal = new Cell(area.X + local - 2, area.Y + local - 2);
    var otherGoal = new Cell(other.X + local - 2, other.Y + local - 2);
    var v = new Validator(m, (area, goal), (other, otherGoal));
    var otherField = v.Fields[1];
    Endpoint[] spawns = [new(0, new(area.X + 1, area.Y + 1)), new(1, new(other.X + 1, other.Y + 1))];
    Endpoint[] endpoints = Enumerable.Range(0, 10000).Select(i => new Endpoint(i % 2, i % 2 == 0 ?
        new(area.X + 1 + i % 200, area.Y + 1 + i % 500) : new(other.X + 1 + i % 500, other.Y + 1 + i % 500))).ToArray();
    // Exact equality for all cells in isolated arena, when compared to the whole-map BFS.
    var global = new Flow(m.Bounds, goal);
    double fullMs = Timed(() => global.Rebuild(m, new int[n * n]));
    Check(global.Reachable == v.Fields[0].Reachable, "isolated global same reachable");
    for (int y = area.Y; y < area.Y + local; y++)
    for (int x = area.X; x < area.X + local; x++)
        Check(global.Distance(new(x, y)) == v.Fields[0].Distance(new(x, y)), "isolated regional equivalence");
    var trials = new double[9]; var reject = new double[9];
    for (int i = 0; i < trials.Length; i++)
    {
        Validator.Wall? placed = null;
        trials[i] = Timed(() =>
        {
            var result = v.TryWall(new(wall + 2, area.Y + 1, 2, 2), spawns, endpoints);
            Check(result.Accepted && result.FieldsRebuilt == 1, "regional valid"); placed = result.Wall;
        });
        reject[i] = Timed(() =>
        {
            var result = v.TryWall(new(wall, gap, 1, 1), spawns, endpoints);
            Check(!result.Accepted && result.Reason == "spawn-cut" && result.FieldsRebuilt == 1, "regional rejection");
        });
        Check(v.Sell(placed!) == 1 && ReferenceEquals(v.Fields[1], otherField), "unaffected goal stays live");
    }
    Array.Sort(trials); Array.Sort(reject);
    Print(new { test = "isolated-regions", mapSize = n, regionSize = local, goals = 2, activeEndpoints = endpoints.Length,
        regionArrayMiB = v.CoreArrayBytes / 1048576.0, comparisonGlobalBuildMs = fullMs,
        equivalenceCells = local * local, validMedianMs = trials[4], rejectMedianMs = reject[4], attempts = trials.Length });
}

static void SpatialBenchmark(bool clustered)
{
    const int n = 4096, count = 10_000, queries = 1_000;
    // Reproducible fixture generator, not gameplay RNG. Explicit LCG, no wall time.
    uint state = 1234567;
    uint Next() { state = unchecked(state * 1664525 + 1013904223); return state >> 8; }
    long Coordinate() => (clustered ? 1900 : 0) * Walker.Scale + (long)(Next() % (clustered ? 256u : 4096u)) * Walker.Scale + Next() % 1_000_000;
    var points = Enumerable.Range(1, count).Select(i => new Point(i, Coordinate(), Coordinate())).ToArray();
    // Boundary cases, radius=0 and across buckets.
    points[0] = new(1, 64 * Walker.Scale, 64 * Walker.Scale);
    points[1] = new(2, 0, 0);
    points[2] = new(3, points[0].X, points[0].Y); // exact distance tie at query 0
    var q = Enumerable.Range(0, queries).Select(i => (X: Coordinate(), Y: Coordinate(), R: 64 * Walker.Scale)).ToArray();
    q[0] = (points[0].X, points[0].Y, 0);
    q[1] = (0, 0, 64 * Walker.Scale);
    int[][] expected = new int[queries][];
    int[] nearest = new int[queries];
    var bruteFound = new List<int>(count);
    for (int i = 0; i < queries; i++)
    {
        var (x, y, r) = q[i];
        expected[i] = points.Where(p => SpatialGrid.InRange(p, x, y, r)).Select(p => p.Id).Order().ToArray();
        nearest[i] = points.Where(p => SpatialGrid.InRange(p, x, y, r)).OrderBy(p =>
        {
            Int128 dx = (Int128)p.X - x, dy = (Int128)p.Y - y;
            return dx * dx + dy * dy;
        }).ThenBy(p => p.Id).Select(p => p.Id).FirstOrDefault();
    }
    Check(nearest[0] == 1, "nearest tie");
    double[] bruteTrials = new double[5];
    for (int rep = 0; rep < bruteTrials.Length; rep++)
        bruteTrials[rep] = Timed(() =>
        {
            for (int i = 0; i < queries; i++)
            {
                var (x, y, r) = q[i]; bruteFound.Clear();
                foreach (var p in points) if (SpatialGrid.InRange(p, x, y, r)) bruteFound.Add(p.Id);
                bruteFound.Sort();
            }
        });
    Array.Sort(bruteTrials);
    double bruteMs = bruteTrials[2];
    foreach (int bucket in new[] { 16, 32, 64, 128 })
    {
        var index = new SpatialGrid(n, n, bucket, count);
        var found = new List<int>(count);
        index.Rebuild(points); // warm-up
        double buildMs = Timed(() => index.Rebuild(points));
        long candidates = 0, hits = 0;
        // Measure pure queries incl. stable sort (validation separately, not part of timing).
        var trial = new double[9]; var nearestTrial = new double[9];
        for (int rep = 0; rep < trial.Length; rep++)
        {
            candidates = 0; hits = 0;
            trial[rep] = Timed(() =>
            {
                for (int i = 0; i < queries; i++)
                { var (x, y, r) = q[i]; candidates += index.Query(x, y, r, found); hits += found.Count; }
            });
            nearestTrial[rep] = Timed(() =>
            {
                int checksum = 0;
                for (int i = 0; i < queries; i++)
                { var (x, y, r) = q[i]; checksum ^= index.Nearest(x, y, r); }
                GC.KeepAlive(checksum);
            });
        }
        for (int i = 0; i < queries; i++)
        {
            var (x, y, r) = q[i]; index.Query(x, y, r, found);
            Check(found.SequenceEqual(expected[i]), "spatial brute-force oracle");
            Check(index.Nearest(x, y, r) == nearest[i], "nearest oracle");
        }
        var reverse = points.Reverse().ToArray();
        index.Rebuild(reverse);
        for (int i = 0; i < queries; i++)
        {
            var (x, y, r) = q[i]; index.Query(x, y, r, found);
            Check(found.SequenceEqual(expected[i]), "spatial stable order");
            Check(index.Nearest(x, y, r) == nearest[i], "nearest stable tie");
        }
        Array.Sort(trial); Array.Sort(nearestTrial);
        Print(new { test = "spatial", clustered, count, queries, bucket, buildMs, queryMedianMs = trial[4], nearestMedianMs = nearestTrial[4], bruteMs,
            queryCandidates = candidates, hits, indexBytes = index.IndexBytes, oracle = true, reverse = true });
    }
}
SmallChecks();
Large(512);
Large(1024);
Large(4096);
RegionBenchmark();
SpatialBenchmark(false);
SpatialBenchmark(true);
Console.WriteLine("NAVIGATION_PASS");
