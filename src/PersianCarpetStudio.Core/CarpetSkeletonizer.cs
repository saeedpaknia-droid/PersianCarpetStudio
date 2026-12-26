namespace PersianCarpetStudio.Core;

public sealed record CarpetSkeletonResult(
    KnotGrid SkeletonGrid,
    IReadOnlyList<CarpetVectorPath> CenterlinePaths,
    int SkeletonPixelCount,
    int IterationCount);

/// <summary>
/// Creates a one-pixel medial skeleton from one indexed color using Zhang-Suen
/// thinning, then decomposes the pixel graph into open branches and closed loops.
/// This is a geometric centerline approximation, not a reconstruction of proprietary
/// Booria skeletonization behavior or a machine-specific yarn routing algorithm.
/// </summary>
public static class CarpetSkeletonizer
{
    private readonly record struct PixelEdge(int First, int Second)
    {
        public static PixelEdge Create(int first, int second) =>
            first < second ? new PixelEdge(first, second) : new PixelEdge(second, first);
    }

    private static readonly (int X, int Y)[] Neighbors =
    [
        (0, -1), (1, -1), (1, 0), (1, 1),
        (0, 1), (-1, 1), (-1, 0), (-1, -1)
    ];

    public static CarpetSkeletonResult Create(
        KnotGrid source,
        int foregroundPaletteIndex,
        int backgroundPaletteIndex = 0,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (foregroundPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(foregroundPaletteIndex));
        if (backgroundPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(backgroundPaletteIndex));
        if (foregroundPaletteIndex == backgroundPaletteIndex)
            throw new ArgumentException("Foreground and background palette indices must be different.");

        var width = source.Width;
        var height = source.Height;
        // A one-cell empty border allows edge-touching carpet regions to be thinned
        // exactly like interior regions instead of treating the image frame as a wall.
        var paddedWidth = checked(width + 2);
        var paddedHeight = checked(height + 2);
        var paddedMask = new bool[checked(paddedWidth * paddedHeight)];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            paddedMask[(y + 1) * paddedWidth + x + 1] =
                source.GetColorIndex(x, y) == foregroundPaletteIndex;

        var iterations = Thin(paddedMask, paddedWidth, paddedHeight, cancellationToken);
        var mask = new bool[checked(width * height)];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            mask[y * width + x] = paddedMask[(y + 1) * paddedWidth + x + 1];

        var output = new KnotGrid(width, height, backgroundPaletteIndex);
        var count = 0;
        for (var index = 0; index < mask.Length; index++)
        {
            if (!mask[index]) continue;
            count++;
            output.SetColorIndex(index % width, index / width, foregroundPaletteIndex);
        }

        var paths = TraceCenterlines(mask, width, height, foregroundPaletteIndex, cancellationToken);
        return new CarpetSkeletonResult(output, paths.AsReadOnly(), count, iterations);
    }

    private static int Thin(bool[] mask, int width, int height, CancellationToken cancellationToken)
    {
        if (width < 3 || height < 3) return 0;
        var iteration = 0;
        var changed = true;
        var toRemove = new List<int>();
        Span<bool> p = stackalloc bool[8];

        while (changed)
        {
            cancellationToken.ThrowIfCancellationRequested();
            changed = false;
            for (var step = 0; step < 2; step++)
            {
                toRemove.Clear();
                for (var y = 1; y < height - 1; y++)
                for (var x = 1; x < width - 1; x++)
                {
                    if (!mask[y * width + x]) continue;
                    for (var neighbor = 0; neighbor < Neighbors.Length; neighbor++)
                    {
                        var offset = Neighbors[neighbor];
                        p[neighbor] = mask[(y + offset.Y) * width + x + offset.X];
                    }

                    var foregroundNeighbors = 0;
                    var transitions = 0;
                    for (var neighbor = 0; neighbor < 8; neighbor++)
                    {
                        if (p[neighbor]) foregroundNeighbors++;
                        if (!p[neighbor] && p[(neighbor + 1) & 7]) transitions++;
                    }
                    if (foregroundNeighbors is < 2 or > 6 || transitions != 1) continue;

                    var p2 = p[0];
                    var p4 = p[2];
                    var p6 = p[4];
                    var p8 = p[6];
                    var remove = step == 0
                        ? !(p2 && p4 && p6) && !(p4 && p6 && p8)
                        : !(p2 && p4 && p8) && !(p2 && p6 && p8);
                    if (remove) toRemove.Add(y * width + x);
                }

                if (toRemove.Count == 0) continue;
                foreach (var index in toRemove) mask[index] = false;
                changed = true;
            }
            if (changed) iteration++;
        }

        return iteration;
    }

    private static List<CarpetVectorPath> TraceCenterlines(
        bool[] mask,
        int width,
        int height,
        int paletteIndex,
        CancellationToken cancellationToken)
    {
        var graph = new List<int>?[mask.Length];
        for (var index = 0; index < mask.Length; index++)
        {
            if (!mask[index]) continue;
            var x = index % width;
            var y = index / width;
            var list = new List<int>(8);
            foreach (var offset in Neighbors)
            {
                var nx = x + offset.X;
                var ny = y + offset.Y;
                if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) continue;
                var neighbor = ny * width + nx;
                if (mask[neighbor]) list.Add(neighbor);
            }
            graph[index] = list;
        }

        var visited = new HashSet<PixelEdge>();
        var paths = new List<CarpetVectorPath>();
        for (var start = 0; start < graph.Length; start++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var neighbors = graph[start];
            if (neighbors is null || neighbors.Count == 0 || neighbors.Count == 2) continue;
            foreach (var next in neighbors)
            {
                var edge = PixelEdge.Create(start, next);
                if (visited.Contains(edge)) continue;
                var path = TraceBranch(start, next, graph, visited, cancellationToken);
                AddPath(path, paletteIndex, width, paths);
            }
        }

        // Any still-unvisited edges belong to loops with no branch/end points.
        for (var start = 0; start < graph.Length; start++)
        {
            var neighbors = graph[start];
            if (neighbors is null || neighbors.Count == 0) continue;
            foreach (var next in neighbors)
            {
                if (visited.Contains(PixelEdge.Create(start, next))) continue;
                var path = TraceBranch(start, next, graph, visited, cancellationToken);
                AddPath(path, paletteIndex, width, paths);
            }
        }

        return paths;
    }

    private static List<int> TraceBranch(int start, int next, List<int>?[] graph,
        HashSet<PixelEdge> visited, CancellationToken cancellationToken)
    {
        var path = new List<int> { start };
        var previous = start;
        var current = next;
        visited.Add(PixelEdge.Create(previous, current));

        for (var guard = 0; guard <= graph.Length; guard++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            path.Add(current);
            if (current == start) break;
            var neighbors = graph[current];
            if (neighbors is null || neighbors.Count != 2) break;

            var candidate = neighbors[0] == previous ? neighbors[1] : neighbors[0];
            var edge = PixelEdge.Create(current, candidate);
            if (visited.Contains(edge)) break;
            visited.Add(edge);
            previous = current;
            current = candidate;
        }

        return path;
    }

    private static void AddPath(List<int> pixels, int paletteIndex, int width, List<CarpetVectorPath> output)
    {
        if (pixels.Count < 2) return;
        var closed = pixels[0] == pixels[^1];
        var points = pixels.Select(index =>
            new CarpetVectorPoint((index % width) + 0.5, (index / width) + 0.5)).ToArray();
        output.Add(new CarpetVectorPath(paletteIndex, CarpetVectorPathKind.Centerline, closed, points));
    }
}
