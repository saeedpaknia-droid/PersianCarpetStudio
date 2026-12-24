namespace PersianCarpetStudio.Core;

/// <summary>Estimated knot thickness of each side of a rectangular carpet frame.</summary>
public sealed record CarpetFrameSideThickness(int Top, int Bottom, int Left, int Right);

/// <summary>
/// Measures frame depth independently on each side by comparing the colour distribution
/// of successive knot rows or columns. No knot values or palette indices are modified.
/// </summary>
public static class CarpetFrameSideThicknessAnalyzer
{
    /// <summary>
    /// Estimates side thickness beginning at the supplied inset. Corner zones are excluded
    /// so a thick side does not contaminate measurements of its adjacent sides.
    /// </summary>
    public static CarpetFrameSideThickness Analyze(KnotGrid grid, int inset, int maxThickness = 16,
        double similarityThreshold = 0.78)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (inset < 0 || inset * 2 >= Math.Min(grid.Width, grid.Height))
            throw new ArgumentOutOfRangeException(nameof(inset));
        if (maxThickness < 1 || maxThickness > Math.Min(grid.Width, grid.Height) / 2 - inset)
            throw new ArgumentOutOfRangeException(nameof(maxThickness));
        if (similarityThreshold is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(similarityThreshold));

        var trim = maxThickness;
        var horizontalLength = grid.Width - 2 * inset - 2 * trim;
        var verticalLength = grid.Height - 2 * inset - 2 * trim;
        if (horizontalLength < 2 || verticalLength < 2)
            throw new ArgumentException("The grid is too small for the requested side-thickness sampling.", nameof(grid));

        return new CarpetFrameSideThickness(
            MeasureDepth(maxThickness, depth =>
                Histogram(horizontalLength,
                    index => grid.GetColorIndex(inset + trim + index, inset + depth)), similarityThreshold),
            MeasureDepth(maxThickness, depth =>
                Histogram(horizontalLength,
                    index => grid.GetColorIndex(inset + trim + index, grid.Height - inset - 1 - depth)), similarityThreshold),
            MeasureDepth(maxThickness, depth =>
                Histogram(verticalLength,
                    index => grid.GetColorIndex(inset + depth, inset + trim + index)), similarityThreshold),
            MeasureDepth(maxThickness, depth =>
                Histogram(verticalLength,
                    index => grid.GetColorIndex(grid.Width - inset - 1 - depth, inset + trim + index)), similarityThreshold));
    }

    private static int MeasureDepth(int maxThickness, Func<int, Dictionary<int, double>> histogram,
        double threshold)
    {
        var baseline = histogram(0);
        var thickness = 1;
        for (var depth = 1; depth < maxThickness; depth++)
        {
            if (Similarity(baseline, histogram(depth)) < threshold)
                break;
            thickness++;
        }
        return thickness;
    }

    private static Dictionary<int, double> Histogram(int length, Func<int, int> getColor)
    {
        const int maximumDistinctColors = 512;
        var result = new Dictionary<int, double>();
        for (var index = 0; index < length; index++)
        {
            var color = getColor(index);
            if (!result.ContainsKey(color) && result.Count >= maximumDistinctColors)
                throw new InvalidOperationException(
                    "Frame side-thickness analysis supports at most 512 distinct colors per sampled edge. " +
                    "Convert the source image to a bounded weaving palette first.");

            result[color] = result.GetValueOrDefault(color) + 1;
        }
        return result;
    }

    private static double Similarity(
        IReadOnlyDictionary<int, double> left,
        IReadOnlyDictionary<int, double> right)
    {
        double dot = 0, leftNorm = 0, rightNorm = 0;
        foreach (var pair in left)
        {
            leftNorm += pair.Value * pair.Value;
            if (right.TryGetValue(pair.Key, out var rightValue))
                dot += pair.Value * rightValue;
        }
        foreach (var value in right.Values)
            rightNorm += value * value;

        if (leftNorm == 0 || rightNorm == 0) return 1;
        return Math.Clamp(dot / Math.Sqrt(leftNorm * rightNorm), 0, 1);
    }
}
