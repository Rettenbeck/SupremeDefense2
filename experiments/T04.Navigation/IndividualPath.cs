namespace SD2.Experiments.Navigation;

// Reference A* for a single point-agent with 4-neighbor unit costs.
// Not invoked per mob, no hierarchical/weighted/radius support in this experiment.
public static class IndividualPath
{
    private readonly record struct Node(Cell Cell, int G);
    public static Cell[] Find(Map map, Rect region, Cell start, Cell goal)
    {
        if (!map.Valid(region) || !region.Contains(start) || !region.Contains(goal) ||
            (map[start] & Terrain.Walk) == 0 || (map[goal] & Terrain.Walk) == 0) return [];
        int H(Cell c) => Math.Abs(c.X - goal.X) + Math.Abs(c.Y - goal.Y);
        int Key(Cell c) => (c.Y - region.Y) * region.Width + c.X - region.X;
        var open = new PriorityQueue<Node, (int Cost, int Heuristic, int StableKey)>();
        var costs = new Dictionary<Cell, int> { [start] = 0 };
        var parents = new Dictionary<Cell, Cell>();
        open.Enqueue(new(start, 0), (H(start), H(start), Key(start)));
        while (open.TryDequeue(out var node, out _))
        {
            if (costs[node.Cell] != node.G) continue;
            if (node.Cell == goal)
            {
                var path = new List<Cell> { goal };
                while (path[^1] != start) path.Add(parents[path[^1]]);
                path.Reverse(); return path.ToArray();
            }
            var c = node.Cell;
            Cell[] neighbors = [new(c.X, c.Y - 1), new(c.X + 1, c.Y), new(c.X, c.Y + 1), new(c.X - 1, c.Y)];
            foreach (var n in neighbors)
            {
                if (!region.Contains(n) || (map[n] & Terrain.Walk) == 0) continue;
                int g = node.G + 1;
                if (costs.TryGetValue(n, out int old) && old <= g) continue;
                costs[n] = g; parents[n] = c;
                int h = H(n);
                open.Enqueue(new(n, g), (g + h, h, Key(n)));
            }
        }
        return [];
    }
}
