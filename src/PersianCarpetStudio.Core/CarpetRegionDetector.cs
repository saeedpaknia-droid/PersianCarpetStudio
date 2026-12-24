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
        return SuggestGrid(document.Grid);
    }

    /// <summary>
    /// Creates region proposals directly from a knot grid. This overload is useful for
    /// inspection and analysis tools that do not need project metadata or a palette object.
    /// </summary>
    public static IReadOnlyList<CarpetRegionSuggestion> SuggestGrid(KnotGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (grid.Width < 12 || grid.Height < 12) return Array.Empty<CarpetRegionSuggestion>();

        // Region heuristics are designed for bounded weaving palettes, not raw
        // photographs with millions of exact RGBA colors. Stop after the first
        // color beyond the cap so both this guard and every sparse histogram remain bounded.
        const int maximumDistinctColors = 512;
        var observedColors = new HashSet<int>();
        for (var y = 0; y < grid.Height && observedColors.Count <= maximumDistinctColors; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            observedColors.Add(grid.GetColorIndex(x, y));
            if (observedColors.Count > maximumDistinctColors) break;
        }
        if (observedColors.Count < 2 || observedColors.Count > maximumDistinctColors)
            return Array.Empty<CarpetRegionSuggestion>();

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
        var topBorderContrast = BandContrast(grid, 0, 0, grid.Width, borderY,
            borderX, borderY, grid.Width - 2 * borderX, borderY);
        var bottomBorderContrast = BandContrast(grid, 0, grid.Height - borderY, grid.Width, borderY,
            borderX, grid.Height - 2 * borderY, grid.Width - 2 * borderX, borderY);
        var leftBorderContrast = BandContrast(grid, 0, 0, borderX, grid.Height,
            borderX, borderY, borderX, grid.Height - 2 * borderY);
        var rightBorderContrast = BandContrast(grid, grid.Width - borderX, 0, borderX, grid.Height,
            grid.Width - 2 * borderX, borderY, borderX, grid.Height - 2 * borderY);
        var cornerSimilarity = AverageCornerSimilarity(grid, cornerWidth, cornerHeight);
        var centerSymmetry = RectangleSymmetry(grid, centerX, centerY, centerWidth, centerHeight);
        var centerContrast = RectangleContrast(grid, centerX, centerY, centerWidth, centerHeight);
        var centerShape = FindForegroundShapeBounds(grid, centerX, centerY, centerWidth, centerHeight);
        var centerShapeCoherence = centerShape?.Coherence ?? 0;
        var centerShapeDensity = centerShape?.Density ?? 0;
        var centerShapeGeometry = centerShape?.Geometry ?? "unclassified";
        var centerShapeRadialPeaks = centerShape?.RadialPeaks ?? 0;

        // Border strips deliberately stop before corner blocks. This makes the proposed
        // semantic regions non-overlapping and safe to activate together in smart resize.
        var horizontalSpan = grid.Width - 2 * cornerWidth;
        var verticalSpan = grid.Height - 2 * cornerHeight;
        if (horizontalSpan > 0)
        {
            Add("Top border candidate", CarpetRegionKind.Border, cornerWidth, 0, horizontalSpan, borderY,
                0.2 + 0.35 * horizontalEdgeSimilarity + 0.45 * topBorderContrast,
                $"Opposite-edge similarity: {horizontalEdgeSimilarity:P0}; contrast against inner band: {topBorderContrast:P0}.");
            Add("Bottom border candidate", CarpetRegionKind.Border, cornerWidth, grid.Height - borderY, horizontalSpan, borderY,
                0.2 + 0.35 * horizontalEdgeSimilarity + 0.45 * bottomBorderContrast,
                $"Opposite-edge similarity: {horizontalEdgeSimilarity:P0}; contrast against inner band: {bottomBorderContrast:P0}.");
        }
        if (verticalSpan > 0)
        {
            Add("Left border candidate", CarpetRegionKind.Border, 0, cornerHeight, borderX, verticalSpan,
                0.2 + 0.35 * verticalEdgeSimilarity + 0.45 * leftBorderContrast,
                $"Opposite-edge similarity: {verticalEdgeSimilarity:P0}; contrast against inner band: {leftBorderContrast:P0}.");
            Add("Right border candidate", CarpetRegionKind.Border, grid.Width - borderX, cornerHeight, borderX, verticalSpan,
                0.2 + 0.35 * verticalEdgeSimilarity + 0.45 * rightBorderContrast,
                $"Opposite-edge similarity: {verticalEdgeSimilarity:P0}; contrast against inner band: {rightBorderContrast:P0}.");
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

        // A plausible medallion should form a coherent foreground motif rather than
        // isolated contrasting knots. This is a shape cue, not semantic image recognition.
        var medallionConfidence = 0.15 + 0.4 * centerSymmetry +
            0.25 * centerContrast + 0.2 * centerShapeCoherence;
        var medallionX = centerX;
        var medallionY = centerY;
        var medallionWidth = centerWidth;
        var medallionHeight = centerHeight;
        if (centerShape is { Coherence: >= 0.55, Density: >= 0.08 } shape &&
            shape.Width >= 3 && shape.Height >= 3)
        {
            // Add a small safety margin so the crop retains the outer motif knots.
            var padding = Math.Max(1, Math.Min(shape.Width, shape.Height) / 20);
            medallionX = Math.Max(centerX, shape.X - padding);
            medallionY = Math.Max(centerY, shape.Y - padding);
            var right = Math.Min(centerX + centerWidth, shape.X + shape.Width + padding);
            var bottom = Math.Min(centerY + centerHeight, shape.Y + shape.Height + padding);
            medallionWidth = right - medallionX;
            medallionHeight = bottom - medallionY;
        }
        Add("Central medallion candidate", CarpetRegionKind.Medallion,
            medallionX, medallionY, medallionWidth, medallionHeight,
            medallionConfidence,
            $"Local symmetry: {centerSymmetry:P0}; field contrast: {centerContrast:P0}; connected motif coherence: {centerShapeCoherence:P0}; motif bounding-box fill: {centerShapeDensity:P0}; shape profile: {centerShapeGeometry}; radial protrusion peaks: {centerShapeRadialPeaks}; bounds refined only when the connected component has sufficient area density.");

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
        var corners = new[]
        {
            (X: 0, Y: 0),
            (X: grid.Width - width, Y: 0),
            (X: 0, Y: grid.Height - height),
            (X: grid.Width - width, Y: grid.Height - height)
        };

        // Compare the actual knot arrangement, not just color counts. Carpet corners
        // may be mirrored, so choose the best of the four reflection alignments.
        double total = 0;
        var pairs = 0;
        for (var i = 0; i < corners.Length; i++)
        for (var j = i + 1; j < corners.Length; j++)
        {
            total += BestReflectedMatch(grid, corners[i], corners[j], width, height);
            pairs++;
        }
        return pairs == 0 ? 1 : total / pairs;
    }

    private static double BestReflectedMatch(
        KnotGrid grid, (int X, int Y) first, (int X, int Y) second, int width, int height)
    {
        long bestMatches = 0;
        var total = (long)width * height;
        for (var flipY = 0; flipY <= 1; flipY++)
        for (var flipX = 0; flipX <= 1; flipX++)
        {
            long matches = 0;
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var otherX = flipX == 0 ? x : width - 1 - x;
                var otherY = flipY == 0 ? y : height - 1 - y;
                if (grid.GetColorIndex(first.X + x, first.Y + y) ==
                    grid.GetColorIndex(second.X + otherX, second.Y + otherY))
                    matches++;
            }
            bestMatches = Math.Max(bestMatches, matches);
        }
        return total == 0 ? 1 : bestMatches / (double)total;
    }

    private static double HistogramSimilarity(KnotGrid grid,
        int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh) =>
        Cosine(Histogram(grid, ax, ay, aw, ah), Histogram(grid, bx, by, bw, bh));

    private static double BandContrast(KnotGrid grid,
        int edgeX, int edgeY, int edgeWidth, int edgeHeight,
        int innerX, int innerY, int innerWidth, int innerHeight) =>
        1 - HistogramSimilarity(grid, edgeX, edgeY, edgeWidth, edgeHeight,
            innerX, innerY, innerWidth, innerHeight);

    private static Dictionary<int, double> Histogram(KnotGrid grid, int x, int y, int width, int height)
    {
        // Palette indices are identifiers, not dense array offsets. Source images may
        // contain sparse high indices, so allocate only entries actually present here.
        var bins = new Dictionary<int, double>();
        for (var py = y; py < y + height; py++)
        for (var px = x; px < x + width; px++)
        {
            var color = grid.GetColorIndex(px, py);
            bins[color] = bins.GetValueOrDefault(color) + 1;
        }
        return bins;
    }

    private static double Cosine(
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

    private static double RectangleContrast(KnotGrid grid, int x, int y, int width, int height)
    {
        var center = Histogram(grid, x, y, width, height);
        var ringThickness = Math.Max(1, Math.Min(width, height) / 8);
        var ringLeft = Math.Max(0, x - ringThickness);
        var ringTop = Math.Max(0, y - ringThickness);
        var ringRight = Math.Min(grid.Width, x + width + ringThickness);
        var ringBottom = Math.Min(grid.Height, y + height + ringThickness);

        // Compare the candidate center with its immediate surrounding field, not
        // with the entire carpet (whose borders/corners can distort the score).
        var surrounding = new Dictionary<int, double>();
        for (var py = ringTop; py < ringBottom; py++)
        for (var px = ringLeft; px < ringRight; px++)
        {
            if (px >= x && px < x + width && py >= y && py < y + height) continue;
            var color = grid.GetColorIndex(px, py);
            surrounding[color] = surrounding.GetValueOrDefault(color) + 1;
        }

        // Histogram distance is a local separation cue, not semantic shape recognition.
        return 1 - Cosine(center, surrounding);
    }

    private static (int X, int Y, int Width, int Height, double Coherence, double Density, string Geometry, int RadialPeaks)? FindForegroundShapeBounds(
        KnotGrid grid, int x, int y, int width, int height)
    {
        // Use the most common color in a narrow ring as a background estimate.
        var ring = new Dictionary<int, int>();
        var ringThickness = Math.Max(1, Math.Min(width, height) / 8);
        var left = Math.Max(0, x - ringThickness);
        var top = Math.Max(0, y - ringThickness);
        var right = Math.Min(grid.Width, x + width + ringThickness);
        var bottom = Math.Min(grid.Height, y + height + ringThickness);
        for (var py = top; py < bottom; py++)
        for (var px = left; px < right; px++)
        {
            if (px >= x && px < x + width && py >= y && py < y + height) continue;
            var color = grid.GetColorIndex(px, py);
            ring[color] = ring.GetValueOrDefault(color) + 1;
        }
        if (ring.Count == 0) return null;

        var background = ring.OrderByDescending(pair => pair.Value).First().Key;
        var mask = new bool[width * height];
        var foregroundCount = 0;
        for (var py = 0; py < height; py++)
        for (var px = 0; px < width; px++)
        {
            var foreground = grid.GetColorIndex(x + px, y + py) != background;
            mask[py * width + px] = foreground;
            if (foreground) foregroundCount++;
        }
        if (foregroundCount == 0) return null;

        var visited = new bool[mask.Length];
        var queue = new Queue<int>();
        var largest = 0;
        var bestStart = -1;
        var bestCenterX = 0d;
        var bestCenterY = 0d;
        var bestLeft = 0;
        var bestTop = 0;
        var bestRight = 0;
        var bestBottom = 0;
        for (var start = 0; start < mask.Length; start++)
        {
            if (!mask[start] || visited[start]) continue;
            visited[start] = true;
            queue.Enqueue(start);
            var component = 0;
            long sumX = 0;
            long sumY = 0;
            var minX = width;
            var minY = height;
            var maxX = -1;
            var maxY = -1;
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var cx = current % width;
                var cy = current / width;
                component++;
                sumX += cx;
                sumY += cy;
                minX = Math.Min(minX, cx);
                minY = Math.Min(minY, cy);
                maxX = Math.Max(maxX, cx);
                maxY = Math.Max(maxY, cy);
                // Carpet motifs frequently connect diagonally at knot corners.
                // Eight-neighbour connectivity keeps a diagonal stroke or lattice
                // from being fragmented into many one-knot components.
                for (var offsetY = -1; offsetY <= 1; offsetY++)
                for (var offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (offsetX == 0 && offsetY == 0) continue;
                    Visit(cx + offsetX, cy + offsetY);
                }
            }
            if (component <= largest) continue;
            largest = component;
            bestStart = start;
            bestCenterX = sumX / (double)component;
            bestCenterY = sumY / (double)component;
            bestLeft = minX;
            bestTop = minY;
            bestRight = maxX;
            bestBottom = maxY;
        }
        if (largest == 0 || bestStart < 0) return null;
        var boundsWidth = bestRight - bestLeft + 1;
        var boundsHeight = bestBottom - bestTop + 1;
        var boundsArea = (long)boundsWidth * boundsHeight;
        var density = boundsArea == 0 ? 0 : largest / (double)boundsArea;
        var aspectRatio = Math.Max(boundsWidth, boundsHeight) /
                          (double)Math.Max(1, Math.Min(boundsWidth, boundsHeight));
        var geometry = aspectRatio >= 1.45 ? "elongated" :
            aspectRatio <= 1.15 ? "near-square" : "oval-or-diamond";

        // A second flood fill computes the radial descriptor from the chosen component
        // using only a fixed-size histogram. No per-knot coordinate list is retained.
        Array.Clear(visited, 0, visited.Length);
        queue.Clear();
        var radialPeaks = CountRadialProtrusionPeaks(
            mask, visited, queue, width, height, bestStart, bestCenterX, bestCenterY);
        return (x + bestLeft, y + bestTop, boundsWidth,
            boundsHeight, largest / (double)foregroundCount, density, geometry, radialPeaks);

        void Visit(int px, int py)
        {
            if (px < 0 || px >= width || py < 0 || py >= height) return;
            var index = py * width + px;
            if (!mask[index] || visited[index]) return;
            visited[index] = true;
            queue.Enqueue(index);
        }
    }

    // Counts broad radial protrusions in a connected silhouette. This is a geometric
    // descriptor only: it does not identify a motif as a medallion or determine its meaning.
    private static int CountRadialProtrusionPeaks(
        bool[] mask,
        bool[] visited,
        Queue<int> queue,
        int width,
        int height,
        int start,
        double centerX,
        double centerY)
    {
        const int binCount = 36;
        var radial = new double[binCount];
        long pointCount = 0;
        visited[start] = true;
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var cx = current % width;
            var cy = current / width;
            pointCount++;

            var dx = cx - centerX;
            var dy = cy - centerY;
            var angle = Math.Atan2(dy, dx);
            if (angle < 0) angle += 2 * Math.PI;
            var bin = Math.Min(binCount - 1, (int)(angle / (2 * Math.PI) * binCount));
            radial[bin] = Math.Max(radial[bin], Math.Sqrt(dx * dx + dy * dy));

            for (var offsetY = -1; offsetY <= 1; offsetY++)
            for (var offsetX = -1; offsetX <= 1; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0) continue;
                var px = cx + offsetX;
                var py = cy + offsetY;
                if (px < 0 || px >= width || py < 0 || py >= height) continue;
                var index = py * width + px;
                if (!mask[index] || visited[index]) continue;
                visited[index] = true;
                queue.Enqueue(index);
            }
        }

        if (pointCount < 8) return 0;
        var smoothed = new double[binCount];
        for (var i = 0; i < binCount; i++)
            smoothed[i] = (radial[(i + binCount - 1) % binCount] + radial[i] +
                           radial[(i + 1) % binCount]) / 3.0;
        var mean = smoothed.Average();
        if (mean <= 0) return 0;
        var peaks = 0;
        for (var i = 0; i < binCount; i++)
        {
            var previous = smoothed[(i + binCount - 1) % binCount];
            var next = smoothed[(i + 1) % binCount];
            if (smoothed[i] > previous && smoothed[i] >= next && smoothed[i] >= mean * 1.12)
                peaks++;
        }
        return peaks;
    }

    private static double RectangleSymmetry(KnotGrid grid, int x, int y, int width, int height)
    {
        long matches = 0, pairs = 0;

        // Bilateral symmetry is common in carpet medallions.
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

        // Also measure 180-degree rotational symmetry. This helps recognize
        // medallions whose dominant structure is rotational rather than bilateral.
        for (var py = 0; py < height; py++)
        for (var px = 0; px < width; px++)
        {
            var oppositeX = width - 1 - px;
            var oppositeY = height - 1 - py;
            if (py * width + px >= oppositeY * width + oppositeX) continue;
            pairs++;
            if (grid.GetColorIndex(x + px, y + py) ==
                grid.GetColorIndex(x + oppositeX, y + oppositeY)) matches++;
        }

        return pairs == 0 ? 1 : matches / (double)pairs;
    }
}
