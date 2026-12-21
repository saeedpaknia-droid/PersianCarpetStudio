namespace PersianCarpetStudio.Core;

/// <summary>
/// An inclusive, axis-aligned selection of knots within a carpet grid.
/// Coordinates use the grid's top-left origin.
/// </summary>
public sealed class KnotSelection
{
    private KnotSelection(int left, int top, int right, int bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    public int Left { get; }
    public int Top { get; }
    public int Right { get; }
    public int Bottom { get; }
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
            Math.Max(startY, endY));
    }

    public bool Contains(int x, int y) =>
        x >= Left && x <= Right && y >= Top && y <= Bottom;

    private static void ValidatePoint(KnotGrid grid, int x, int y, string parameterName)
    {
        if ((uint)x >= (uint)grid.Width) throw new ArgumentOutOfRangeException(parameterName);
        if ((uint)y >= (uint)grid.Height) throw new ArgumentOutOfRangeException(parameterName);
    }
}
