namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetMotifCornerRotation
{
    Degrees0 = 0,
    Degrees90 = 1,
    Degrees180 = 2,
    Degrees270 = 3
}

[Flags]
public enum CarpetMotifCorners
{
    None = 0,
    TopLeft = 1,
    TopRight = 2,
    BottomRight = 4,
    BottomLeft = 8,
    All = TopLeft | TopRight | BottomRight | BottomLeft
}

/// <summary>Controls corner placement. Rotation is clockwise in quarter turns.</summary>
public sealed record CarpetMotifCornerOptions(
    CarpetMotifCorners Corners,
    int RotationQuarterTurns = 0,
    bool MirrorHorizontal = false,
    bool MirrorVertical = false);

/// <summary>
/// Places an indexed motif into selected carpet corners. The motif is rotated/mirrored
/// without resampling; opposite corners must leave a non-overlapping interior.
/// </summary>
public static class CarpetMotifCornerPlacer
{
    public static KnotGrid Apply(KnotGrid source, KnotGrid motif, int paletteCount,
        CarpetMotifCornerOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(motif);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if ((options.Corners & ~CarpetMotifCorners.All) != 0 || options.Corners == CarpetMotifCorners.None)
            throw new ArgumentOutOfRangeException(nameof(options), "Select one or more valid corners.");
        if (options.RotationQuarterTurns is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(options), "Rotation must be between zero and three quarter turns.");

        var cells = motif.ToArray();
        if (cells.Any(index => (uint)index >= (uint)paletteCount))
            throw new ArgumentException("Corner motif contains a palette index outside the destination palette.", nameof(motif));

        var rotatedWidth = (options.RotationQuarterTurns & 1) == 0 ? motif.Width : motif.Height;
        var rotatedHeight = (options.RotationQuarterTurns & 1) == 0 ? motif.Height : motif.Width;
        var leftPair = options.Corners.HasFlag(CarpetMotifCorners.TopLeft) ||
                       options.Corners.HasFlag(CarpetMotifCorners.BottomLeft);
        var rightPair = options.Corners.HasFlag(CarpetMotifCorners.TopRight) ||
                        options.Corners.HasFlag(CarpetMotifCorners.BottomRight);
        var topPair = options.Corners.HasFlag(CarpetMotifCorners.TopLeft) ||
                      options.Corners.HasFlag(CarpetMotifCorners.TopRight);
        var bottomPair = options.Corners.HasFlag(CarpetMotifCorners.BottomLeft) ||
                         options.Corners.HasFlag(CarpetMotifCorners.BottomRight);
        if (leftPair && rightPair && (long)rotatedWidth * 2 > source.Width)
            throw new ArgumentException("Opposite corner motifs overlap horizontally.", nameof(motif));
        if (topPair && bottomPair && (long)rotatedHeight * 2 > source.Height)
            throw new ArgumentException("Opposite corner motifs overlap vertically.", nameof(motif));
        if (rotatedWidth > source.Width || rotatedHeight > source.Height)
            throw new ArgumentException("The rotated corner motif does not fit inside the carpet.", nameof(motif));

        var result = new KnotGrid(source.Width, source.Height);
        var original = source.ToArray();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            result.SetColorIndex(x, y, original[y * source.Width + x]);

        foreach (var corner in new[]
        {
            CarpetMotifCorners.TopLeft, CarpetMotifCorners.TopRight,
            CarpetMotifCorners.BottomRight, CarpetMotifCorners.BottomLeft
        })
        {
            if (!options.Corners.HasFlag(corner)) continue;
            var originX = corner is CarpetMotifCorners.TopRight or CarpetMotifCorners.BottomRight
                ? source.Width - rotatedWidth : 0;
            var originY = corner is CarpetMotifCorners.BottomLeft or CarpetMotifCorners.BottomRight
                ? source.Height - rotatedHeight : 0;
            for (var y = 0; y < rotatedHeight; y++)
            for (var x = 0; x < rotatedWidth; x++)
            {
                var (sourceX, sourceY) = InverseTransform(x, y, motif.Width, motif.Height,
                    options.RotationQuarterTurns);
                if (options.MirrorHorizontal) sourceX = motif.Width - 1 - sourceX;
                if (options.MirrorVertical) sourceY = motif.Height - 1 - sourceY;
                result.SetColorIndex(originX + x, originY + y, cells[sourceY * motif.Width + sourceX]);
            }
        }
        return result;
    }

    private static (int X, int Y) InverseTransform(int x, int y, int width, int height, int turns) =>
        turns switch
        {
            0 => (x, y),
            1 => (y, height - 1 - x),
            2 => (width - 1 - x, height - 1 - y),
            3 => (width - 1 - y, x),
            _ => throw new ArgumentOutOfRangeException(nameof(turns))
        };
}
