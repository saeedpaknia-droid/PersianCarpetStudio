namespace PersianCarpetStudio.Core;

/// <summary>Semantic role of a manually identified area in a carpet map.</summary>
/// <remarks>New values are appended to preserve serialized numeric values of existing kinds.</remarks>
public enum CarpetRegionKind { Medallion, Corner, Border, Motif, Custom, Field }

/// <summary>How an area should behave when its destination bounds change.</summary>
public enum RegionResizePolicy { PreserveAspect, FitToBounds, RepeatPattern, Independent, RepeatAlongLongAxis }

/// <summary>
/// Describes a rectangular, knot-aligned carpet region. Coordinates are zero-based;
/// Width and Height are counts of knots, not inclusive end coordinates.
/// </summary>
public sealed record CarpetRegion
{
    public CarpetRegion(string name, CarpetRegionKind kind, int x, int y, int width, int height,
        RegionResizePolicy resizePolicy)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A region name is required.", nameof(name));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (!Enum.IsDefined(resizePolicy)) throw new ArgumentOutOfRangeException(nameof(resizePolicy));
        if (x < 0) throw new ArgumentOutOfRangeException(nameof(x));
        if (y < 0) throw new ArgumentOutOfRangeException(nameof(y));
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
        if ((long)x + width > int.MaxValue || (long)y + height > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(width), "Region bounds exceed supported coordinates.");

        Name = name.Trim();
        Kind = kind;
        X = x;
        Y = y;
        Width = width;
        Height = height;
        ResizePolicy = resizePolicy;
    }

    public string Name { get; }
    public CarpetRegionKind Kind { get; }
    public int X { get; }
    public int Y { get; }
    public int Width { get; }
    public int Height { get; }
    public RegionResizePolicy ResizePolicy { get; }
    public int RightExclusive => X + Width;
    public int BottomExclusive => Y + Height;

    /// <summary>Throws when this region is not fully contained by the supplied knot grid.</summary>
    public void ValidateAgainst(KnotGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (RightExclusive > grid.Width || BottomExclusive > grid.Height)
            throw new ArgumentException("Carpet region must fit completely inside the knot grid.", nameof(grid));
    }

    public bool Intersects(CarpetRegion other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return X < other.RightExclusive && RightExclusive > other.X &&
               Y < other.BottomExclusive && BottomExclusive > other.Y;
    }
}
