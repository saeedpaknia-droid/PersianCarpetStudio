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

public enum CarpetFloatRepairStrategy
{
    ExplicitColor,
    NeighborMajority,
    NearestPerpendicularBoundary
}

public sealed record CarpetFloatRepairOptions
{
    public CarpetFloatRepairStrategy Strategy { get; init; } = CarpetFloatRepairStrategy.ExplicitColor;
    public int? ReplacementPaletteIndex { get; init; }
    public bool IncludeDiagonalNeighbors { get; init; } = true;
}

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

    /// <summary>
    /// Repairs analyzed runs with an explicit replacement, a snapshot-based neighboring-color majority,
    /// or the nearest non-float color perpendicular to the run direction.
    /// </summary>
    public static CarpetFloatRepairResult Repair(
        KnotGrid source,
        IReadOnlyList<CarpetFloatRun> floats,
        CarpetFloatRepairOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(floats);
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.Strategy))
            throw new ArgumentOutOfRangeException(nameof(options.Strategy));
        if (options.ReplacementPaletteIndex is < 0)
            throw new ArgumentOutOfRangeException(nameof(options.ReplacementPaletteIndex));
        if (options.Strategy == CarpetFloatRepairStrategy.ExplicitColor &&
            options.ReplacementPaletteIndex is null)
            throw new ArgumentException("Explicit-color repair requires a replacement palette index.", nameof(options));
        if (floats.Any(item => item is null))
            throw new ArgumentException("Float runs cannot contain null entries.", nameof(floats));

        var affected = new HashSet<int>();
        var runByCell = new Dictionary<int, CarpetFloatRun>();
        foreach (var run in floats)
        {
            ValidateRun(source, run);
            for (var offset = run.StartCoordinate; offset < run.EndExclusive; offset++)
            {
                var x = run.Direction == CarpetFloatDirections.Horizontal ? offset : run.FixedCoordinate;
                var y = run.Direction == CarpetFloatDirections.Horizontal ? run.FixedCoordinate : offset;
                if (source.GetColorIndex(x, y) != run.PaletteIndex) continue;
                var index = checked(y * source.Width + x);
                affected.Add(index);
                runByCell.TryAdd(index, run);
            }
        }

        var result = Clone(source);
        var replacements = new Dictionary<int, int>();
        foreach (var index in affected)
        {
            var x = index % source.Width;
            var y = index / source.Width;
            var run = runByCell[index];
            var replacement = options.Strategy switch
            {
                CarpetFloatRepairStrategy.ExplicitColor => options.ReplacementPaletteIndex!.Value,
                CarpetFloatRepairStrategy.NeighborMajority => FindNeighborMajority(
                    source, affected, x, y, options.IncludeDiagonalNeighbors),
                CarpetFloatRepairStrategy.NearestPerpendicularBoundary => FindNearestPerpendicular(
                    source, affected, run, x, y),
                _ => throw new ArgumentOutOfRangeException(nameof(options.Strategy))
            };
            if (replacement < 0)
                replacement = options.ReplacementPaletteIndex ?? source.GetColorIndex(x, y);
            replacements[index] = replacement;
        }

        var replaced = 0;
        foreach (var pair in replacements)
        {
            var x = pair.Key % source.Width;
            var y = pair.Key / source.Width;
            if (source.GetColorIndex(x, y) == pair.Value) continue;
            result.SetColorIndex(x, y, pair.Value);
            replaced++;
        }
        return new CarpetFloatRepairResult(result, replaced);
    }

    private static int FindNeighborMajority(
        KnotGrid source, IReadOnlySet<int> affected, int x, int y, bool includeDiagonals)
    {
        var counts = new Dictionary<int, int>();
        for (var dy = -1; dy <= 1; dy++)
        for (var dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            if (!includeDiagonals && Math.Abs(dx) + Math.Abs(dy) != 1) continue;
            var nx = x + dx;
            var ny = y + dy;
            if ((uint)nx >= (uint)source.Width || (uint)ny >= (uint)source.Height) continue;
            if (affected.Contains(ny * source.Width + nx)) continue;
            var color = source.GetColorIndex(nx, ny);
            counts[color] = counts.GetValueOrDefault(color) + 1;
        }
        return counts.Count == 0 ? -1 : counts.OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key).First().Key;
    }

    private static int FindNearestPerpendicular(
        KnotGrid source, IReadOnlySet<int> affected, CarpetFloatRun run, int x, int y)
    {
        var candidates = new List<(int Distance, int Color)>();
        if (run.Direction == CarpetFloatDirections.Horizontal)
        {
            for (var distance = 1; distance < source.Height; distance++)
            {
                Add(x, y - distance, distance);
                Add(x, y + distance, distance);
                if (candidates.Count > 0 && candidates.Min(item => item.Distance) < distance) break;
            }
        }
        else
        {
            for (var distance = 1; distance < source.Width; distance++)
            {
                Add(x - distance, y, distance);
                Add(x + distance, y, distance);
                if (candidates.Count > 0 && candidates.Min(item => item.Distance) < distance) break;
            }
        }
        return candidates.Count == 0 ? -1 : candidates.OrderBy(item => item.Distance)
            .ThenBy(item => item.Color).First().Color;

        void Add(int nx, int ny, int distance)
        {
            if ((uint)nx >= (uint)source.Width || (uint)ny >= (uint)source.Height) return;
            var index = ny * source.Width + nx;
            if (affected.Contains(index)) return;
            var color = source.GetColorIndex(nx, ny);
            if (color != run.PaletteIndex) candidates.Add((distance, color));
        }
    }

    private static bool Contains(CarpetFloatRun run, int x, int y) =>
        run.Direction == CarpetFloatDirections.Horizontal
            ? run.FixedCoordinate == y && x >= run.StartCoordinate && x < run.EndExclusive
            : run.FixedCoordinate == x && y >= run.StartCoordinate && y < run.EndExclusive;

    private static void ValidateRun(KnotGrid source, CarpetFloatRun run)
    {
        if (run.PaletteIndex < 0 || run.Length <= 0 || run.StartCoordinate < 0 ||
            run.FixedCoordinate < 0 ||
            run.Direction is not (CarpetFloatDirections.Horizontal or CarpetFloatDirections.Vertical))
            throw new ArgumentException("A float run contains invalid coordinates or direction.", nameof(run));
        var lineLength = run.Direction == CarpetFloatDirections.Horizontal ? source.Width : source.Height;
        var lineCount = run.Direction == CarpetFloatDirections.Horizontal ? source.Height : source.Width;
        if (run.FixedCoordinate >= lineCount || run.EndExclusive > lineLength)
            throw new ArgumentException("A float run lies outside the source knot grid.", nameof(run));
    }

    private static KnotGrid Clone(KnotGrid source)
    {
        var result = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            result.SetColorIndex(x, y, source.GetColorIndex(x, y));
        return result;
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
