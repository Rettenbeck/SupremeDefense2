// SPDX-License-Identifier: Apache-2.0
using System.Globalization;

namespace SD2.Core.Numerics;

/// <summary>Signed decimal fixed point (one unit = one million raw units).
/// Arithmetic truncates toward zero and throws on overflow or division by zero.</summary>
public readonly record struct Fixed6(long Raw) : IComparable<Fixed6>
{
    public const long Scale = 1_000_000;
    public static Fixed6 Zero => default;
    public static Fixed6 One => new(Scale);
    public static Fixed6 MinValue => new(long.MinValue);
    public static Fixed6 MaxValue => new(long.MaxValue);

    public static Fixed6 FromInt64(long value) => new(checked(value * Scale));
    public static Fixed6 FromRatio(long numerator, long denominator) =>
        new(checked((long)((Int128)numerator * Scale / denominator)));

    public static Fixed6 operator +(Fixed6 left, Fixed6 right) => new(checked(left.Raw + right.Raw));
    public static Fixed6 operator -(Fixed6 left, Fixed6 right) => new(checked(left.Raw - right.Raw));
    public static Fixed6 operator -(Fixed6 value) => new(checked(-value.Raw));
    public static Fixed6 operator *(Fixed6 left, Fixed6 right) =>
        new(checked((long)((Int128)left.Raw * right.Raw / Scale)));
    public static Fixed6 operator /(Fixed6 left, Fixed6 right) =>
        new(checked((long)((Int128)left.Raw * Scale / right.Raw)));

    public int CompareTo(Fixed6 other) => Raw.CompareTo(other.Raw);
    public static bool operator <(Fixed6 left, Fixed6 right) => left.Raw < right.Raw;
    public static bool operator >(Fixed6 left, Fixed6 right) => left.Raw > right.Raw;
    public static bool operator <=(Fixed6 left, Fixed6 right) => left.Raw <= right.Raw;
    public static bool operator >=(Fixed6 left, Fixed6 right) => left.Raw >= right.Raw;

    public long TruncateToInt64() => Raw / Scale;
    /// <summary>Mathematical floor, including negative fractional values.</summary>
    public long FloorToInt64() => Raw / Scale - (Raw % Scale < 0 ? 1 : 0);

    /// <summary>Parses ASCII decimal text: -?[0-9]+(.[0-9]{1,6})?.
    /// No whitespace, plus sign, exponents, grouping or locale decimal separators.
    /// Leading zeros and negative zero are accepted and normalized on output.</summary>
    public static Fixed6 Parse(ReadOnlySpan<char> text)
    {
        return ParseCore(text, out Fixed6 value) switch
        {
            ParseStatus.Success => value,
            ParseStatus.Overflow => throw new OverflowException("Fixed6 value is outside Int64 raw range."),
            _ => throw new FormatException("Expected an invariant decimal with one to six optional fractional digits.")
        };
    }

    public static bool TryParse(ReadOnlySpan<char> text, out Fixed6 value) =>
        ParseCore(text, out value) == ParseStatus.Success;

    private enum ParseStatus { Success, Invalid, Overflow }

    private static ParseStatus ParseCore(ReadOnlySpan<char> text, out Fixed6 value)
    {
        value = Zero;
        if (text.IsEmpty)
            return ParseStatus.Invalid;

        bool negative = text[0] == '-';
        int i = negative ? 1 : 0;
        int first = i;
        // Bound accumulation before every multiplication, including hostile long inputs.
        ulong limit = negative ? 1UL << 63 : long.MaxValue;
        ulong maxWhole = limit / (ulong)Scale;
        ulong whole = 0;
        bool overflow = false;
        while (i < text.Length && IsDigit(text[i]))
        {
            uint digit = (uint)(text[i++] - '0');
            if (!overflow)
            {
                if (whole > (maxWhole - digit) / 10)
                    overflow = true;
                else
                    whole = whole * 10 + digit;
            }
        }

        if (i == first)
            return ParseStatus.Invalid;

        ulong fraction = 0;
        int digits = 0;
        if (i < text.Length && text[i] == '.')
        {
            i++;
            while (i < text.Length && IsDigit(text[i]))
            {
                if (++digits > 6)
                    return ParseStatus.Invalid;
                fraction = fraction * 10 + (uint)(text[i++] - '0');
            }
            if (digits == 0)
                return ParseStatus.Invalid;
        }
        if (i != text.Length)
            return ParseStatus.Invalid;
        if (overflow)
            return ParseStatus.Overflow;

        for (; digits < 6; digits++)
            fraction *= 10;

        ulong magnitude = whole * (ulong)Scale + fraction;
        if (magnitude > limit)
            return ParseStatus.Overflow;
        // Negate in Int128 so the representable long.MinValue has no special overflow.
        value = new Fixed6(checked((long)(negative ? -(Int128)magnitude : magnitude)));
        return ParseStatus.Success;
    }

    private static bool IsDigit(char c) => c >= '0' && c <= '9';

    /// <summary>Canonical invariant form, no unnecessary trailing fractional zeros.</summary>
    public override string ToString()
    {
        ulong magnitude = (ulong)(Raw < 0 ? -(Int128)Raw : Raw);
        ulong integer = magnitude / (ulong)Scale;
        ulong fraction = magnitude % (ulong)Scale;
        var prefix = (Raw < 0 ? "-" : "") + integer.ToString(CultureInfo.InvariantCulture);
        return fraction == 0
            ? prefix
            : prefix + "." + fraction.ToString("D6", CultureInfo.InvariantCulture).TrimEnd('0');
    }
}
