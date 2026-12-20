// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;

namespace SD2.Simulation;

// Only Player and Team have special validation. The other roles describe the fixture,
// not a closed registry of gameplay entity types.
public enum EntityKind { Generic, Player, Team, Tower, Weapon, Projectile }

public readonly record struct Ownership(EntityId Owner, bool InheritsParent = false)
{
    public static Ownership Neutral => default;
    public static Ownership Inherited => new(EntityId.None, true);
    public static Ownership Explicit(EntityId player) => new(player);
}

// Historical IDs, not live references. Captured once at the triggering event.
public readonly record struct SourceSnapshot(EntityId Source, EntityId Owner, EntityId Team);

// Detached value data. None / null denotes the absent optional relation/component.
public readonly record struct EntitySpec(
    EntityKind Kind = EntityKind.Generic,
    EntityId Parent = default,
    Ownership Ownership = default,
    EntityId Team = default,
    EntityId Target = default,
    SourceSnapshot? Attribution = null,
    Vec2? Position = null);

public readonly record struct EntityState(EntityId Id, EntitySpec Spec);

public enum WorldError
{
    None, MissingEntity, DuplicateId, InvalidId, InvalidKind, InvalidParent, ParentCycle,
    InvalidOwner, InvalidTeam, InvalidTarget, InvalidAttribution, InvalidAllocator, IdExhausted
}

public sealed class WorldRuleException(WorldError error, string message) : InvalidOperationException(message)
{
    public WorldError Error { get; } = error;
}
