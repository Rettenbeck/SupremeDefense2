using Flecs.NET.Core;
namespace SD2.Experiments.Ecs;

public sealed class FlecsStore : IStore
{
    private readonly World world = World.Create();
    private readonly Dictionary<int, Entity> entities = new();
    private Query<Position, Velocity> movement;
    private Query<Meta, Velocity> movingIds;
    public FlecsStore()
    {
        movement = world.Query<Position, Velocity>();
        movingIds = world.Query<Meta, Velocity>();
    }
    public void Create(Row row)
    {
        Entity e = world.Entity().Set(row.Meta);
        if (row.Position is { } p) e.Set(p);
        if (row.Velocity is { } v) e.Set(v);
        if (row.Status is { } s) e.Set(s);
        entities.Add(row.Meta.Id, e);
    }
    public void Delete(int id) { entities[id].Destruct(); entities.Remove(id); }
    public void SetStatus(int id, bool enabled)
    {
        var e = entities[id];
        if (enabled) e.Set(new Status(1)); else e.Remove<Status>();
    }
    public void Transfer(int id, int owner)
    {
        var e = entities[id];
        var m = e.Get<Meta>();
        e.Set(m with { Owner = owner });
    }
    public void Move() => movement.Each(static (ref Position p, ref Velocity v) => { p.X += v.X; p.Y += v.Y; });
    public Row[] Snapshot() => entities.OrderBy(x => x.Key).Select(x => new Row(
        x.Value.Get<Meta>(),
        x.Value.Has<Position>() ? x.Value.Get<Position>() : null,
        x.Value.Has<Velocity>() ? x.Value.Get<Velocity>() : null,
        x.Value.Has<Status>() ? x.Value.Get<Status>() : null)).ToArray();
    public int[] QueryIds()
    {
        var ids = new List<int>();
        movingIds.Each((ref Meta m, ref Velocity _) => ids.Add(m.Id));
        return ids.ToArray();
    }
    public void Dispose() { movingIds.Dispose(); movement.Dispose(); world.Dispose(); }
}
