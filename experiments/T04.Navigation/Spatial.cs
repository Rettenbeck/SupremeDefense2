namespace SD2.Experiments.Navigation;

public readonly record struct Point(int Id, long X, long Y);
public sealed class SpatialGrid(int width, int height, int bucketSize, int capacity)
{
    private readonly int columns = (width + bucketSize - 1) / bucketSize;
    private readonly int rows = (height + bucketSize - 1) / bucketSize;
    private readonly int[] heads = new int[checked(((width + bucketSize - 1) / bucketSize) * ((height + bucketSize - 1) / bucketSize))];
    private readonly int[] next = new int[capacity];
    private Point[] points = [];
    private readonly long span = bucketSize * Walker.Scale;
    public long IndexBytes => (long)(heads.Length + next.Length) * sizeof(int);
    public void Rebuild(Point[] input)
    {
        if (input.Length > capacity) throw new ArgumentException("capacity");
        points = input;
        Array.Fill(heads, -1);
        for (int i = 0; i < input.Length; i++)
        {
            if (input[i].Id <= 0 || input[i].X < 0 || input[i].Y < 0 ||
                input[i].X >= width * Walker.Scale || input[i].Y >= height * Walker.Scale)
                throw new ArgumentException("point outside map");
            int bucket = (int)(input[i].Y / span) * columns + (int)(input[i].X / span);
            next[i] = heads[bucket]; heads[bucket] = i;
        }
    }
    public static bool InRange(Point p, long x, long y, long radius)
    {
        Int128 dx = (Int128)p.X - x, dy = (Int128)p.Y - y;
        return dx * dx + dy * dy <= (Int128)radius * radius;
    }
    private (int MinX, int MaxX, int MinY, int MaxY) Bounds(long x, long y, long radius)
    {
        if (x < 0 || y < 0 || x >= width * Walker.Scale || y >= height * Walker.Scale ||
            radius < 0 || radius > Math.Max(width, height) * Walker.Scale)
            throw new ArgumentOutOfRangeException();
        int minX = (int)Math.Clamp((x - radius) / span, 0, columns - 1);
        int maxX = (int)Math.Clamp((x + radius) / span, 0, columns - 1);
        int minY = (int)Math.Clamp((y - radius) / span, 0, rows - 1);
        int maxY = (int)Math.Clamp((y + radius) / span, 0, rows - 1);
        return (minX, maxX, minY, maxY);
    }
    public int Query(long x, long y, long radius, List<int> result)
    {
        result.Clear();
        var (minX, maxX, minY, maxY) = Bounds(x, y, radius);
        int candidates = 0;
        for (int by = minY; by <= maxY; by++)
        for (int bx = minX; bx <= maxX; bx++)
        for (int i = heads[by * columns + bx]; i >= 0; i = next[i])
        {
            candidates++;
            if (InRange(points[i], x, y, radius)) result.Add(points[i].Id);
        }
        result.Sort(); // deterministic order for order-dependent combat callbacks
        return candidates;
    }

    // Target selection only needs the best candidate; do not materialize/sort every hit.
    public int Nearest(long x, long y, long radius)
    {
        var (minX, maxX, minY, maxY) = Bounds(x, y, radius);
        int best = 0; // reserved: no target
        Int128 bestDistance = (Int128)radius * radius;
        for (int by = minY; by <= maxY; by++)
        for (int bx = minX; bx <= maxX; bx++)
        for (int i = heads[by * columns + bx]; i >= 0; i = next[i])
        {
            Point p = points[i];
            Int128 dx = (Int128)p.X - x, dy = (Int128)p.Y - y;
            Int128 distance = dx * dx + dy * dy;
            if (distance < bestDistance || distance == bestDistance && (best == 0 || p.Id < best))
            { best = p.Id; bestDistance = distance; }
        }
        return best;
    }
}
