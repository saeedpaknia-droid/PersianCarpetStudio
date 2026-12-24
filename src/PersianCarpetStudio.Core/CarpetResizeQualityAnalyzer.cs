namespace PersianCarpetStudio.Core;

/// <summary>Quality metrics for a named semantic area shared by two indexed maps.</summary>
public sealed record CarpetRegionResizeQuality(
    string Name,
    CarpetRegionKind Kind,
    int X,
    int Y,
    int Width,
    int Height,
    double ExactMatchPercent,
    long ReferenceHorizontalTransitions,
    long CandidateHorizontalTransitions,
    long ReferenceVerticalTransitions,
    long CandidateVerticalTransitions)
{
    /// <summary>Absolute difference between horizontal transition counts in this region.</summary>
    public long HorizontalTransitionDifference =>
        Math.Abs(ReferenceHorizontalTransitions - CandidateHorizontalTransitions);

    /// <summary>Absolute difference between vertical transition counts in this region.</summary>
    public long VerticalTransitionDifference =>
        Math.Abs(ReferenceVerticalTransitions - CandidateVerticalTransitions);
}

/// <summary>Structural quality metrics for two equally sized indexed carpet maps.</summary>
public sealed record CarpetResizeQualityReport(
    double ExactMatchPercent,
    double BorderExactMatchPercent,
    long ReferenceHorizontalTransitions,
    long CandidateHorizontalTransitions,
    long ReferenceVerticalTransitions,
    long CandidateVerticalTransitions,
    long HorizontalTransitionDifference,
    long VerticalTransitionDifference,
    int ReferenceUsedColors,
    int CandidateUsedColors)
{
    public double ReferenceHorizontalSeamContinuityPercent { get; init; }
    public double CandidateHorizontalSeamContinuityPercent { get; init; }
    public double ReferenceVerticalSeamContinuityPercent { get; init; }
    public double CandidateVerticalSeamContinuityPercent { get; init; }
    public IReadOnlyList<CarpetRegionResizeQuality> RegionMetrics { get; init; } =
        Array.Empty<CarpetRegionResizeQuality>();
}

/// <summary>
/// Evaluates indexed knot maps using exact agreement, border agreement, transition counts,
/// local motif-boundary continuity, and optional per-region metrics.
/// </summary>
public static class CarpetResizeQualityAnalyzer
{
    public static CarpetResizeQualityReport Analyze(KnotGrid reference, KnotGrid candidate, int borderThickness = 1) =>
        Analyze(reference, candidate, borderThickness, null);

    public static CarpetResizeQualityReport Analyze(
        KnotGrid reference, KnotGrid candidate, int borderThickness,
        IEnumerable<CarpetRegion>? regions)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(candidate);
        if (reference.Width != candidate.Width || reference.Height != candidate.Height)
            throw new ArgumentException("Knot maps must have identical dimensions for quality analysis.", nameof(candidate));
        if (borderThickness <= 0) throw new ArgumentOutOfRangeException(nameof(borderThickness));
        borderThickness = Math.Min(borderThickness, Math.Max(reference.Width, reference.Height));

        long total = (long)reference.Width * reference.Height;
        long exact = 0, borderTotal = 0, borderExact = 0;
        var maximumPaletteIndex = 0;
        for (var y = 0; y < reference.Height; y++)
        for (var x = 0; x < reference.Width; x++)
        {
            var a = reference.GetColorIndex(x, y);
            var b = candidate.GetColorIndex(x, y);
            maximumPaletteIndex = Math.Max(maximumPaletteIndex, Math.Max(a, b));
            if (a == b) exact++;
            if (x < borderThickness || y < borderThickness ||
                x >= reference.Width - borderThickness || y >= reference.Height - borderThickness)
            {
                borderTotal++;
                if (a == b) borderExact++;
            }
        }

        var referenceColorUsage = new PaletteIndexUsage(maximumPaletteIndex);
        var candidateColorUsage = new PaletteIndexUsage(maximumPaletteIndex);
        for (var y = 0; y < reference.Height; y++)
        for (var x = 0; x < reference.Width; x++)
        {
            referenceColorUsage.Add(reference.GetColorIndex(x, y));
            candidateColorUsage.Add(candidate.GetColorIndex(x, y));
        }

        var referenceHorizontal = CountHorizontalTransitions(reference, 0, 0, reference.Width, reference.Height);
        var candidateHorizontal = CountHorizontalTransitions(candidate, 0, 0, candidate.Width, candidate.Height);
        var referenceVertical = CountVerticalTransitions(reference, 0, 0, reference.Width, reference.Height);
        var candidateVertical = CountVerticalTransitions(candidate, 0, 0, candidate.Width, candidate.Height);

        var report = new CarpetResizeQualityReport(
            total == 0 ? 100d : exact * 100d / total,
            borderTotal == 0 ? 100d : borderExact * 100d / borderTotal,
            referenceHorizontal, candidateHorizontal, referenceVertical, candidateVertical,
            Math.Abs(referenceHorizontal - candidateHorizontal),
            Math.Abs(referenceVertical - candidateVertical),
            referenceColorUsage.Count, candidateColorUsage.Count)
        {
            ReferenceHorizontalSeamContinuityPercent = MeasureHorizontalSeamContinuity(reference),
            CandidateHorizontalSeamContinuityPercent = MeasureHorizontalSeamContinuity(candidate),
            ReferenceVerticalSeamContinuityPercent = MeasureVerticalSeamContinuity(reference),
            CandidateVerticalSeamContinuityPercent = MeasureVerticalSeamContinuity(candidate)
        };

        if (regions is null) return report;
        var regionMetrics = new List<CarpetRegionResizeQuality>();
        foreach (var region in regions)
        {
            ArgumentNullException.ThrowIfNull(region);
            region.ValidateAgainst(reference);
            region.ValidateAgainst(candidate);
            long regionTotal = (long)region.Width * region.Height;
            long regionExact = 0;
            for (var y = region.Y; y < region.BottomExclusive; y++)
            for (var x = region.X; x < region.RightExclusive; x++)
                if (reference.GetColorIndex(x, y) == candidate.GetColorIndex(x, y))
                    regionExact++;

            regionMetrics.Add(new CarpetRegionResizeQuality(
                region.Name, region.Kind, region.X, region.Y, region.Width, region.Height,
                regionTotal == 0 ? 100d : regionExact * 100d / regionTotal,
                CountHorizontalTransitions(reference, region.X, region.Y, region.Width, region.Height),
                CountHorizontalTransitions(candidate, region.X, region.Y, region.Width, region.Height),
                CountVerticalTransitions(reference, region.X, region.Y, region.Width, region.Height),
                CountVerticalTransitions(candidate, region.X, region.Y, region.Width, region.Height)));
        }
        return report with { RegionMetrics = regionMetrics.AsReadOnly() };
    }

    private static long CountHorizontalTransitions(KnotGrid grid, int x, int y, int width, int height)
    {
        long count = 0;
        for (var py = y; py < y + height; py++)
        for (var px = x + 1; px < x + width; px++)
            if (grid.GetColorIndex(px, py) != grid.GetColorIndex(px - 1, py)) count++;
        return count;
    }

    private static long CountVerticalTransitions(KnotGrid grid, int x, int y, int width, int height)
    {
        long count = 0;
        for (var py = y + 1; py < y + height; py++)
        for (var px = x; px < x + width; px++)
            if (grid.GetColorIndex(px, py) != grid.GetColorIndex(px, py - 1)) count++;
        return count;
    }

    private static double MeasureHorizontalSeamContinuity(KnotGrid grid)
    {
        long matches = 0, comparisons = 0;
        for (var y = 1; y < grid.Height; y++)
        for (var x = 1; x < grid.Width; x++)
        {
            var above = grid.GetColorIndex(x, y - 1) != grid.GetColorIndex(x - 1, y - 1);
            var below = grid.GetColorIndex(x, y) != grid.GetColorIndex(x - 1, y);
            if (above == below) matches++;
            comparisons++;
        }
        return comparisons == 0 ? 100d : matches * 100d / comparisons;
    }

    private static double MeasureVerticalSeamContinuity(KnotGrid grid)
    {
        long matches = 0, comparisons = 0;
        for (var x = 1; x < grid.Width; x++)
        for (var y = 1; y < grid.Height; y++)
        {
            var left = grid.GetColorIndex(x - 1, y) != grid.GetColorIndex(x - 1, y - 1);
            var right = grid.GetColorIndex(x, y) != grid.GetColorIndex(x, y - 1);
            if (left == right) matches++;
            comparisons++;
        }
        return comparisons == 0 ? 100d : matches * 100d / comparisons;
    }
}
