namespace PersianCarpetStudio.Core;

/// <summary>
/// An inclusive, axis-aligned selection of knots within a carpet grid.
/// Coordinates use the grid's top-left origin.
/// </summary>
public sealed class KnotSelection
{
    private KnotSelection(int left, int top, int right, int bottom, int sourceGridWidth, int sourceGridHeight)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
        SourceGridWidth = sourceGridWidth;
        SourceGridHeight = sourceGridHeight;
    }

    public int Left { get; }
    public int Top { get; }
    public int Right { get; }
    public int Bottom { get; }
    public int SourceGridWidth { get; }
    public int SourceGridHeight { get; }
    public int Width => checked(Right - Left + 1);
    public int Height => checked(Bottom - Top + 1);
    public long KnotCount => (long)Width * Height;

    /// <summary>Creates a selection from two inclusive grid coordinates.</summary>
    public static KnotSelection FromDrag(KnotGrid grid, int startX, int startY, int endX, int endY)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ValidatePoint(grid, startX, startY, nameof(startX));
        ValidatePoint(grid, endX, endY, nameof(endX));

        return new KnotSelection(
            Math.Min(startX, endX),
            Math.Min(startY, endY),
            Math.Max(startX, endX),
            Math.Max(startY, endY),
            grid.Width,
            grid.Height);
    }

    /// <summary>Copies the selected knots into an independent grid.</summary>
    public KnotGrid CopyFrom(KnotGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ValidateGrid(grid);
        var copy = new KnotGrid(Width, Height);
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
            copy.SetColorIndex(x, y, grid.GetColorIndex(Left + x, Top + y));
        return copy;
    }

    /// <summary>Creates a horizontally or vertically mirrored copy without changing the source map.</summary>
    public KnotGrid MirrorCopy(KnotGrid grid, bool horizontal)
    {
        var source = CopyFrom(grid);
        var result = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var sourceX = horizontal ? source.Width - 1 - x : x;
            var sourceY = horizontal ? y : source.Height - 1 - y;
            result.SetColorIndex(x, y, source.GetColorIndex(sourceX, sourceY));
        }
        return result;
    }

    /// <summary>Creates a clockwise 90, 180, or 270 degree rotated copy without changing the source map.</summary>
    public KnotGrid RotateCopy(KnotGrid grid, int clockwiseDegrees)
    {
        var source = CopyFrom(grid);
        if (clockwiseDegrees is not (90 or 180 or 270))
            throw new ArgumentOutOfRangeException(nameof(clockwiseDegrees), "Rotation must be 90, 180, or 270 degrees clockwise.");

        var resultWidth = clockwiseDegrees == 180 ? source.Width : source.Height;
        var resultHeight = clockwiseDegrees == 180 ? source.Height : source.Width;
        var result = new KnotGrid(resultWidth, resultHeight);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var (destinationX, destinationY) = clockwiseDegrees switch
            {
                90 => (source.Height - 1 - y, x),
                180 => (source.Width - 1 - x, source.Height - 1 - y),
                270 => (y, source.Width - 1 - x),
                _ => throw new InvalidOperationException()
            };
            result.SetColorIndex(destinationX, destinationY, source.GetColorIndex(x, y));
        }
        return result;
    }

    public bool Contains(int x, int y) =>
        x >= Left && x <= Right && y >= Top && y <= Bottom;

    internal void ValidateGrid(KnotGrid grid)
    {
        if (grid.Width != SourceGridWidth || grid.Height != SourceGridHeight)
            throw new ArgumentException("Selection belongs to a different grid size.");
        if (Left < 0 || Top < 0 || Right >= grid.Width || Bottom >= grid.Height)
            throw new ArgumentException("Selection is outside this knot grid.");
    }

    private static void ValidatePoint(KnotGrid grid, int x, int y, string parameterName)
    {
        if ((uint)x >= (uint)grid.Width) throw new ArgumentOutOfRangeException(parameterName);
        if ((uint)y >= (uint)grid.Height) throw new ArgumentOutOfRangeException(parameterName);
    }
}
