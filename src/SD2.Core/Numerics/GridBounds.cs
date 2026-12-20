// SPDX-License-Identifier: Apache-2.0
namespace SD2.Core.Numerics;

public readonly record struct GridCell(int X, int Y);

/// <summary>Checked geometry/index domain, not a map or navigation engine.
/// One world unit per cell, half-open bounds, row-major Int32 indices.
/// No memory is allocated for individual cells.</summary>
public sealed class GridBounds
{
    public GridBounds(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        CellCount = checked(width * height);
        Width = width;
        Height = height;
        _maxX = Fixed6.FromInt64(width);
        _maxY = Fixed6.FromInt64(height);
    }

    private readonly Fixed6 _maxX;
    private readonly Fixed6 _maxY;
    public int Width { get; }
    public int Height { get; }
    public int CellCount { get; }

    public bool Contains(Vec2 point) =>
        point.X >= Fixed6.Zero && point.Y >= Fixed6.Zero && point.X < _maxX && point.Y < _maxY;

    public bool Contains(GridCell cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.X < Width && cell.Y < Height;

    public bool TryWorldToCell(Vec2 point, out GridCell cell)
    {
        if (!Contains(point))
        {
            cell = default;
            return false;
        }
        cell = new GridCell(checked((int)point.X.FloorToInt64()), checked((int)point.Y.FloorToInt64()));
        return true;
    }

    public int ToIndex(GridCell cell)
    {
        if (!Contains(cell))
            throw new ArgumentOutOfRangeException(nameof(cell));
        return checked(cell.Y * Width + cell.X);
    }

    public GridCell FromIndex(int index)
    {
        if (index < 0 || index >= CellCount)
            throw new ArgumentOutOfRangeException(nameof(index));
        return new GridCell(index % Width, index / Width);
    }
}
