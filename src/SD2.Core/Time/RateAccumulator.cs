// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Numerics;

namespace SD2.Core.Time;

/// <summary>Preserves the signed fractional raw remainder across ticks.
/// Immutable to make advancing/restoring the complete state explicit.</summary>
public readonly record struct RateAccumulator
{
    public const int DefaultTicksPerSecond = 30;

    public RateAccumulator(int ticksPerSecond, int remainder = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
        if (remainder <= -ticksPerSecond || remainder >= ticksPerSecond)
            throw new ArgumentOutOfRangeException(nameof(remainder));
        TicksPerSecond = ticksPerSecond;
        Remainder = remainder;
    }

    public int TicksPerSecond { get; }
    public int Remainder { get; }

    /// <summary>Returns the amount for this tick and the next accumulator state.
    /// Default-initialized accumulators are invalid; choose the tick rate explicitly.</summary>
    public (Fixed6 Delta, RateAccumulator Next) Step(Fixed6 ratePerSecond)
    {
        if (TicksPerSecond <= 0)
            throw new InvalidOperationException("Rate accumulator has not been initialized.");
        Int128 total = (Int128)ratePerSecond.Raw + Remainder;
        var delta = new Fixed6(checked((long)(total / TicksPerSecond)));
        return (delta, new RateAccumulator(TicksPerSecond, checked((int)(total % TicksPerSecond))));
    }
}
