using Arch.Core;
namespace SD2.Experiments.Ecs;

public sealed class ArchStore : IStore
{
    private readonly World world = World.Create();
    private readonly Dictionary<int, Entity> entities = new();
    private readonly QueryDescription movement = new QueryDescription().WithAll<Position, Velocity>();
    private readonly QueryDescription movingIds = new QueryDescription().WithAll<Meta, Velocity>();

    public void Create(Row row)
    {
        Entity entity = world.Create(row.Meta);
        if (row.Position is { } p) world.Add(entity, p);
        if (row.Velocity is { } v) world.Add(entity, v);
        if (row.Status is { } s) world.Add(entity, s);
        entities.Add(row.Meta.Id, entity);
    }
    public void Delete(int id) { world.Destroy(entities[id]); entities.Remove(id); }
    public void SetStatus(int id, bool enabled)
    {
        var e = entities[id];
        bool has = world.Has<Status>(e);
        if (enabled && !has) world.Add(e, new Status(1));
        else if (!enabled && has) world.Remove<Status>(e);
    }
    public void Transfer(int id, int owner) { ref var m = ref world.Get<Meta>(entities[id]); m.Owner = owner; }
    public void Move() => world.Query(in movement, static (ref Position p, ref Velocity v) => { p.X += v.X; p.Y += v.Y; });
    public Row[] Snapshot() => entities.OrderBy(x => x.Key).Select(x => new Row(
        world.Get<Meta>(x.Value),
        world.Has<Position>(x.Value) ? world.Get<Position>(x.Value) : null,
        world.Has<Velocity>(x.Value) ? world.Get<Velocity>(x.Value) : null,
        world.Has<Status>(x.Value) ? world.Get<Status>(x.Value) : null)).ToArray();
    public int[] QueryIds()
    {
        var ids = new List<int>();
        world.Query(in movingIds, (ref Meta m, ref Velocity _) => ids.Add(m.Id));
        return ids.ToArray();
    }
    public void Dispose() => world.Dispose();
}
