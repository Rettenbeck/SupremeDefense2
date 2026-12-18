using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

namespace SD2.Experiments.Ecs;

public static class ModProbe
{
    // One fresh process per candidate and loading order to avoid static schema contamination.
    public static void Run(string candidate, string order, string assemblyPath)
    {
        Type? type = null;
        if (order == "before") type = Load(assemblyPath);
        try
        {
            switch (candidate)
            {
                case "Arch":
                    using (var world = Arch.Core.World.Create())
                    {
                        var e = world.Create(new Meta(1, 0, 0, 0));
                        type ??= Load(assemblyPath);
                        object component = Activator.CreateInstance(type, 73)!;
                        world.Add(e, in component);
                        typeof(ModProbe).GetMethod(nameof(CheckArch), BindingFlags.Static | BindingFlags.NonPublic)!
                            .MakeGenericMethod(type).Invoke(null, [world, e, component]);
                    }
                    break;
                case "Friflo":
                    var store = new Friflo.Engine.ECS.EntityStore();
                    var entity = store.CreateEntity();
                    entity.AddComponent(new Meta(1, 0, 0, 0));
                    type ??= Load(assemblyPath);
                    AddFriflo(entity, type);
                    break;
                case "Flecs.NET":
                    using (var world = Flecs.NET.Core.World.Create())
                    {
                        var e = world.Entity().Set(new Meta(1, 0, 0, 0));
                        type ??= Load(assemblyPath);
                        typeof(ModProbe).GetMethod(nameof(AddFlecs), BindingFlags.Static | BindingFlags.NonPublic)!
                            .MakeGenericMethod(type).Invoke(null, [e]);
                    }
                    break;
                default: throw new ArgumentException("Unknown candidate");
            }
            Console.WriteLine(JsonSerializer.Serialize(new { candidate, order, success = true }));
        }
        catch (Exception ex)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { candidate, order, success = false, error = ex.GetBaseException().Message }));
        }
    }

    private static Type Load(string path) => AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path))
        .GetType("SD2.Experiments.Mod.ModCounter", throwOnError: true)!;

    private static void CheckArch<T>(Arch.Core.World world, Arch.Core.Entity e, object component) where T : struct
    {
        if (!world.Has<T>(e) || !world.Get<T>(e).Equals(component)) throw new Exception("component mismatch");
    }

    private static void AddFriflo(Friflo.Engine.ECS.Entity entity, Type type)
    {
        typeof(ModProbe).GetMethod(nameof(AddFrifloTyped), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(type).Invoke(null, [entity]);
    }
    private static void AddFrifloTyped<T>(Friflo.Engine.ECS.Entity e) where T : struct, Friflo.Engine.ECS.IComponent
    {
        var component = (T)Activator.CreateInstance(typeof(T), 73)!;
        e.AddComponent(component);
        if (!e.TryGetComponent<T>(out var value) || !value.Equals(component)) throw new Exception("component mismatch");
    }
    private static void AddFlecs<T>(Flecs.NET.Core.Entity e) where T : struct
    {
        var component = (T)Activator.CreateInstance(typeof(T), 73)!;
        e.Set(component);
        if (!e.Has<T>() || !e.Get<T>().Equals(component)) throw new Exception("component mismatch");
    }
}
