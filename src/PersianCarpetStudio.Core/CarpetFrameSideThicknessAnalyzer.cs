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

        var colorCount = GetColorCount(grid);
        return new CarpetFrameSideThickness(
            MeasureDepth(maxThickness, colorCount, depth =>
                Histogram(horizontalLength, colorCount,
                    index => grid.GetColorIndex(inset + trim + index, inset + depth)), similarityThreshold),
            MeasureDepth(maxThickness, colorCount, depth =>
                Histogram(horizontalLength, colorCount,
                    index => grid.GetColorIndex(inset + trim + index, grid.Height - inset - 1 - depth)), similarityThreshold),
            MeasureDepth(maxThickness, colorCount, depth =>
                Histogram(verticalLength, colorCount,
                    index => grid.GetColorIndex(inset + depth, inset + trim + index)), similarityThreshold),
            MeasureDepth(maxThickness, colorCount, depth =>
                Histogram(verticalLength, colorCount,
                    index => grid.GetColorIndex(grid.Width - inset - 1 - depth, inset + trim + index)), similarityThreshold));
    }

    private static int MeasureDepth(int maxThickness, int colorCount, Func<int, double[]> histogram,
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

    private static double[] Histogram(int length, int colorCount, Func<int, int> getColor)
    {
        var result = new double[colorCount];
        for (var index = 0; index < length; index++)
            result[getColor(index)]++;
        return result;
    }

    private static int GetColorCount(KnotGrid grid)
    {
        var maxColor = 0;
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            maxColor = Math.Max(maxColor, grid.GetColorIndex(x, y));
        return maxColor + 1;
    }

    private static double Similarity(double[] left, double[] right)
    {
        double dot = 0, leftNorm = 0, rightNorm = 0;
        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }
        if (leftNorm == 0 || rightNorm == 0) return 1;
        return dot / Math.Sqrt(leftNorm * rightNorm);
    }
}
