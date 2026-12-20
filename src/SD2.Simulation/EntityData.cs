// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;

namespace SD2.Simulation;

// Only Player and Team have special validation. The other roles describe the fixture,
// not a closed registry of gameplay entity types.
public enum EntityKind { Generic = 0, Player = 1, Team = 2, Tower = 3, Weapon = 4, Projectile = 5, Marker = 6 }

public readonly record struct Ownership(EntityId Owner, bool InheritsParent = false)
{
    public static Ownership Neutral => default;
    public static Ownership Inherited => new(EntityId.None, true);
    public static Ownership Explicit(EntityId player) => new(player);
}

// Historical IDs, not live references. Captured once at the triggering event.
public readonly record struct SourceSnapshot(EntityId Source, EntityId Owner, EntityId Team);

// Velocity in world units/second; signed raw remainders are authoritative.
// EmitEcho is a temporary probe-system flag, not a production gameplay mechanic.
public readonly record struct MotionState(Vec2 VelocityPerSecond, int RemainderX = 0,
    int RemainderY = 0, bool EmitEcho = false);

// Detached value data. None / null denotes the absent optional relation/component.
public readonly record struct EntitySpec(
    EntityKind Kind = EntityKind.Generic,
    EntityId Parent = default,
    Ownership Ownership = default,
    EntityId Team = default,
    EntityId Target = default,
    SourceSnapshot? Attribution = null,
    Vec2? Position = null,
    MotionState? Motion = null,
    DefinitionId Definition = default);

public readonly record struct EntityState(EntityId Id, EntitySpec Spec);

public enum WorldError
{
    None, MissingEntity, DuplicateId, InvalidId, InvalidKind, InvalidParent, ParentCycle,
    InvalidOwner, InvalidTeam, InvalidTarget, InvalidAttribution, InvalidAllocator, IdExhausted, InvalidMotion
}

public sealed class WorldRuleException(WorldError error, string message) : InvalidOperationException(message)
{
    public WorldError Error { get; } = error;
}
