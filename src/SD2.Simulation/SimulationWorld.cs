// SPDX-License-Identifier: Apache-2.0
using Arch.Core;
using SD2.Core.Identity;
using SD2.Core.Numerics;

namespace SD2.Simulation;

/// <summary>One authoritative match-local world. Single writer, no public Arch handles.
/// Future systems and the trusted simulation/command layer own mutations; this is not a UI API.
/// </summary>
public sealed partial class SimulationWorld : IDisposable
{
    private readonly World world = World.Create();
    private readonly Dictionary<EntityId, Entity> entities = [];
    private readonly RelationIndex children = new(), owners = new(), teams = new(), targets = new();
    private readonly QueryDescription all = new QueryDescription().WithAll<IdentityComponent>();
    private ulong nextId = 1;
    private bool disposed, queryActive;

    private SimulationWorld() { }

    public static SimulationWorld Create() => new();

    // Restore only the in-memory foundation state, not a save format. Validate the entire
    // graph before allocating any Arch entities. The caller must persist the true historical watermark.
    public static SimulationWorld Restore(IEnumerable<EntityState> states, ulong nextEntityId)
    {
        ArgumentNullException.ThrowIfNull(states);
        var rows = new Dictionary<EntityId, EntitySpec>();
        foreach (var state in states)
        {
            if (state.Id.IsNone) throw WorldValidation.Fail(WorldError.InvalidId, "None cannot be allocated.");
            if (!rows.TryAdd(state.Id, state.Spec))
                throw WorldValidation.Fail(WorldError.DuplicateId, "Duplicate restored ID.");
        }
        WorldValidation.ValidateRestore(rows, nextEntityId);

        var result = Create();
        try
        {
            result.nextId = nextEntityId;
            foreach (var (id, spec) in rows)
                result.Insert(id, spec);
            result.ValidateInvariants();
            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    public int Count { get { EnsureReadable(); return entities.Count; } }
    public ulong NextEntityId { get { EnsureReadable(); return nextId; } }

    public bool Contains(EntityId id)
    {
        EnsureReadable();
        return entities.ContainsKey(id);
    }

    public EntityState Get(EntityId id)
    {
        EnsureReadable();
        return Read(Require(id));
    }

    public bool TryGet(EntityId id, out EntityState state)
    {
        EnsureReadable();
        if (entities.TryGetValue(id, out var entity))
        {
            state = Read(entity);
            return true;
        }
        state = default;
        return false;
    }

    public EntityState[] Snapshot()
    {
        EnsureReadable();
        return entities.OrderBy(pair => pair.Key).Select(pair => Read(pair.Value)).ToArray();
    }

    public EntityId[] ChildrenOf(EntityId parent)
    {
        EnsureReadable();
        Require(parent);
        return children.Sources(parent);
    }

    public EntityId Spawn(EntitySpec spec = default)
    {
        EnsureWritable();
        var id = new EntityId(nextId);
        WorldValidation.ValidateSpec(id, spec, nextId, LookupKind);
        // Keep a representable next-ID watermark, even at exhaustion.
        if (nextId == ulong.MaxValue)
            throw WorldValidation.Fail(WorldError.IdExhausted, "Entity ID allocator exhausted.");
        Insert(id, spec);
        nextId = checked(nextId + 1);
        return id;
    }

    public void SetParent(EntityId id, EntityId parent)
    {
        EnsureWritable();
        var entity = Require(id);
        var previous = Read(entity).Spec;
        WorldValidation.ValidateSpec(id, previous with { Parent = parent }, nextId, LookupKind);
        // Check before modifying either the component or its reverse index.
        for (var current = parent; !current.IsNone; current = ParentOf(Require(current)))
            if (current == id) throw WorldValidation.Fail(WorldError.ParentCycle, "Parent cycle.");
        SetOptional<ParentComponent>(entity, parent.IsNone ? null : new(parent));
        children.Replace(previous.Parent, parent, id);
    }

    public void SetOwnership(EntityId id, Ownership ownership)
    {
        EnsureWritable();
        var entity = Require(id);
        var previous = Read(entity).Spec;
        WorldValidation.ValidateSpec(id, previous with { Ownership = ownership }, nextId, LookupKind);
        SetOptional<OwnershipComponent>(entity, ownership == Ownership.Neutral ? null : new(ownership));
        owners.Replace(previous.Ownership.Owner, ownership.Owner, id);
    }

    public void SetTeam(EntityId id, EntityId team)
    {
        EnsureWritable();
        var entity = Require(id);
        var previous = Read(entity).Spec;
        WorldValidation.ValidateSpec(id, previous with { Team = team }, nextId, LookupKind);
        SetOptional<TeamComponent>(entity, team.IsNone ? null : new(team));
        teams.Replace(previous.Team, team, id);
    }

    public void SetTarget(EntityId id, EntityId target)
    {
        EnsureWritable();
        var entity = Require(id);
        var previous = Read(entity).Spec;
        WorldValidation.ValidateSpec(id, previous with { Target = target }, nextId, LookupKind);
        SetOptional<TargetComponent>(entity, target.IsNone ? null : new(target));
        targets.Replace(previous.Target, target, id);
    }

    public void SetPosition(EntityId id, Vec2? position)
    {
        EnsureWritable();
        var entity = Require(id);
        if (position is null && world.Has<MotionComponent>(entity))
            throw WorldValidation.Fail(WorldError.InvalidMotion, "Remove motion before removing position.");
        SetOptional<PositionComponent>(entity, position is { } p ? new(p) : null);
    }

    public void SetMotion(EntityId id, MotionState? motion)
    {
        EnsureWritable();
        var entity = Require(id);
        var previous = Read(entity).Spec;
        WorldValidation.ValidateSpec(id, previous with { Motion = motion }, nextId, LookupKind);
        SetOptional<MotionComponent>(entity, motion is { } m ? new(m) : null);
    }

    public EntityId EffectiveOwner(EntityId id)
    {
        EnsureReadable();
        while (true)
        {
            var entity = Require(id);
            var ownership = Optional<OwnershipComponent>(entity)?.Value ?? Ownership.Neutral;
            if (!ownership.InheritsParent) return ownership.Owner;
            id = ParentOf(entity); // valid inherited ownership always has a parent
        }
    }

    public SourceSnapshot CaptureSource(EntityId source)
    {
        EnsureReadable();
        var owner = EffectiveOwner(source);
        var team = owner.IsNone ? EntityId.None : Optional<TeamComponent>(Require(owner))?.Team ?? EntityId.None;
        return new(source, owner, team);
    }

    /// <summary>Returns the actual deterministic child-first destruction order.
    /// No implicit cascade through ownership, team, target, or historical attribution.
    /// </summary>
    public EntityId[] Destroy(EntityId root)
    {
        EnsureWritable();
        Require(root);
        var order = new List<EntityId>();
        var visited = new HashSet<EntityId>();
        var stack = new Stack<(EntityId Id, bool Expanded)>();
        stack.Push((root, false));
        while (stack.TryPop(out var entry))
        {
            if (entry.Expanded) { order.Add(entry.Id); continue; }
            if (!visited.Add(entry.Id)) throw new InvalidOperationException("Cycle or duplicate in child index.");
            stack.Push((entry.Id, true));
            var childIds = children.Sources(entry.Id);
            for (int i = childIds.Length - 1; i >= 0; i--)
                stack.Push((childIds[i], false));
        }

        // Clear all live incoming non-structural references from surviving entities.
        // Explicit low-level Player destruction neutralizes direct owners; defeat itself
        // is not Destroy(Player) and will be implemented by the game mode later.
        foreach (var id in order)
        {
            foreach (var source in targets.Sources(id))
                if (!visited.Contains(source)) SetTarget(source, EntityId.None);
            foreach (var source in owners.Sources(id))
                if (!visited.Contains(source)) SetOwnership(source, Ownership.Neutral);
            foreach (var source in teams.Sources(id))
                if (!visited.Contains(source)) SetTeam(source, EntityId.None);
        }

        foreach (var id in order)
        {
            var entity = Require(id);
            var spec = Read(entity).Spec;
            children.Remove(spec.Parent, id);
            owners.Remove(spec.Ownership.Owner, id);
            teams.Remove(spec.Team, id);
            targets.Remove(spec.Target, id);
            world.Destroy(entity);
            entities.Remove(id);
        }
        return [.. order];
    }

    /// <summary>Visit the current Arch query without structural changes. Commit queued
    /// spawn/destroy requests only after enumeration, sorted by source ID and local sequence.
    /// If a callback throws, the entire uncommitted queue is discarded.
    /// </summary>
    public MutationReceipt[] VisitAndCommit(Action<EntityState, DeferredMutations> visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        EnsureWritable();
        var intents = new List<MutationIntent>();
        queryActive = true;
        try
        {
            world.Query(in all, (ref IdentityComponent identity) =>
            {
                var writer = new DeferredMutations(intents, identity.Id);
                try { visitor(Read(Require(identity.Id)), writer); }
                finally { writer.Close(); }
            });
        }
        finally { queryActive = false; }

        var receipts = new List<MutationReceipt>(intents.Count);
        foreach (var intent in intents.OrderBy(i => i.Source).ThenBy(i => i.Sequence))
        {
            var affected = intent.Target;
            try
            {
                if (intent.Kind == MutationKind.Spawn) affected = Spawn(intent.Spec);
                else Destroy(intent.Target);
                receipts.Add(new(intent.Source, intent.Sequence, intent.Kind, WorldError.None, affected));
            }
            catch (WorldRuleException ex)
            {
                receipts.Add(new(intent.Source, intent.Sequence, intent.Kind, ex.Error, affected));
            }
        }
        return [.. receipts];
    }

    public void ValidateInvariants()
    {
        EnsureWritable();
        var actual = new HashSet<EntityId>();
        world.Query(in all, (Entity entity, ref IdentityComponent identity) =>
        {
            if (!actual.Add(identity.Id) || !entities.TryGetValue(identity.Id, out var mapped) || !mapped.Equals(entity))
                throw new InvalidOperationException("Arch entity/ID registry mismatch.");
        });
        if (actual.Count != entities.Count || world.Size != entities.Count)
            throw new InvalidOperationException("Arch entity count mismatch.");

        var rows = Snapshot().ToDictionary(row => row.Id, row => row.Spec);
        WorldValidation.ValidateRestore(rows, nextId);
        var expectedChildren = new RelationIndex();
        var expectedOwners = new RelationIndex();
        var expectedTeams = new RelationIndex();
        var expectedTargets = new RelationIndex();
        foreach (var (id, spec) in rows)
        {
            expectedChildren.Add(spec.Parent, id);
            expectedOwners.Add(spec.Ownership.Owner, id);
            expectedTeams.Add(spec.Team, id);
            expectedTargets.Add(spec.Target, id);
        }
        if (!children.SameAs(expectedChildren) || !owners.SameAs(expectedOwners) ||
            !teams.SameAs(expectedTeams) || !targets.SameAs(expectedTargets))
            throw new InvalidOperationException("Reverse relationship index mismatch.");
    }

    public void Dispose()
    {
        if (disposed) return;
        EnsureWritable();
        world.Dispose();
        entities.Clear();
        children.Clear(); owners.Clear(); teams.Clear(); targets.Clear();
        disposed = true;
    }

    private Entity Require(EntityId id) => entities.TryGetValue(id, out var entity)
        ? entity : throw WorldValidation.Fail(WorldError.MissingEntity, "Entity " + id + " is not live in this world.");
    private EntityKind? LookupKind(EntityId id) => entities.TryGetValue(id, out var entity)
        ? world.Get<IdentityComponent>(entity).Kind : null;

    private void Insert(EntityId id, EntitySpec spec)
    {
        var entity = world.Create(new IdentityComponent(id, spec.Kind, spec.Definition));
        if (!spec.Parent.IsNone) world.Add(entity, new ParentComponent(spec.Parent));
        if (spec.Ownership != Ownership.Neutral) world.Add(entity, new OwnershipComponent(spec.Ownership));
        if (!spec.Team.IsNone) world.Add(entity, new TeamComponent(spec.Team));
        if (!spec.Target.IsNone) world.Add(entity, new TargetComponent(spec.Target));
        if (spec.Attribution is { } source) world.Add(entity, new AttributionComponent(source));
        if (spec.Position is { } position) world.Add(entity, new PositionComponent(position));
        if (spec.Motion is { } motion) world.Add(entity, new MotionComponent(motion));
        entities.Add(id, entity);
        children.Add(spec.Parent, id);
        owners.Add(spec.Ownership.Owner, id);
        teams.Add(spec.Team, id);
        targets.Add(spec.Target, id);
    }

    private EntityId ParentOf(Entity entity) => Optional<ParentComponent>(entity)?.Parent ?? EntityId.None;

    private EntityState Read(Entity entity)
    {
        var identity = world.Get<IdentityComponent>(entity);
        return new(identity.Id, new(identity.Kind, ParentOf(entity),
            Optional<OwnershipComponent>(entity)?.Value ?? Ownership.Neutral,
            Optional<TeamComponent>(entity)?.Team ?? EntityId.None,
            Optional<TargetComponent>(entity)?.Target ?? EntityId.None,
            Optional<AttributionComponent>(entity)?.Value,
            Optional<PositionComponent>(entity)?.Value,
            Optional<MotionComponent>(entity)?.Value, identity.Definition));
    }

    private T? Optional<T>(Entity entity) where T : struct => world.Has<T>(entity) ? world.Get<T>(entity) : null;

    private void SetOptional<T>(Entity entity, T? value) where T : struct
    {
        bool has = world.Has<T>(entity);
        if (value is { } component)
        {
            if (has) world.Get<T>(entity) = component;
            else world.Add(entity, component);
        }
        else if (has) world.Remove<T>(entity);
    }

    private void EnsureReadable() => ObjectDisposedException.ThrowIf(disposed, this);

    private void EnsureWritable()
    {
        EnsureReadable();
        if (queryActive)
            throw new InvalidOperationException("Immediate mutation during an Arch query is forbidden; use the deferred writer.");
    }
}
