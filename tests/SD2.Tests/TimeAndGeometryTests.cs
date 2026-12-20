// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Core.Time;

namespace SD2.Tests;

public sealed class TimeAndGeometryTests
{
    [Fact]
    public void EntityIdAndTickAreTypedOrderedAndDoNotWrap()
    {
        Assert.True(default(EntityId).IsNone);
        Assert.True(EntityId.None.IsNone);
        Assert.False(new EntityId(1).IsNone);
        Assert.True(new EntityId(1) < new EntityId(ulong.MaxValue));
        Assert.Equal("18446744073709551615", new EntityId(ulong.MaxValue).ToString());
        Assert.Equal(new Tick(1), Tick.Zero.Next());
        Assert.Equal(new Tick(30), Tick.Zero.Add(30));
        Assert.Throws<OverflowException>(() => new Tick(ulong.MaxValue).Next());
        Assert.Throws<OverflowException>(() => new Tick(1).Add(ulong.MaxValue));
    }

    [Theory]
    [InlineData(1000001L, 30)]
    [InlineData(-1000001L, 30)]
    [InlineData(100000000L, 30)]
    [InlineData(0L, 30)]
    [InlineData(long.MaxValue, 30)]
    [InlineData(long.MinValue, 30)]
    [InlineData(1000001L, 7)]
    [InlineData(long.MaxValue, 1)]
    public void ConstantRateConservesRawUnitsOverOneSecond(long raw, int tps)
    {
        var state = new RateAccumulator(tps);
        Int128 sum = 0;
        for (int i = 0; i < tps; i++)
        {
            var (delta, next) = state.Step(new Fixed6(raw));
            sum += delta.Raw;
            state = next;
            Assert.InRange(state.Remainder, -tps + 1, tps - 1);
        }
        Assert.Equal((Int128)raw, sum);
        Assert.Equal(0, state.Remainder);
    }

    [Fact]
    public void SignedRemainderRestoresAndHandlesRateChanges()
    {
        var initial = new RateAccumulator(30);
        var (delta, next) = initial.Step(new Fixed6(-1));
        Assert.Equal(Fixed6.Zero, delta);
        Assert.Equal(-1, next.Remainder);
        Assert.Equal(0, initial.Remainder); // immutable
        var restored = new RateAccumulator(next.TicksPerSecond, next.Remainder);
        Assert.Equal(next.Step(new Fixed6(0)), restored.Step(new Fixed6(0)));
        Assert.Equal(-1, next.Step(Fixed6.Zero).Next.Remainder);
        Int128 total = next.Remainder;
        Int128 accumulatedDelta = 0;
        for (int i = 0; i < 100; i++)
        {
            long raw = (i % 2 == 0 ? 1 : -1) * (1000001L + i);
            var (a, aNext) = next.Step(new Fixed6(raw));
            var (b, bNext) = restored.Step(new Fixed6(raw));
            Assert.Equal((a, aNext), (b, bNext));
            total += raw;
            accumulatedDelta += a.Raw;
            next = aNext;
            restored = bNext;
            Assert.Equal(total, accumulatedDelta * 30 + next.Remainder);
        }
    }

    [Fact]
    public void InvalidRateStateRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateAccumulator(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateAccumulator(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateAccumulator(30, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateAccumulator(30, -30));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RateAccumulator(30, int.MinValue));
        Assert.Throws<InvalidOperationException>(() => default(RateAccumulator).Step(Fixed6.One));
    }

    [Fact]
    public void GridIsHalfOpenAndRowMajorWithoutAllocatingCells()
    {
        var grid = new GridBounds(4096, 4096);
        Assert.Equal(16_777_216, grid.CellCount);
        Assert.True(grid.TryWorldToCell(Vec2.Zero, out var origin));
        Assert.Equal(new GridCell(0, 0), origin);
        Assert.True(grid.TryWorldToCell(new(Fixed6.Parse("4095.999999"), Fixed6.Parse("4095.999999")), out var last));
        Assert.Equal(new GridCell(4095, 4095), last);
        Assert.Equal(16_777_215, grid.ToIndex(last));
        Assert.Equal(last, grid.FromIndex(16_777_215));
        Assert.Equal(4097, grid.ToIndex(new GridCell(1, 1)));
        Assert.False(grid.TryWorldToCell(new(new Fixed6(-1), Fixed6.Zero), out _));
        Assert.False(grid.TryWorldToCell(new(Fixed6.FromInt64(4096), Fixed6.Zero), out _));
        Assert.False(grid.TryWorldToCell(new(Fixed6.Zero, Fixed6.FromInt64(4096)), out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.ToIndex(new GridCell(-1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.FromIndex(grid.CellCount));
        Assert.Throws<OverflowException>(() => new GridBounds(int.MaxValue, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GridBounds(0, 1));
    }

    [Fact]
    public void SquaredDistanceIsExactAndChecked()
    {
        var a = new Vec2(Fixed6.Parse("1.5"), Fixed6.Parse("-2"));
        var b = new Vec2(Fixed6.Parse("4.5"), Fixed6.Parse("2"));
        Assert.Equal((Int128)25 * Fixed6.Scale * Fixed6.Scale, Vec2.SquaredDistanceRaw(a, b));
        Assert.Equal(Vec2.SquaredDistanceRaw(a, b), Vec2.SquaredDistanceRaw(b, a));
        Assert.Equal(Vec2.Zero, a - a);
        var grid = new GridBounds(int.MaxValue, 1);
        var far = new Vec2(Fixed6.FromInt64(int.MaxValue) - new Fixed6(1), new Fixed6(999999));
        Assert.True(grid.Contains(far));
        Assert.True(Vec2.SquaredDistanceRaw(Vec2.Zero, far) > 0);
        Assert.Throws<OverflowException>(() => Vec2.SquaredDistanceRaw(
            new Vec2(Fixed6.MinValue, Fixed6.MinValue), new Vec2(Fixed6.MaxValue, Fixed6.MaxValue)));
    }
}
