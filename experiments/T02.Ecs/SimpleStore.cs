using System.Runtime.InteropServices;
namespace SD2.Experiments.Ecs;

// Small typed-column baseline (not a complete ECS). A dictionary per component,
// and a stable external entity ID. No production API or generalized mod registry.
public sealed class SimpleStore : IStore
{
    private readonly Dictionary<int, Meta> meta = new();
    private readonly Dictionary<int, Position> positions = new();
    private readonly Dictionary<int, Velocity> velocities = new();
    private readonly Dictionary<int, Status> status = new();
    public void Create(Row row)
    {
        int id = row.Meta.Id;
        meta.Add(id, row.Meta);
        if (row.Position is { } p) positions.Add(id, p);
        if (row.Velocity is { } v) velocities.Add(id, v);
        if (row.Status is { } s) status.Add(id, s);
    }
    public void Delete(int id)
    {
        if (!meta.Remove(id)) throw new InvalidOperationException("Unknown ID");
        positions.Remove(id); velocities.Remove(id); status.Remove(id);
    }
    public void SetStatus(int id, bool enabled)
    {
        if (!meta.ContainsKey(id)) throw new InvalidOperationException("Unknown ID");
        if (enabled) status[id] = new(1); else status.Remove(id);
    }
    public void Transfer(int id, int owner) => meta[id] = meta[id] with { Owner = owner };
    public void Move()
    {
        foreach (var (id, velocity) in velocities)
        {
            ref var position = ref CollectionsMarshal.GetValueRefOrNullRef(positions, id);
            position.X += velocity.X;
            position.Y += velocity.Y;
        }
    }
    public Row[] Snapshot() => meta.OrderBy(x => x.Key).Select(x => new Row(x.Value,
        positions.TryGetValue(x.Key, out var p) ? p : null,
        velocities.TryGetValue(x.Key, out var v) ? v : null,
        status.TryGetValue(x.Key, out var s) ? s : null)).ToArray();
    public int[] QueryIds() => velocities.Keys.ToArray();
    public void Dispose() { }
}
