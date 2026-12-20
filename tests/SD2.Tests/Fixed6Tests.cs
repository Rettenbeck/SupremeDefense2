// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using System.Numerics;
using SD2.Core.Numerics;

namespace SD2.Tests;

public sealed class Fixed6Tests
{
    [Theory]
    [InlineData("0", 0L, "0")]
    [InlineData("-0.000000", 0L, "0")]
    [InlineData("00001.230000", 1230000L, "1.23")]
    [InlineData("-0.000001", -1L, "-0.000001")]
    [InlineData("1.000001", 1000001L, "1.000001")]
    [InlineData("9223372036854.775807", long.MaxValue, "9223372036854.775807")]
    [InlineData("-9223372036854.775808", long.MinValue, "-9223372036854.775808")]
    public void ParseAndFormatAreExactAndCanonical(string text, long raw, string canonical)
    {
        Assert.Equal(raw, Fixed6.Parse(text).Raw);
        Assert.True(Fixed6.TryParse(text, out var value));
        Assert.Equal(raw, value.Raw);
        Assert.Equal(canonical, value.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("-")]
    [InlineData(" 1")]
    [InlineData("1 ")]
    [InlineData("+1")]
    [InlineData(".5")]
    [InlineData("1.")]
    [InlineData("1.0000000")]
    [InlineData("1,2")]
    [InlineData("1e3")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1_000")]
    [InlineData("١")]
    [InlineData("1\0")]
    public void RejectsMalformedOrOverPrecision(string text)
    {
        Assert.False(Fixed6.TryParse(text, out var value));
        Assert.Equal(Fixed6.Zero, value);
        Assert.Throws<FormatException>(() => Fixed6.Parse(text));
    }

    [Theory]
    [InlineData("9223372036854.775808")]
    [InlineData("-9223372036854.775809")]
    [InlineData("9223372036855")]
    [InlineData("9999999999999999999999999999999999999999999")]
    public void RejectsUnrepresentableDecimal(string text)
    {
        Assert.False(Fixed6.TryParse(text, out var value));
        Assert.Equal(Fixed6.Zero, value);
        Assert.Throws<OverflowException>(() => Fixed6.Parse(text));
    }

    [Fact]
    public void InvariantParsingAndFormattingEvenWithGermanCulture()
    {
        CultureInfo old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(1234567L, Fixed6.Parse("1.234567").Raw);
            Assert.Equal("1.234567", new Fixed6(1234567).ToString());
            Assert.False(Fixed6.TryParse("1,234567", out _));
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [Fact]
    public void FullRawDomainRoundTripsAndSorts()
    {
        var random = new System.Random(147);
        Span<byte> bytes = stackalloc byte[8];
        for (int i = 0; i < 4096; i++)
        {
            random.NextBytes(bytes);
            var value = new Fixed6(System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(bytes));
            Assert.Equal(value, Fixed6.Parse(value.ToString()));
        }
        Assert.True(Fixed6.MinValue < Fixed6.MaxValue);
        Assert.Equal(0, Fixed6.One.CompareTo(Fixed6.FromInt64(1)));
    }

    [Theory]
    [InlineData(1L, 500000L, 0L)]
    [InlineData(-1L, 500000L, 0L)]
    [InlineData(3L, -500000L, -1L)]
    [InlineData(-3L, -500000L, 1L)]
    [InlineData(long.MaxValue, 1000000L, long.MaxValue)]
    [InlineData(long.MinValue, 1000000L, long.MinValue)]
    public void MultiplicationTruncatesTowardZero(long a, long b, long expected) =>
        Assert.Equal(expected, (new Fixed6(a) * new Fixed6(b)).Raw);

    [Theory]
    [InlineData(1L, 2000000L, 0L)]
    [InlineData(-3L, 2000000L, -1L)]
    [InlineData(3L, -2000000L, -1L)]
    [InlineData(long.MaxValue, 1000000L, long.MaxValue)]
    [InlineData(long.MinValue, 1000000L, long.MinValue)]
    public void DivisionTruncatesTowardZero(long a, long b, long expected) =>
        Assert.Equal(expected, (new Fixed6(a) / new Fixed6(b)).Raw);

    [Fact]
    public void OverflowAndZeroDivisionAreNeverSilent()
    {
        Assert.Throws<OverflowException>(() => Fixed6.MaxValue + new Fixed6(1));
        Assert.Throws<OverflowException>(() => Fixed6.MinValue - new Fixed6(1));
        Assert.Throws<OverflowException>(() => -Fixed6.MinValue);
        Assert.Throws<OverflowException>(() => Fixed6.FromInt64(long.MaxValue));
        Assert.Throws<OverflowException>(() => Fixed6.MaxValue * Fixed6.FromInt64(2));
        Assert.Throws<OverflowException>(() => Fixed6.MinValue / -Fixed6.One);
        Assert.Throws<OverflowException>(() => Fixed6.FromRatio(long.MaxValue, 1));
        Assert.Throws<DivideByZeroException>(() => Fixed6.One / Fixed6.Zero);
        Assert.Throws<DivideByZeroException>(() => Fixed6.FromRatio(1, 0));
        Assert.Equal("-0.333333", Fixed6.FromRatio(-1, 3).ToString());
    }

    [Theory]
    [InlineData(-1L, -1L, 0L)]
    [InlineData(-1000001L, -2L, -1L)]
    [InlineData(-1000000L, -1L, -1L)]
    [InlineData(1999999L, 1L, 1L)]
    [InlineData(long.MinValue, -9223372036855L, -9223372036854L)]
    [InlineData(long.MaxValue, 9223372036854L, 9223372036854L)]
    public void FloorIsNotTruncationForNegativeFractions(long raw, long floor, long truncation)
    {
        Assert.Equal(floor, new Fixed6(raw).FloorToInt64());
        Assert.Equal(truncation, new Fixed6(raw).TruncateToInt64());
    }

    [Fact]
    public void ArithmeticMatchesIndependentBigIntegerOracle()
    {
        var random = new System.Random(1122);
        Span<byte> bytes = stackalloc byte[8];
        for (int i = 0; i < 1024; i++)
        {
            random.NextBytes(bytes);
            long a = System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(bytes);
            random.NextBytes(bytes);
            long b = System.Buffers.Binary.BinaryPrimitives.ReadInt64LittleEndian(bytes);
            // Mix full-range overflow cases with normal, representable magnitudes.
            if (i % 2 == 0) b %= 10_000_000;
            if (b == 0) b = 1;
            var x = new Fixed6(a);
            var y = new Fixed6(b);
            CheckOracle((BigInteger)a + b, () => x + y);
            CheckOracle((BigInteger)a - b, () => x - y);
            CheckOracle((BigInteger)a * b / Fixed6.Scale, () => x * y);
            CheckOracle((BigInteger)a * Fixed6.Scale / b, () => x / y);
        }
    }

    private static void CheckOracle(BigInteger expected, Func<Fixed6> operation)
    {
        if (expected < long.MinValue || expected > long.MaxValue)
            Assert.Throws<OverflowException>(() => { _ = operation(); });
        else
            Assert.Equal((long)expected, operation().Raw);
    }
}
