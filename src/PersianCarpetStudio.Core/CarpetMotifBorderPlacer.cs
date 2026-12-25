namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetMotifBorderSides
{
    None = 0,
    Top = 1,
    Bottom = 2,
    Left = 4,
    Right = 8,
    All = Top | Bottom | Left | Right
}

/// <summary>Controls placement of a repeating indexed motif along selected carpet edges.</summary>
public sealed record CarpetMotifBorderOptions(
    CarpetMotifBorderSides Sides,
    int OffsetKnots = 0,
    bool MirrorAlternateRepeats = false,
    bool PreserveTopBottomCorners = true);

/// <summary>
/// Tiles a saved motif into border strips without resizing its knot geometry.
/// Top/bottom strips use motif width as repeat period; side strips rotate the motif
/// so its height is the repeat period. Top/bottom own the corner cells when requested.
/// </summary>
public static class CarpetMotifBorderPlacer
{
    public static KnotGrid Apply(KnotGrid source, KnotGrid motif, int paletteCount,
        CarpetMotifBorderOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(motif);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if ((options.Sides & ~CarpetMotifBorderSides.All) != 0 || options.Sides == CarpetMotifBorderSides.None)
            throw new ArgumentOutOfRangeException(nameof(options), "Select one or more valid border sides.");
        if (options.OffsetKnots is < 0 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(options), "Border motif offset must be between 0 and 1,000,000 knots.");

        var motifCells = motif.ToArray();
        if (motifCells.Any(index => (uint)index >= (uint)paletteCount))
            throw new ArgumentException("Motif contains a palette index outside the destination palette.", nameof(motif));
        var horizontalSides = options.Sides.HasFlag(CarpetMotifBorderSides.Top) ||
                              options.Sides.HasFlag(CarpetMotifBorderSides.Bottom);
        var verticalSides = options.Sides.HasFlag(CarpetMotifBorderSides.Left) ||
                            options.Sides.HasFlag(CarpetMotifBorderSides.Right);
        var horizontalBands = options.Sides.HasFlag(CarpetMotifBorderSides.Top) &&
                               options.Sides.HasFlag(CarpetMotifBorderSides.Bottom) ? 2 : 1;
        var verticalBands = options.Sides.HasFlag(CarpetMotifBorderSides.Left) &&
                            options.Sides.HasFlag(CarpetMotifBorderSides.Right) ? 2 : 1;
        if (horizontalSides && (long)motif.Height * horizontalBands >= source.Height)
            throw new ArgumentException("Selected top/bottom motif strips must leave at least one interior knot row.", nameof(motif));
        if (verticalSides && (long)motif.Width * verticalBands >= source.Width)
            throw new ArgumentException("Selected left/right motif strips must leave at least one interior knot column.", nameof(motif));

        var result = new KnotGrid(source.Width, source.Height);
        var original = source.ToArray();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            result.SetColorIndex(x, y, original[y * source.Width + x]);

        if (options.Sides.HasFlag(CarpetMotifBorderSides.Top))
            for (var y = 0; y < motif.Height; y++)
            for (var x = 0; x < source.Width; x++)
                result.SetColorIndex(x, y, ReadHorizontal(motifCells, motif.Width, motif.Height, x, y, options));

        if (options.Sides.HasFlag(CarpetMotifBorderSides.Bottom))
            for (var depth = 0; depth < motif.Height; depth++)
            for (var x = 0; x < source.Width; x++)
                result.SetColorIndex(x, source.Height - motif.Height + depth,
                    ReadHorizontal(motifCells, motif.Width, motif.Height, x, motif.Height - 1 - depth, options));

        if (options.Sides.HasFlag(CarpetMotifBorderSides.Left))
            for (var y = 0; y < source.Height; y++)
            for (var depth = 0; depth < motif.Width; depth++)
            {
                if (options.PreserveTopBottomCorners &&
                    ((options.Sides.HasFlag(CarpetMotifBorderSides.Top) && y < motif.Height) ||
                     (options.Sides.HasFlag(CarpetMotifBorderSides.Bottom) && y >= source.Height - motif.Height)))
                    continue;
                result.SetColorIndex(depth, y,
                    ReadVertical(motifCells, motif.Width, motif.Height, y, depth, options, fromLeft: true));
            }

        if (options.Sides.HasFlag(CarpetMotifBorderSides.Right))
            for (var y = 0; y < source.Height; y++)
            for (var depth = 0; depth < motif.Width; depth++)
            {
                if (options.PreserveTopBottomCorners &&
                    ((options.Sides.HasFlag(CarpetMotifBorderSides.Top) && y < motif.Height) ||
                     (options.Sides.HasFlag(CarpetMotifBorderSides.Bottom) && y >= source.Height - motif.Height)))
                    continue;
                result.SetColorIndex(source.Width - motif.Width + depth, y,
                    ReadVertical(motifCells, motif.Width, motif.Height, y, depth, options, fromLeft: false));
            }

        return result;
    }

    private static int ReadHorizontal(int[] cells, int width, int height, int x, int y,
        CarpetMotifBorderOptions options)
    {
        var repeat = x + options.OffsetKnots;
        var tile = repeat / width;
        var localX = repeat % width;
        if (options.MirrorAlternateRepeats && (tile & 1) != 0)
            localX = width - 1 - localX;
        return cells[y * width + localX];
    }

    private static int ReadVertical(int[] cells, int width, int height, int y, int depth,
        CarpetMotifBorderOptions options, bool fromLeft)
    {
        var repeat = y + options.OffsetKnots;
        var tile = repeat / height;
        var localY = repeat % height;
        if (options.MirrorAlternateRepeats && (tile & 1) != 0)
            localY = height - 1 - localY;
        var localX = fromLeft ? width - 1 - depth : depth;
        if (!fromLeft)
            localY = height - 1 - localY;
        return cells[localY * width + localX];
    }
}
