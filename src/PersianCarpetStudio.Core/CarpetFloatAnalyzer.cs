namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetFloatDirections
{
    Horizontal = 1,
    Vertical = 2,
    Both = Horizontal | Vertical
}

/// <summary>A continuous run of one palette color that exceeds the allowed float length.</summary>
public sealed record CarpetFloatRun(
    int PaletteIndex,
    CarpetFloatDirections Direction,
    int FixedCoordinate,
    int StartCoordinate,
    int Length)
{
    public int EndExclusive => checked(StartCoordinate + Length);
}

public sealed record CarpetFloatRepairResult(KnotGrid Grid, int ReplacedKnotCount);

/// <summary>Finds overlong same-color runs in the horizontal and/or vertical weaving direction.</summary>
public static class CarpetFloatAnalyzer
{
    public static IReadOnlyList<CarpetFloatRun> Analyze(
        KnotGrid grid,
        int paletteIndex,
        int maximumContinuousKnots,
        CarpetFloatDirections directions = CarpetFloatDirections.Both,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (paletteIndex < 0) throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (maximumContinuousKnots < 1) throw new ArgumentOutOfRangeException(nameof(maximumContinuousKnots));
        if (directions == 0 || (directions & ~CarpetFloatDirections.Both) != 0)
            throw new ArgumentOutOfRangeException(nameof(directions));

        var floats = new List<CarpetFloatRun>();
        if ((directions & CarpetFloatDirections.Horizontal) != 0)
        {
            for (var y = 0; y < grid.Height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ScanLine(
                    grid.Width,
                    x => grid.GetColorIndex(x, y),
                    y,
                    paletteIndex,
                    maximumContinuousKnots,
                    CarpetFloatDirections.Horizontal,
                    floats);
            }
        }

        if ((directions & CarpetFloatDirections.Vertical) != 0)
        {
            for (var x = 0; x < grid.Width; x++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ScanLine(
                    grid.Height,
                    y => grid.GetColorIndex(x, y),
                    x,
                    paletteIndex,
                    maximumContinuousKnots,
                    CarpetFloatDirections.Vertical,
                    floats);
            }
        }

        return floats.AsReadOnly();
    }

    /// <summary>
    /// Replaces only the cells that still match the analyzed color. This makes stale
    /// reports safe to apply after unrelated edits and leaves the source grid untouched.
    /// </summary>
    public static CarpetFloatRepairResult ReplaceWithColor(
        KnotGrid source,
        IReadOnlyList<CarpetFloatRun> floats,
        int replacementPaletteIndex)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(floats);
        if (replacementPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(replacementPaletteIndex));
        if (floats.Any(item => item is null))
            throw new ArgumentException("Float runs cannot contain null entries.", nameof(floats));

        var result = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            result.SetColorIndex(x, y, source.GetColorIndex(x, y));

        var replaced = 0;
        foreach (var run in floats)
        {
            if (run.PaletteIndex < 0 || run.Length <= 0 || run.StartCoordinate < 0 ||
                run.FixedCoordinate < 0 || run.Direction is not (CarpetFloatDirections.Horizontal or CarpetFloatDirections.Vertical))
                throw new ArgumentException("A float run contains invalid coordinates or direction.", nameof(floats));

            var lineLength = run.Direction == CarpetFloatDirections.Horizontal ? source.Width : source.Height;
            var lineCount = run.Direction == CarpetFloatDirections.Horizontal ? source.Height : source.Width;
            if (run.FixedCoordinate >= lineCount || run.EndExclusive > lineLength)
                throw new ArgumentException("A float run lies outside the source knot grid.", nameof(floats));

            for (var offset = run.StartCoordinate; offset < run.EndExclusive; offset++)
            {
                var x = run.Direction == CarpetFloatDirections.Horizontal ? offset : run.FixedCoordinate;
                var y = run.Direction == CarpetFloatDirections.Horizontal ? run.FixedCoordinate : offset;
                if (source.GetColorIndex(x, y) != run.PaletteIndex ||
                    result.GetColorIndex(x, y) == replacementPaletteIndex)
                    continue;
                result.SetColorIndex(x, y, replacementPaletteIndex);
                replaced++;
            }
        }

        return new CarpetFloatRepairResult(result, replaced);
    }

    private static void ScanLine(
        int length,
        Func<int, int> getColor,
        int fixedCoordinate,
        int paletteIndex,
        int maximumContinuousKnots,
        CarpetFloatDirections direction,
        List<CarpetFloatRun> output)
    {
        var offset = 0;
        while (offset < length)
        {
            if (getColor(offset) != paletteIndex)
            {
                offset++;
                continue;
            }

            var start = offset;
            while (offset < length && getColor(offset) == paletteIndex) offset++;
            var runLength = offset - start;
            if (runLength > maximumContinuousKnots)
                output.Add(new CarpetFloatRun(paletteIndex, direction, fixedCoordinate, start, runLength));
        }
    }
}
