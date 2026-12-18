using Friflo.Engine.ECS;

namespace SD2.Experiments.Ecs;

// Shared probe component types. In production these would not depend on a vendor interface.
public record struct Meta(int Id, int Kind, int Owner, int Parent) : IComponent;
public record struct Position(long X, long Y) : IComponent;
public record struct Velocity(int X, int Y) : IComponent;
public record struct Status(int Value) : IComponent;
public record struct Row(Meta Meta, Position? Position, Velocity? Velocity, Status? Status);

public interface IStore : IDisposable
{
    void Create(Row row);
    void Delete(int id);
    void SetStatus(int id, bool enabled);
    void Transfer(int id, int owner);
    void Move();
    Row[] Snapshot();
    int[] QueryIds();
}
