namespace SD2.Experiments.Navigation;

[Flags]
public enum Terrain : byte { Walk = 1, Build = 2, ProjectileBlock = 4, ReservedRoute = 8, Occupied = 16 }
public readonly record struct Cell(int X, int Y);
public readonly record struct Rect(int X, int Y, int Width, int Height)
{
    public bool Contains(Cell c) => c.X >= X && c.Y >= Y && c.X - X < Width && c.Y - Y < Height;
    public bool Overlaps(Rect r) => X < r.X + r.Width && r.X < X + Width && Y < r.Y + r.Height && r.Y < Y + Height;
}
public sealed class Map
{
    internal readonly Terrain[] Tiles;
    public int Width { get; }
    public int Height { get; }
    public Rect Bounds => new(0, 0, Width, Height);
    public Map(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException();
        Width = width; Height = height;
        Tiles = new Terrain[checked(width * height)];
        Array.Fill(Tiles, Terrain.Walk | Terrain.Build);
    }
    public Terrain this[Cell c]
    {
        get { if (!Bounds.Contains(c)) throw new ArgumentOutOfRangeException(nameof(c)); return Tiles[c.Y * Width + c.X]; }
        set { if (!Bounds.Contains(c)) throw new ArgumentOutOfRangeException(nameof(c)); Tiles[c.Y * Width + c.X] = value; }
    }
    public bool Valid(Rect r) => r.Width > 0 && r.Height > 0 && r.X >= 0 && r.Y >= 0 &&
        (long)r.X + r.Width <= Width && (long)r.Y + r.Height <= Height;
    public void Fill(Rect r, Terrain flags)
    {
        if (!Valid(r)) throw new ArgumentOutOfRangeException(nameof(r));
        for (int y = r.Y; y < r.Y + r.Height; y++)
            Array.Fill(Tiles, flags, y * Width + r.X, r.Width);
    }
}

// One uniform-cost reverse BFS per goal and explicitly bounded movement region.
// Distances encode the field; downhill neighbor chosen with stable N,E,S,W ties.
public sealed class Flow
{
    public Rect Region { get; }
    public Cell Goal { get; }
    private readonly int[] distances;
    public int Reachable { get; private set; }
    public long ArrayBytes => (long)distances.Length * sizeof(int);
    public Flow(Rect region, Cell goal)
    {
        if (region.Width <= 0 || region.Height <= 0 || !region.Contains(goal)) throw new ArgumentException("region/goal");
        Region = region; Goal = goal;
        distances = new int[checked(region.Width * region.Height)];
        Array.Fill(distances, -1);
    }
    public void Rebuild(Map map, int[] queue)
    {
        if (!map.Valid(Region) || queue.Length < distances.Length) throw new ArgumentException("region/queue");
        Array.Fill(distances, -1);
        Reachable = 0;
        if ((map[Goal] & Terrain.Walk) == 0) return;
        int w = Region.Width, h = Region.Height, mapWidth = map.Width;
        int origin = Region.Y * mapWidth + Region.X;
        int start = (Goal.Y - Region.Y) * w + Goal.X - Region.X;
        distances[start] = 0; queue[0] = start;
        int head = 0, tail = 1;
        while (head < tail)
        {
            int i = queue[head++];
            int x = i % w, y = i / w;
            int global = origin + y * mapWidth + x;
            int nextDistance = distances[i] + 1;
            // Each vertex enqueued once: fixed scratch capacity = number of region cells.
            if (y > 0 && distances[i - w] < 0 && (map.Tiles[global - mapWidth] & Terrain.Walk) != 0)
            { distances[i - w] = nextDistance; queue[tail++] = i - w; }
            if (x + 1 < w && distances[i + 1] < 0 && (map.Tiles[global + 1] & Terrain.Walk) != 0)
            { distances[i + 1] = nextDistance; queue[tail++] = i + 1; }
            if (y + 1 < h && distances[i + w] < 0 && (map.Tiles[global + mapWidth] & Terrain.Walk) != 0)
            { distances[i + w] = nextDistance; queue[tail++] = i + w; }
            if (x > 0 && distances[i - 1] < 0 && (map.Tiles[global - 1] & Terrain.Walk) != 0)
            { distances[i - 1] = nextDistance; queue[tail++] = i - 1; }
        }
        Reachable = tail;
    }
    public int Distance(Cell c) => Region.Contains(c) ? distances[(c.Y - Region.Y) * Region.Width + c.X - Region.X] : -1;
    public Cell Next(Cell c)
    {
        int d = Distance(c);
        if (d <= 0) return c;
        Cell n = new(c.X, c.Y - 1);
        if (Distance(n) == d - 1) return n;
        n = new(c.X + 1, c.Y);
        if (Distance(n) == d - 1) return n;
        n = new(c.X, c.Y + 1);
        if (Distance(n) == d - 1) return n;
        n = new(c.X - 1, c.Y);
        if (Distance(n) == d - 1) return n;
        throw new InvalidOperationException("Broken distance gradient");
    }
}
public readonly record struct Endpoint(int GoalIndex, Cell Cell);

public sealed class Validator
{
    private readonly Map map;
    private readonly int[] queue;
    private Flow[] live;
    private Flow[] scratch;
    public Flow[] Fields => live; // internal probe view, not a production API
    public long CoreArrayBytes => map.Tiles.LongLength + (long)queue.Length * sizeof(int) +
        live.Sum(x => x.ArrayBytes) + scratch.Sum(x => x.ArrayBytes);
    public Validator(Map map, params (Rect Region, Cell Goal)[] goals)
    {
        if (goals.Length == 0 || goals.Any(x => !map.Valid(x.Region))) throw new ArgumentException("goals");
        this.map = map;
        live = goals.Select(x => new Flow(x.Region, x.Goal)).ToArray();
        scratch = goals.Select(x => new Flow(x.Region, x.Goal)).ToArray();
        queue = new int[goals.Max(x => checked(x.Region.Width * x.Region.Height))];
        foreach (var f in live) f.Rebuild(map, queue);
    }
    private static bool ValidEndpoints(Flow[] fields, IReadOnlyList<Endpoint> endpoints, out string reason)
    {
        foreach (var e in endpoints)
        {
            if ((uint)e.GoalIndex >= fields.Length || fields[e.GoalIndex].Distance(e.Cell) < 0)
            { reason = "unreachable-endpoint"; return false; }
        }
        reason = "ok"; return true;
    }

    // Synchronous transaction at tick boundary. Failed candidate never becomes live.
    // Only affected goal regions rebuild, and unchanged fields are reused.
    public (bool Accepted, string Reason, int FieldsRebuilt, Wall? Wall) TryWall(Rect r,
        IReadOnlyList<Endpoint> spawns, IReadOnlyList<Endpoint> activeEndpoints)
    {
        if (!map.Valid(r)) return (false, "outside", 0, null);
        var original = new Terrain[checked(r.Width * r.Height)];
        int i = 0;
        for (int y = r.Y; y < r.Y + r.Height; y++)
        for (int x = r.X; x < r.X + r.Width; x++)
        {
            Terrain t = map[new(x, y)];
            if ((t & Terrain.Build) == 0 || (t & (Terrain.Occupied | Terrain.ReservedRoute)) != 0)
                return (false, "not-buildable", 0, null);
            original[i++] = t;
        }
        foreach (var e in activeEndpoints)
            if (r.Contains(e.Cell)) return (false, "active-overlap", 0, null);
        int rebuilt = 0;
        var proposed = (Flow[])live.Clone();
        bool committed = false;
        try
        {
            i = 0;
            for (int y = r.Y; y < r.Y + r.Height; y++)
            for (int x = r.X; x < r.X + r.Width; x++)
                map[new(x, y)] = (original[i++] & ~Terrain.Walk) | Terrain.Occupied | Terrain.ProjectileBlock;

            for (int j = 0; j < live.Length; j++)
            {
                if (!live[j].Region.Overlaps(r)) continue;
                scratch[j].Rebuild(map, queue);
                proposed[j] = scratch[j]; rebuilt++;
            }
            if (proposed.Any(f => f.Distance(f.Goal) != 0)) return (false, "blocked-goal", rebuilt, null);
            if (!ValidEndpoints(proposed, spawns, out _)) return (false, "spawn-cut", rebuilt, null);
            if (!ValidEndpoints(proposed, activeEndpoints, out _)) return (false, "active-cut", rebuilt, null);

            // Commit field references atomically in this single-threaded experiment.
            for (int j = 0; j < live.Length; j++)
                if (!ReferenceEquals(live[j], proposed[j])) (live[j], scratch[j]) = (scratch[j], live[j]);
            committed = true;
            return (true, "ok", rebuilt, new Wall(r, original, this));
        }
        finally { if (!committed) Restore(r, original); }
    }
    private void Restore(Rect r, Terrain[] original)
    {
        int i = 0;
        for (int y = r.Y; y < r.Y + r.Height; y++)
        for (int x = r.X; x < r.X + r.Width; x++)
            map[new(x, y)] = original[i++];
    }
    public sealed class Wall(Rect rect, Terrain[] original, Validator owner)
    {
        internal Rect Rect { get; } = rect;
        internal Terrain[] Original { get; } = original;
        internal Validator Owner { get; } = owner;
        internal bool Sold { get; set; }
    }
    public int Sell(Wall wall)
    {
        if (wall.Sold || !ReferenceEquals(wall.Owner, this)) throw new ArgumentException("invalid wall");
        // Valid for this probe's non-overlapping static terrain/footprints, one movement profile.
        Restore(wall.Rect, wall.Original);
        int rebuilt = 0;
        for (int j = 0; j < live.Length; j++)
        {
            if (!live[j].Region.Overlaps(wall.Rect)) continue;
            scratch[j].Rebuild(map, queue);
            (live[j], scratch[j]) = (scratch[j], live[j]); rebuilt++;
        }
        wall.Sold = true;
        return rebuilt;
    }
}

// Reserving route cells conservatively, axis-aligned segments in this probe only.
public sealed class FixedRoute
{
    private readonly Cell[] points;
    public FixedRoute(Map map, params Cell[] waypoints)
    {
        if (waypoints.Length < 2 || waypoints.Any(c => !map.Bounds.Contains(c))) throw new ArgumentException("waypoints");
        var cells = new List<Cell> { waypoints[0] };
        for (int i = 1; i < waypoints.Length; i++)
        {
            Cell c = waypoints[i - 1], target = waypoints[i];
            if (c.X != target.X && c.Y != target.Y || c == target) throw new ArgumentException("axis-aligned nonzero segments only");
            while (c != target)
            {
                c = new(c.X + Math.Sign(target.X - c.X), c.Y + Math.Sign(target.Y - c.Y));
                cells.Add(c);
            }
        }
        points = cells.ToArray();
        foreach (Cell c in points) map[c] |= Terrain.ReservedRoute;
    }
    public int Edges => points.Length - 1;
    public (long X, long Y) Position(long progress)
    {
        long p = Math.Clamp(progress, 0, Edges * Walker.Scale);
        int i = (int)(p / Walker.Scale);
        Cell from = points[i];
        Cell to = points[Math.Min(i + 1, points.Length - 1)];
        return Walker.Interpolate(from, to, p % Walker.Scale);
    }
}

public struct Walker(Cell cell)
{
    public const long Scale = 1_000_000;
    public Cell From = cell;
    public Cell To = cell;
    public long Progress;
    public readonly bool Arrived(Flow f) => From == f.Goal && From == To;
    public readonly (long X, long Y) Position => Interpolate(From, To, Progress);
    public static (long X, long Y) Interpolate(Cell a, Cell b, long p) =>
        (a.X * Scale + Scale / 2 + (b.X - a.X) * p, a.Y * Scale + Scale / 2 + (b.Y - a.Y) * p);
    public void Advance(Flow field, long budget)
    {
        if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
        while (budget > 0)
        {
            if (From == To)
            {
                To = field.Next(From);
                if (To == From) return;
                Progress = 0;
            }
            long step = Math.Min(budget, Scale - Progress);
            Progress += step; budget -= step;
            if (Progress == Scale) { From = To; Progress = 0; }
        }
    }
}
