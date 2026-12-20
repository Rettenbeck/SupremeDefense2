// SPDX-License-Identifier: Apache-2.0
namespace SD2.Core.Numerics;

/// <summary>Two fixed-point world coordinates, not screen pixels.</summary>
public readonly record struct Vec2(Fixed6 X, Fixed6 Y)
{
    public static Vec2 Zero => default;
    public static Vec2 operator +(Vec2 left, Vec2 right) => new(left.X + right.X, left.Y + right.Y);
    public static Vec2 operator -(Vec2 left, Vec2 right) => new(left.X - right.X, left.Y - right.Y);
    public static Vec2 operator *(Vec2 value, Fixed6 factor) => new(value.X * factor, value.Y * factor);

    /// <summary>Squared distance in raw units squared, not Fixed6. No sqrt,
    /// no premature division. Outside the supported geometry envelope throws.</summary>
    public static Int128 SquaredDistanceRaw(Vec2 left, Vec2 right)
    {
        Int128 dx = (Int128)left.X.Raw - right.X.Raw;
        Int128 dy = (Int128)left.Y.Raw - right.Y.Raw;
        return checked(dx * dx + dy * dy);
    }
}
