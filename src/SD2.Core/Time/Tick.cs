// SPDX-License-Identifier: Apache-2.0
using System.Globalization;

namespace SD2.Core.Time;

/// <summary>Unsigned completed-tick index. Zero represents the initialized world.</summary>
public readonly record struct Tick(ulong Value) : IComparable<Tick>
{
    public static Tick Zero => default;
    public Tick Next() => Add(1);
    public Tick Add(ulong count) => new(checked(Value + count));
    public int CompareTo(Tick other) => Value.CompareTo(other.Value);
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
    public static bool operator <(Tick left, Tick right) => left.Value < right.Value;
    public static bool operator >(Tick left, Tick right) => left.Value > right.Value;
    public static bool operator <=(Tick left, Tick right) => left.Value <= right.Value;
    public static bool operator >=(Tick left, Tick right) => left.Value >= right.Value;
}
