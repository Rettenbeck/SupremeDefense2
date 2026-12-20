// SPDX-License-Identifier: Apache-2.0
using SD2.Core.Random;

namespace SD2.Tests;

public sealed class Pcg32Tests
{
    [Fact]
    public void ReferenceVectorMatchesPreviouslyEstablishedSemantics()
    {
        var generator = new Pcg32(42, 54);
        uint[] expected = [0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e];
        foreach (var value in expected)
            Assert.Equal(value, generator.NextUInt32());
    }

    [Fact]
    public void StreamIsolationAndRestore()
    {
        var a = new Pcg32(42, 1);
        var b = new Pcg32(42, 1);
        var unrelated = new Pcg32(42, 2);
        var anotherSeed = new Pcg32(43, 1);
        Assert.NotEqual(a.Increment, unrelated.Increment);
        Assert.NotEqual(a.State, anotherSeed.State);
        for (int i = 0; i < 200; i++)
        {
            _ = unrelated.NextBounded(13);
            _ = unrelated.NextUInt32();
            Assert.Equal(a.NextUInt32(), b.NextUInt32());
        }
        var restored = Pcg32.FromState(a.State, a.Increment);
        for (int i = 0; i < 512; i++)
            Assert.Equal(a.NextBounded(77), restored.NextBounded(77));
        Assert.Equal(a.State, restored.State);
    }

    [Fact]
    public void BoundedGenerationActuallyRejectsLowDraws()
    {
        // With state zero and odd increment 1, early outputs are zero.
        // uint.MaxValue has threshold 1, so a modulo-only implementation would fail.
        var oracle = Pcg32.FromState(0, 1);
        var bounded = Pcg32.FromState(0, 1);
        int draws = 0;
        uint value;
        do
        {
            value = oracle.NextUInt32();
            draws++;
            Assert.True(draws < 100);
        } while (value == 0);
        Assert.True(draws > 1);
        Assert.Equal(value % uint.MaxValue, bounded.NextBounded(uint.MaxValue));
        Assert.Equal(oracle.State, bounded.State);
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(17u)]
    [InlineData(2147483649u)]
    [InlineData(uint.MaxValue)]
    public void BoundedResultsStayInsideExclusiveUpperBound(uint bound)
    {
        var generator = new Pcg32(ulong.MaxValue, Pcg32.MaxStream);
        for (int i = 0; i < 1000; i++)
            Assert.True(generator.NextBounded(bound) < bound);
    }

    [Fact]
    public void InvalidStreamAndBoundRejectedWithoutAdvancing()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Pcg32(1, Pcg32.MaxStream + 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Pcg32.FromState(0, 2));
        Assert.Throws<InvalidOperationException>(() => default(Pcg32).NextUInt32());
        var generator = new Pcg32(42, 54);
        ulong previous = generator.State;
        Assert.Throws<ArgumentOutOfRangeException>(() => generator.NextBounded(0));
        Assert.Equal(previous, generator.State);
    }
}
