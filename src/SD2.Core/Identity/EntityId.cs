// SPDX-License-Identifier: Apache-2.0
using System.Globalization;

namespace SD2.Core.Identity;

/// <summary>A match-local identity, not an ECS handle. Zero is None.
/// Allocation and validation of live references belong to the simulation.</summary>
public readonly record struct EntityId(ulong Value) : IComparable<EntityId>
{
    public static EntityId None => default;
    public bool IsNone => Value == 0;
    public int CompareTo(EntityId other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    public static bool operator <(EntityId left, EntityId right) => left.Value < right.Value;
    public static bool operator >(EntityId left, EntityId right) => left.Value > right.Value;
    public static bool operator <=(EntityId left, EntityId right) => left.Value <= right.Value;
    public static bool operator >=(EntityId left, EntityId right) => left.Value >= right.Value;
}
