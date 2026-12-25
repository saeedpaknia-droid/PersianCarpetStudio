namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetPaperGridDirections
{
    Horizontal = 1,
    Vertical = 2,
    Both = Horizontal | Vertical
}

public sealed record CarpetPointPaperRemovalOptions
{
    public int PaperPaletteIndex { get; init; }
    public double MinimumLineCoverageRatio { get; init; } = 0.65;
    public int MaximumSearchRadius { get; init; } = 4;
    public CarpetPaperGridDirections Directions { get; init; } = CarpetPaperGridDirections.Both;
}

public sealed record CarpetPointPaperRemovalResult(
    KnotGrid Grid,
    int ChangedKnotCount,
    IReadOnlyList<int> DetectedHorizontalRows,
    IReadOnlyList<int> DetectedVerticalColumns);

public sealed record CarpetPaperColorCandidate(
    int PaletteIndex,
    double Score,
    int HorizontalLineCount,
    int VerticalLineCount,
    double MaximumHorizontalCoverage,
    double MaximumVerticalCoverage);

/// <summary>
/// Removes explicitly selected paper-color scan lines after detecting rows/columns
/// with sufficient coverage. Replacements are voted from the nearest unaffected
/// non-paper ring, and the original indexed knot map is never modified.
/// </summary>
public static class CarpetPointPaperRemover
{
    /// <summary>
    /// Ranks palette colors by how strongly they form continuous horizontal/vertical paper-like scan lines.
    /// The caller still confirms the selected color before removal.
    /// </summary>
    public static IReadOnlyList<CarpetPaperColorCandidate> DetectPaperColors(
        KnotGrid source,
        int paletteCount,
        double minimumLineCoverageRatio = 0.65,
        CarpetPaperGridDirections directions = CarpetPaperGridDirections.Both,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if (!double.IsFinite(minimumLineCoverageRatio) || minimumLineCoverageRatio is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(minimumLineCoverageRatio));
        if (directions == 0 || (directions & ~CarpetPaperGridDirections.Both) != 0)
            throw new ArgumentOutOfRangeException(nameof(directions));

        var horizontalCoverage = new List<double>?[paletteCount];
        var verticalCoverage = new List<double>?[paletteCount];

        if ((directions & CarpetPaperGridDirections.Horizontal) != 0)
        {
            for (var y = 0; y < source.Height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var counts = new Dictionary<int, int>();
                for (var x = 0; x < source.Width; x++)
                {
                    var color = source.GetColorIndex(x, y);
                    if ((uint)color >= (uint)paletteCount)
                        throw new ArgumentException("The knot grid contains a color outside the supplied palette count.", nameof(source));
                    counts[color] = counts.GetValueOrDefault(color) + 1;
                }
                foreach (var (color, count) in counts)
                {
                    var coverage = count / (double)source.Width;
                    if (coverage >= minimumLineCoverageRatio)
                        (horizontalCoverage[color] ??= []).Add(coverage);
                }
            }
        }

        if ((directions & CarpetPaperGridDirections.Vertical) != 0)
        {
            for (var x = 0; x < source.Width; x++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var counts = new Dictionary<int, int>();
                for (var y = 0; y < source.Height; y++)
                {
                    var color = source.GetColorIndex(x, y);
                    if ((uint)color >= (uint)paletteCount)
                        throw new ArgumentException("The knot grid contains a color outside the supplied palette count.", nameof(source));
                    counts[color] = counts.GetValueOrDefault(color) + 1;
                }
                foreach (var (color, count) in counts)
                {
                    var coverage = count / (double)source.Height;
                    if (coverage >= minimumLineCoverageRatio)
                        (verticalCoverage[color] ??= []).Add(coverage);
                }
            }
        }

        var candidates = new List<CarpetPaperColorCandidate>();
        for (var paletteIndex = 0; paletteIndex < paletteCount; paletteIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var horizontalRows = horizontalCoverage[paletteIndex] ?? [];
            var verticalColumns = verticalCoverage[paletteIndex] ?? [];
            if (horizontalRows.Count == 0 && verticalColumns.Count == 0) continue;
            var score = horizontalRows.Concat(verticalColumns).Average();
            candidates.Add(new CarpetPaperColorCandidate(
                paletteIndex,
                score,
                horizontalRows.Count,
                verticalColumns.Count,
                horizontalRows.Count == 0 ? 0 : horizontalRows.Max(),
                verticalColumns.Count == 0 ? 0 : verticalColumns.Max()));
        }

        return Array.AsReadOnly(candidates
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => candidate.HorizontalLineCount + candidate.VerticalLineCount)
            .ThenBy(candidate => candidate.PaletteIndex)
            .ToArray());
    }

    public static CarpetPointPaperRemovalResult Remove(
        KnotGrid source,
        CarpetPointPaperRemovalOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if (options.PaperPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(options.PaperPaletteIndex));
        if (!double.IsFinite(options.MinimumLineCoverageRatio) ||
            options.MinimumLineCoverageRatio is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(options.MinimumLineCoverageRatio));
        if (options.MaximumSearchRadius is < 1 or > 32)
            throw new ArgumentOutOfRangeException(nameof(options.MaximumSearchRadius));
        if (options.Directions == 0 || (options.Directions & ~CarpetPaperGridDirections.Both) != 0)
            throw new ArgumentOutOfRangeException(nameof(options.Directions));

        var horizontalRows = new List<int>();
        var verticalColumns = new List<int>();

        if ((options.Directions & CarpetPaperGridDirections.Horizontal) != 0)
        {
            for (var y = 0; y < source.Height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var paperCount = 0;
                for (var x = 0; x < source.Width; x++)
                    if (source.GetColorIndex(x, y) == options.PaperPaletteIndex)
                        paperCount++;
                if (paperCount / (double)source.Width >= options.MinimumLineCoverageRatio)
                    horizontalRows.Add(y);
            }
        }

        if ((options.Directions & CarpetPaperGridDirections.Vertical) != 0)
        {
            for (var x = 0; x < source.Width; x++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var paperCount = 0;
                for (var y = 0; y < source.Height; y++)
                    if (source.GetColorIndex(x, y) == options.PaperPaletteIndex)
                        paperCount++;
                if (paperCount / (double)source.Height >= options.MinimumLineCoverageRatio)
                    verticalColumns.Add(x);
            }
        }

        var rows = horizontalRows.ToHashSet();
        var columns = verticalColumns.ToHashSet();
        var marked = new bool[checked(source.Width * source.Height)];
        var markedIndices = new List<int>();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            if ((rows.Contains(y) || columns.Contains(x)) &&
                source.GetColorIndex(x, y) == options.PaperPaletteIndex)
            {
                var index = y * source.Width + x;
                marked[index] = true;
                markedIndices.Add(index);
            }
        }

        var output = Clone(source);
        var changed = 0;
        foreach (var index in markedIndices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var x = index % source.Width;
            var y = index / source.Width;
            if (!TryFindReplacement(source, marked, x, y,
                    options.PaperPaletteIndex, options.MaximumSearchRadius, out var replacement))
                continue;
            output.SetColorIndex(x, y, replacement);
            changed++;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetPointPaperRemovalResult(
            output,
            changed,
            horizontalRows.AsReadOnly(),
            verticalColumns.AsReadOnly());
    }

    private static bool TryFindReplacement(
        KnotGrid source,
        bool[] marked,
        int x,
        int y,
        int paperColor,
        int maximumRadius,
        out int replacement)
    {
        for (var radius = 1; radius <= maximumRadius; radius++)
        {
            var counts = new Dictionary<int, int>();
            for (var dy = -radius; dy <= radius; dy++)
            for (var dx = -radius; dx <= radius; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius) continue;
                var nx = x + dx;
                var ny = y + dy;
                if ((uint)nx >= (uint)source.Width || (uint)ny >= (uint)source.Height) continue;
                var index = ny * source.Width + nx;
                if (marked[index]) continue;
                var color = source.GetColorIndex(nx, ny);
                if (color == paperColor) continue;
                counts[color] = counts.GetValueOrDefault(color) + 1;
            }

            if (counts.Count == 0) continue;
            replacement = counts.OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key).First().Key;
            return true;
        }

        replacement = paperColor;
        return false;
    }

    private static KnotGrid Clone(KnotGrid source)
    {
        var clone = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            clone.SetColorIndex(x, y, source.GetColorIndex(x, y));
        return clone;
    }
}
