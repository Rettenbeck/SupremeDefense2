using Friflo.Engine.ECS;
namespace SD2.Experiments.Ecs;

public sealed class FrifloStore : IStore
{
    private readonly EntityStore store = new();
    private readonly Dictionary<int, Entity> entities = new();

    private readonly ArchetypeQuery<Position, Velocity> movement;
    private readonly ArchetypeQuery<Meta, Velocity> movingIds;
    public FrifloStore()
    {
        movement = store.Query<Position, Velocity>();
        movingIds = store.Query<Meta, Velocity>();
    }

    public void Create(Row row)
    {
        Entity e = store.CreateEntity();
        e.AddComponent(row.Meta);
        if (row.Position is { } p) e.AddComponent(p);
        if (row.Velocity is { } v) e.AddComponent(v);
        if (row.Status is { } s) e.AddComponent(s);
        entities.Add(row.Meta.Id, e);
    }
    public void Delete(int id) { entities[id].DeleteEntity(); entities.Remove(id); }
    public void SetStatus(int id, bool enabled)
    {
        var e = entities[id];
        if (enabled) e.AddComponent(new Status(1)); else e.RemoveComponent<Status>();
    }
    public void Transfer(int id, int owner) { ref var m = ref entities[id].GetComponent<Meta>(); m.Owner = owner; }
    public void Move() => movement.ForEachEntity(static (ref Position p, ref Velocity v, Entity _) => { p.X += v.X; p.Y += v.Y; });
    public Row[] Snapshot() => entities.OrderBy(x => x.Key).Select(x => new Row(
        x.Value.GetComponent<Meta>(),
        x.Value.TryGetComponent<Position>(out var p) ? p : null,
        x.Value.TryGetComponent<Velocity>(out var v) ? v : null,
        x.Value.TryGetComponent<Status>(out var s) ? s : null)).ToArray();
    public int[] QueryIds()
    {
        var ids = new List<int>();
        movingIds.ForEachEntity((ref Meta m, ref Velocity _, Entity e) => ids.Add(m.Id));
        return ids.ToArray();
    }
    public void Dispose() { }
}
