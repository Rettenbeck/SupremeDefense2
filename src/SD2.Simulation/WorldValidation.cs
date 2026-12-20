// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;

namespace SD2.Simulation;

internal static class WorldValidation
{
    public static WorldRuleException Fail(WorldError code, string message) => new(code, message);

    // Check candidate data against the complete live ID/role registry. Historical
    // references alone may point at already removed IDs below the allocator watermark.
    public static void ValidateSpec(EntityId id, EntitySpec spec, ulong nextId, Func<EntityId, EntityKind?> lookup)
    {
        if (!Enum.IsDefined(spec.Kind)) throw Fail(WorldError.InvalidKind, "Unknown entity kind.");
        if (!spec.Parent.IsNone)
        {
            if (id == spec.Parent) throw Fail(WorldError.ParentCycle, "Self parenting.");
            if (spec.Kind is EntityKind.Player or EntityKind.Team || lookup(spec.Parent) is null)
                throw Fail(WorldError.InvalidParent, "Parent must be live; Player and Team are structural roots.");
        }

        if (spec.Ownership.InheritsParent)
        {
            if (!spec.Ownership.Owner.IsNone || spec.Parent.IsNone)
                throw Fail(WorldError.InvalidOwner, "Inherited ownership requires a parent and no explicit owner.");
        }
        else if (!spec.Ownership.Owner.IsNone && lookup(spec.Ownership.Owner) != EntityKind.Player)
            throw Fail(WorldError.InvalidOwner, "Owner must be a live Player or None.");

        if (!spec.Team.IsNone && (spec.Kind != EntityKind.Player || lookup(spec.Team) != EntityKind.Team))
            throw Fail(WorldError.InvalidTeam, "Only Players can reference a live Team.");
        if (!spec.Target.IsNone && lookup(spec.Target) is null)
            throw Fail(WorldError.InvalidTarget, "Target must be live or None.");

        if (spec.Motion is { } motion &&
            (spec.Position is null || (motion.EmitEcho && spec.Kind != EntityKind.Marker)))
            throw Fail(WorldError.InvalidMotion, "Motion requires a position; echo is a Marker-only sample flag.");

        if (spec.Attribution is { } source)
        {
            if (source.Source.IsNone || source.Source.Value >= nextId ||
                source.Owner.Value >= nextId || source.Team.Value >= nextId ||
                (!source.Owner.IsNone && lookup(source.Owner) is { } ownerKind && ownerKind != EntityKind.Player) ||
                (!source.Team.IsNone && lookup(source.Team) is { } teamKind && teamKind != EntityKind.Team))
                throw Fail(WorldError.InvalidAttribution, "Source snapshot must contain historical IDs below the allocator watermark, with valid live roles.");
        }
    }

    public static void ValidateRestore(IReadOnlyDictionary<EntityId, EntitySpec> rows, ulong nextId)
    {
        if (nextId == 0 || rows.Keys.Any(id => id.Value >= nextId))
            throw Fail(WorldError.InvalidAllocator, "Next ID must exceed every explicit live ID.");
        EntityKind? Lookup(EntityId id) => rows.TryGetValue(id, out var spec) ? spec.Kind : null;
        foreach (var (id, spec) in rows)
            ValidateSpec(id, spec, nextId, Lookup);

        // Iterative, linear forest validation (including very deep trees).
        var done = new HashSet<EntityId>();
        foreach (var id in rows.Keys)
        {
            var path = new HashSet<EntityId>();
            var current = id;
            while (!current.IsNone && !done.Contains(current))
            {
                if (!path.Add(current)) throw Fail(WorldError.ParentCycle, "Parent cycle in restored forest.");
                current = rows[current].Parent;
            }
            done.UnionWith(path);
        }
    }
}
