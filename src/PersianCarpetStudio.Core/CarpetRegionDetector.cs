namespace PersianCarpetStudio.Core;

/// <summary>A geometry proposal inferred from palette symmetry and edge color distributions.</summary>
public sealed record CarpetRegionSuggestion(CarpetRegion Region, double Confidence, string Evidence);

/// <summary>
/// Conservative, deterministic region proposals. This is a heuristic assistant, not a trained AI model;
/// suggestions must be visually reviewed before relying on them for resizing or production maps.
/// Proposed rectangles are kept separate so accepting all suggestions does not create resize conflicts.
/// </summary>
public static class CarpetRegionDetector
{
    public static IReadOnlyList<CarpetRegionSuggestion> Suggest(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var grid = document.Grid;
        if (grid.Width < 12 || grid.Height < 12) return Array.Empty<CarpetRegionSuggestion>();

        var observedColors = new HashSet<int>();
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            observedColors.Add(grid.GetColorIndex(x, y));
            if (observedColors.Count > 1) break;
        }
        if (observedColors.Count < 2) return Array.Empty<CarpetRegionSuggestion>();

        var borderX = Math.Max(1, grid.Width / 20);
        var borderY = Math.Max(1, grid.Height / 20);
        var cornerWidth = Math.Max(2, grid.Width / 5);
        var cornerHeight = Math.Max(2, grid.Height / 5);
        var centerWidth = Math.Max(2, grid.Width * 2 / 5);
        var centerHeight = Math.Max(2, grid.Height * 2 / 5);
        var centerX = (grid.Width - centerWidth) / 2;
        var centerY = (grid.Height - centerHeight) / 2;

        var suggestions = new List<CarpetRegionSuggestion>();
        var horizontalEdgeSimilarity = HistogramSimilarity(grid, 0, 0, grid.Width, borderY,
            0, grid.Height - borderY, grid.Width, borderY);
        var verticalEdgeSimilarity = HistogramSimilarity(grid, 0, 0, borderX, grid.Height,
            grid.Width - borderX, 0, borderX, grid.Height);
        var cornerSimilarity = AverageCornerSimilarity(grid, cornerWidth, cornerHeight);
        var centerSymmetry = RectangleSymmetry(grid, centerX, centerY, centerWidth, centerHeight);

        // Border strips deliberately stop before corner blocks. This makes the proposed
        // semantic regions non-overlapping and safe to activate together in smart resize.
        var horizontalSpan = grid.Width - 2 * cornerWidth;
        var verticalSpan = grid.Height - 2 * cornerHeight;
        if (horizontalSpan > 0)
        {
            Add("Top border candidate", CarpetRegionKind.Border, cornerWidth, 0, horizontalSpan, borderY,
                0.25 + 0.7 * horizontalEdgeSimilarity,
                $"Opposite horizontal edge color-distribution similarity: {horizontalEdgeSimilarity:P0}.");
            Add("Bottom border candidate", CarpetRegionKind.Border, cornerWidth, grid.Height - borderY, horizontalSpan, borderY,
                0.25 + 0.7 * horizontalEdgeSimilarity,
                $"Opposite horizontal edge color-distribution similarity: {horizontalEdgeSimilarity:P0}.");
        }
        if (verticalSpan > 0)
        {
            Add("Left border candidate", CarpetRegionKind.Border, 0, cornerHeight, borderX, verticalSpan,
                0.25 + 0.7 * verticalEdgeSimilarity,
                $"Opposite vertical edge color-distribution similarity: {verticalEdgeSimilarity:P0}.");
            Add("Right border candidate", CarpetRegionKind.Border, grid.Width - borderX, cornerHeight, borderX, verticalSpan,
                0.25 + 0.7 * verticalEdgeSimilarity,
                $"Opposite vertical edge color-distribution similarity: {verticalEdgeSimilarity:P0}.");
        }

        Add("Top-left corner candidate", CarpetRegionKind.Corner, 0, 0, cornerWidth, cornerHeight,
            0.2 + 0.75 * cornerSimilarity, $"Four-corner palette similarity: {cornerSimilarity:P0}.");
        Add("Top-right corner candidate", CarpetRegionKind.Corner, grid.Width - cornerWidth, 0, cornerWidth, cornerHeight,
            0.2 + 0.75 * cornerSimilarity, $"Four-corner palette similarity: {cornerSimilarity:P0}.");
        Add("Bottom-left corner candidate", CarpetRegionKind.Corner, 0, grid.Height - cornerHeight, cornerWidth, cornerHeight,
            0.2 + 0.75 * cornerSimilarity, $"Four-corner palette similarity: {cornerSimilarity:P0}.");
        Add("Bottom-right corner candidate", CarpetRegionKind.Corner, grid.Width - cornerWidth, grid.Height - cornerHeight,
            cornerWidth, cornerHeight, 0.2 + 0.75 * cornerSimilarity,
            $"Four-corner palette similarity: {cornerSimilarity:P0}.");

        Add("Central medallion candidate", CarpetRegionKind.Medallion, centerX, centerY, centerWidth, centerHeight,
            0.2 + 0.75 * centerSymmetry,
            $"Local horizontal/vertical symmetry: {centerSymmetry:P0}.");

        return suggestions.OrderByDescending(item => item.Confidence).ToArray();

        void Add(string name, CarpetRegionKind kind, int x, int y, int width, int height,
            double confidence, string evidence)
        {
            var region = new CarpetRegion(name, kind, x, y, width, height,
                kind == CarpetRegionKind.Border ? RegionResizePolicy.RepeatAlongLongAxis :
                kind == CarpetRegionKind.Corner ? RegionResizePolicy.FitToBounds :
                RegionResizePolicy.PreserveAspect);
            region.ValidateAgainst(grid);
            suggestions.Add(new CarpetRegionSuggestion(region, Math.Clamp(confidence, 0, 1), evidence));
        }
    }

    private static double AverageCornerSimilarity(KnotGrid grid, int width, int height)
    {
        var topLeft = Histogram(grid, 0, 0, width, height);
        var topRight = Histogram(grid, grid.Width - width, 0, width, height);
        var bottomLeft = Histogram(grid, 0, grid.Height - height, width, height);
        var bottomRight = Histogram(grid, grid.Width - width, grid.Height - height, width, height);
        return (Cosine(topLeft, topRight) + Cosine(topLeft, bottomLeft) +
                Cosine(topLeft, bottomRight) + Cosine(topRight, bottomLeft) +
                Cosine(topRight, bottomRight) + Cosine(bottomLeft, bottomRight)) / 6d;
    }

    private static double HistogramSimilarity(KnotGrid grid,
        int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh) =>
        Cosine(Histogram(grid, ax, ay, aw, ah), Histogram(grid, bx, by, bw, bh));

    private static double[] Histogram(KnotGrid grid, int x, int y, int width, int height)
    {
        var maxColor = 0;
        for (var py = y; py < y + height; py++)
        for (var px = x; px < x + width; px++)
            maxColor = Math.Max(maxColor, grid.GetColorIndex(px, py));
        var bins = new double[maxColor + 1];
        for (var py = y; py < y + height; py++)
        for (var px = x; px < x + width; px++)
            bins[grid.GetColorIndex(px, py)]++;
        return bins;
    }

    private static double Cosine(double[] left, double[] right)
    {
        var length = Math.Max(left.Length, right.Length);
        double dot = 0, leftNorm = 0, rightNorm = 0;
        for (var i = 0; i < length; i++)
        {
            var a = i < left.Length ? left[i] : 0;
            var b = i < right.Length ? right[i] : 0;
            dot += a * b;
            leftNorm += a * a;
            rightNorm += b * b;
        }
        if (leftNorm == 0 || rightNorm == 0) return 1;
        return Math.Clamp(dot / Math.Sqrt(leftNorm * rightNorm), 0, 1);
    }

    private static double RectangleSymmetry(KnotGrid grid, int x, int y, int width, int height)
    {
        long matches = 0, pairs = 0;
        for (var py = 0; py < height; py++)
        for (var px = 0; px < width / 2; px++)
        {
            pairs++;
            if (grid.GetColorIndex(x + px, y + py) == grid.GetColorIndex(x + width - 1 - px, y + py)) matches++;
        }
        for (var py = 0; py < height / 2; py++)
        for (var px = 0; px < width; px++)
        {
            pairs++;
            if (grid.GetColorIndex(x + px, y + py) == grid.GetColorIndex(x + px, y + height - 1 - py)) matches++;
        }
        return pairs == 0 ? 1 : matches / (double)pairs;
    }
}
