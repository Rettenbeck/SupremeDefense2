// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Rules;

namespace SD2.Simulation;

// Private implementation of the component schema. The ECS handles and mutable refs
// never cross the simulation boundary.
internal readonly record struct IdentityComponent(EntityId Id, EntityKind Kind, DefinitionId Definition);
internal readonly record struct ParentComponent(EntityId Parent);
internal readonly record struct OwnershipComponent(Ownership Value);
internal readonly record struct TeamComponent(EntityId Team);
internal readonly record struct TargetComponent(EntityId Target);
internal readonly record struct AttributionComponent(SourceSnapshot Value);
internal readonly record struct PositionComponent(Vec2 Value);
internal readonly record struct MotionComponent(MotionState Value);
