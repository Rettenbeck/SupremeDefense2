using Arch.Core;
using SD2.Experiments.ModApi;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SD2.Experiments.Rules;

public interface ICodec
{
    JsonNode Normalize(JsonNode node);
    void Attach(World world, Entity entity, JsonNode node);
    JsonNode Capture(World world, Entity entity);
    void Update(World world, Entity entity);
}

internal sealed class Codec<T>(Action<T> validate, Func<T, T>? step) : ICodec where T : struct
{
    private T Decode(JsonNode node)
    {
        T value = DataJson.Read<T>(node);
        if (node is not JsonObject input ||
            !input.Select(p => p.Key).ToHashSet(StringComparer.Ordinal)
                .SetEquals(DataJson.Node(value).AsObject().Select(p => p.Key)))
            throw new JsonException("component property set does not match registered codec");
        validate(value); return value;
    }
    public JsonNode Normalize(JsonNode node) => DataJson.Node(Decode(node));
    public void Attach(World world, Entity entity, JsonNode node) => world.Add(entity, Decode(node));
    public JsonNode Capture(World world, Entity entity) => DataJson.Node(world.Get<T>(entity));
    public void Update(World world, Entity entity)
    {
        if (step is null) return;
        T next = step(world.Get<T>(entity)); validate(next);
        world.Get<T>(entity) = next;
    }
}
public sealed record ModIdentity(string Id, string Version, int ApiVersion, string Sha256, string[] Requires);
public sealed record LocalManifest(ModIdentity Identity, string EntryType);
public sealed class Registry
{
    private readonly Dictionary<string, ICodec> codecs = new(StringComparer.Ordinal);
    private readonly HashSet<Type> types = [];
    private readonly List<ModIdentity> mods = [];
    private bool frozen;
    private string? scope;
    public void RegisterCore()
    {
        if (scope != null || frozen) throw new InvalidOperationException();
        scope = "core";
        try
        {
            Register<Health>("core:health", c => { if (c.Maximum <= 0) throw new ArgumentException("health maximum"); });
            Register<Cost>("core:cost", c => { if (!DataJson.Id(c.Resource) || c.Amount < 0) throw new ArgumentException("cost"); });
            Register<Weapon>("core:weapon", c => { if (c.Range.Raw <= 0 || c.CooldownTicks <= 0 || !DataJson.Id(c.Projectile)) throw new ArgumentException("weapon"); });
            Register<Projectile>("core:projectile", c => { if (c.Speed.Raw <= 0 || c.Damage < 0) throw new ArgumentException("projectile"); });
        }
        finally { scope = null; }
    }
    private sealed class Registrar(Registry owner, string ns) : IComponentRegistry
    {
        public void Register<T>(string typeId, Action<T> validate, Func<T, T>? step = null) where T : struct
        {
            if (owner.scope != ns) throw new InvalidOperationException("registration is closed");
            owner.Register(typeId, validate, step);
        }
    }
    private void Register<T>(string id, Action<T> validate, Func<T,T>? step = null) where T : struct
    {
        if (frozen || scope is null) throw new InvalidOperationException("registration closed");
        if (!DataJson.Id(id) || !id.StartsWith(scope + ":", StringComparison.Ordinal) ||
            codecs.ContainsKey(id) || types.Contains(typeof(T))) throw new ArgumentException($"duplicate or invalid type id: {id}");
        types.Add(typeof(T));
        codecs.Add(id, new Codec<T>(validate, step));
    }

    // Only the explicit local operator passes trusted path + pinned manifest. Never from saved JSON.
    // Shared default AssemblyLoadContext is intentional for the single, dependency-free probe.
    public void LoadTrusted(string path, LocalManifest manifest)
    {
        if (frozen || scope != null) throw new InvalidOperationException("registration closed");
        var m = manifest.Identity;
        if (m.ApiVersion != 1 || !DataJson.Id(m.Id) || !m.Id.EndsWith(":mod", StringComparison.Ordinal) ||
            m.Id == "core:mod" || mods.Any(x => x.Id == m.Id) ||
            string.IsNullOrWhiteSpace(m.Version) || m.Requires.Any(id => !mods.Any(x => x.Id == id)))
            throw new ArgumentException("manifest incompatible, duplicate, or dependency missing");
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length > DataJson.LimitBytes || Convert.ToHexString(SHA256.HashData(bytes)) != m.Sha256)
            throw new ArgumentException("DLL hash mismatch");
        using var stream = new MemoryStream(bytes, writable: false);
        var assembly = AssemblyLoadContext.Default.LoadFromStream(stream);
        Type entry = assembly.GetType(manifest.EntryType, throwOnError: true)!;
        if (!typeof(IMod).IsAssignableFrom(entry) || entry.IsAbstract || entry.GetConstructor(Type.EmptyTypes) == null)
            throw new ArgumentException("invalid entry point");
        scope = m.Id.Split(':')[0];
        // Failed mod registration discards the entire fresh registry/session, no hot unload guarantee.
        try
        {
            ((IMod)Activator.CreateInstance(entry)!).Register(new Registrar(this, scope));
            mods.Add(m with { Requires = m.Requires.ToArray() });
        }
        finally { scope = null; }
    }
    public void Freeze()
    {
        if (scope != null) throw new InvalidOperationException("registration ongoing");
        frozen = true;
    }
    public bool Frozen => frozen;
    public ICodec this[string id] => frozen && codecs.TryGetValue(id, out var c) ? c :
        throw new ArgumentException($"unregistered component or open registry: {id}");
    public ModIdentity[] Manifest => mods.Select(m => m with { Requires = m.Requires.ToArray() }).ToArray();
    public string ManifestHash => DataJson.Hash(DataJson.Node(Manifest));
}
public readonly record struct Health(int Maximum);
public readonly record struct Cost(string Resource, long Amount);
public readonly record struct Weapon(Fixed6 Range, int CooldownTicks, string Projectile);
public readonly record struct Projectile(Fixed6 Speed, int Damage);
