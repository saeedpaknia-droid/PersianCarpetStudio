namespace PersianCarpetStudio.Core;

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
    /// <summary>Agreement of horizontal color-boundary patterns between adjacent rows.</summary>
    public double ReferenceHorizontalSeamContinuityPercent { get; init; }
    public double CandidateHorizontalSeamContinuityPercent { get; init; }
    /// <summary>Agreement of vertical color-boundary patterns between adjacent columns.</summary>
    public double ReferenceVerticalSeamContinuityPercent { get; init; }
    public double CandidateVerticalSeamContinuityPercent { get; init; }
}

/// <summary>
/// Evaluates indexed knot maps using exact agreement, border agreement, transition counts,
/// and local continuity of motif boundaries across neighboring rows and columns.
/// </summary>
public static class CarpetResizeQualityAnalyzer
{
    public static CarpetResizeQualityReport Analyze(KnotGrid reference, KnotGrid candidate, int borderThickness = 1)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(candidate);
        if (reference.Width != candidate.Width || reference.Height != candidate.Height)
            throw new ArgumentException("Knot maps must have identical dimensions for quality analysis.", nameof(candidate));
        if (borderThickness <= 0) throw new ArgumentOutOfRangeException(nameof(borderThickness));
        borderThickness = Math.Min(borderThickness, Math.Max(reference.Width, reference.Height));

        long total = (long)reference.Width * reference.Height;
        long exact = 0;
        long borderTotal = 0;
        long borderExact = 0;
        var referenceColors = new HashSet<int>();
        var candidateColors = new HashSet<int>();

        for (var y = 0; y < reference.Height; y++)
        for (var x = 0; x < reference.Width; x++)
        {
            var a = reference.GetColorIndex(x, y);
            var b = candidate.GetColorIndex(x, y);
            referenceColors.Add(a);
            candidateColors.Add(b);
            if (a == b) exact++;
            if (x < borderThickness || y < borderThickness ||
                x >= reference.Width - borderThickness || y >= reference.Height - borderThickness)
            {
                borderTotal++;
                if (a == b) borderExact++;
            }
        }

        var referenceHorizontal = CountHorizontalTransitions(reference);
        var candidateHorizontal = CountHorizontalTransitions(candidate);
        var referenceVertical = CountVerticalTransitions(reference);
        var candidateVertical = CountVerticalTransitions(candidate);

        return new CarpetResizeQualityReport(
            total == 0 ? 100d : exact * 100d / total,
            borderTotal == 0 ? 100d : borderExact * 100d / borderTotal,
            referenceHorizontal,
            candidateHorizontal,
            referenceVertical,
            candidateVertical,
            Math.Abs(referenceHorizontal - candidateHorizontal),
            Math.Abs(referenceVertical - candidateVertical),
            referenceColors.Count,
            candidateColors.Count)
        {
            ReferenceHorizontalSeamContinuityPercent = MeasureHorizontalSeamContinuity(reference),
            CandidateHorizontalSeamContinuityPercent = MeasureHorizontalSeamContinuity(candidate),
            ReferenceVerticalSeamContinuityPercent = MeasureVerticalSeamContinuity(reference),
            CandidateVerticalSeamContinuityPercent = MeasureVerticalSeamContinuity(candidate)
        };
    }

    private static long CountHorizontalTransitions(KnotGrid grid)
    {
        long count = 0;
        for (var y = 0; y < grid.Height; y++)
        for (var x = 1; x < grid.Width; x++)
            if (grid.GetColorIndex(x, y) != grid.GetColorIndex(x - 1, y)) count++;
        return count;
    }

    private static long CountVerticalTransitions(KnotGrid grid)
    {
        long count = 0;
        for (var y = 1; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            if (grid.GetColorIndex(x, y) != grid.GetColorIndex(x, y - 1)) count++;
        return count;
    }

    private static double MeasureHorizontalSeamContinuity(KnotGrid grid)
    {
        long matches = 0;
        long comparisons = 0;
        for (var y = 1; y < grid.Height; y++)
        for (var x = 1; x < grid.Width; x++)
        {
            var aboveHasBoundary = grid.GetColorIndex(x, y - 1) != grid.GetColorIndex(x - 1, y - 1);
            var belowHasBoundary = grid.GetColorIndex(x, y) != grid.GetColorIndex(x - 1, y);
            if (aboveHasBoundary == belowHasBoundary) matches++;
            comparisons++;
        }
        return comparisons == 0 ? 100d : matches * 100d / comparisons;
    }

    private static double MeasureVerticalSeamContinuity(KnotGrid grid)
    {
        long matches = 0;
        long comparisons = 0;
        for (var x = 1; x < grid.Width; x++)
        for (var y = 1; y < grid.Height; y++)
        {
            var leftHasBoundary = grid.GetColorIndex(x - 1, y) != grid.GetColorIndex(x - 1, y - 1);
            var rightHasBoundary = grid.GetColorIndex(x, y) != grid.GetColorIndex(x, y - 1);
            if (leftHasBoundary == rightHasBoundary) matches++;
            comparisons++;
        }
        return comparisons == 0 ? 100d : matches * 100d / comparisons;
    }
}
