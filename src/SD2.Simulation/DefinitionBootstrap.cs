// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;

namespace SD2.Simulation;

/// <summary>Trusted initial scenario request. Root order defines allocation;
/// ownership/team are explicit match-local references, not encoded in definitions.
/// Optional position override affects this root only, not its children.</summary>
public readonly record struct DefinitionSpawn(DefinitionId Definition, Vec2? PositionOverride = null,
    EntityId Owner = default, EntityId Team = default);

internal static class DefinitionBootstrap
{
    internal static EntityState[] Plan(RulesPackage rules, IEnumerable<DefinitionSpawn> roots, ulong firstId = 1)
    {
        ArgumentNullException.ThrowIfNull(roots);
        var rows = new List<EntityState>();
        foreach (var request in roots)
        {
            var definition = rules.Get(request.Definition);
            if (request.PositionOverride is not null && definition.InitialPosition is null)
                throw new ArgumentException("A position override requires a position component.", nameof(roots));
            Add(definition, EntityId.None, request);
        }
        // World.Restore validates all live references and roles before allocating
        // actual ECS entities. No partly created world can escape on rejection.
        return rows.ToArray();

        void Add(EntityDefinition definition, EntityId parent, DefinitionSpawn request)
        {
            if (rows.Count >= RulesLoader.MaxExpandedEntities)
                throw new ArgumentException("Diagnostic bootstrap exceeds expanded entity limit.", nameof(roots));
            var id = new EntityId(checked(firstId + (ulong)rows.Count));
            if (id.Value == ulong.MaxValue) throw new OverflowException("Entity ID allocator exhausted.");
            // No implicit parent transform. A child gets its own initial data;
            // inherited ownership is independent of positional data.
            var owner = parent.IsNone ? Ownership.Explicit(request.Owner) : Ownership.Inherited;
            var spec = new EntitySpec(MapKind(definition.Kind), Parent: parent, Ownership: owner,
                Team: parent.IsNone ? request.Team : EntityId.None,
                Position: parent.IsNone ? request.PositionOverride ?? definition.InitialPosition : definition.InitialPosition,
                Motion: definition.VelocityPerSecond is { } v ? new MotionState(v) : null,
                Definition: definition.Id);
            rows.Add(new(id, spec));
            // Loader bounds depth and expanded counts. Preorder follows explicit
            // child array order, including repeated occurrences.
            foreach (var child in definition.Children)
                Add(rules.Get(child), id, default);
        }
    }

    internal static EntityKind MapKind(DefinitionKind kind) => kind switch
    {
        DefinitionKind.Generic => EntityKind.Generic,
        DefinitionKind.Player => EntityKind.Player,
        DefinitionKind.Team => EntityKind.Team,
        DefinitionKind.Tower => EntityKind.Tower,
        DefinitionKind.Weapon => EntityKind.Weapon,
        DefinitionKind.Projectile => EntityKind.Projectile,
        DefinitionKind.Marker => EntityKind.Marker,
        _ => throw new InvalidOperationException("Unhandled definition role.")
    };
}
