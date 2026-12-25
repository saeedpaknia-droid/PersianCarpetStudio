namespace PersianCarpetStudio.Core;

public enum CarpetNeighborConnectivity { FourWay, EightWay }

public sealed record CarpetMapCleanupResult(
    KnotGrid Grid,
    int ChangedKnotCount,
    int ProcessedComponentCount);

/// <summary>
/// Non-destructive noise cleanup operations for indexed knot maps. Each operation reads
/// from the original grid and writes to a new grid to avoid scan-order dependent results.
/// </summary>
public static class CarpetMapCleanup
{
    private static readonly (int X, int Y)[] FourNeighbors =
    [
        (-1, 0), (1, 0), (0, -1), (0, 1)
    ];

    private static readonly (int X, int Y)[] EightNeighbors =
    [
        (-1, -1), (0, -1), (1, -1),
        (-1, 0),            (1, 0),
        (-1, 1),  (0, 1),  (1, 1)
    ];

    /// <summary>
    /// Removes connected components no larger than maximumComponentKnots by replacing
    /// them with their most common boundary color. Connectivity can be four-way or
    /// eight-way; ties are resolved by the lower palette index. Set paletteIndex to
    /// target a specific color only.
    /// </summary>
    public static CarpetMapCleanupResult RemoveSmallComponents(
        KnotGrid source,
        int maximumComponentKnots,
        int? paletteIndex = null,
        CancellationToken cancellationToken = default,
        CarpetNeighborConnectivity connectivity = CarpetNeighborConnectivity.FourWay)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (maximumComponentKnots < 1)
            throw new ArgumentOutOfRangeException(nameof(maximumComponentKnots));
        if (paletteIndex is < 0)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (!Enum.IsDefined(connectivity))
            throw new ArgumentOutOfRangeException(nameof(connectivity));
        var componentNeighbors = connectivity == CarpetNeighborConnectivity.FourWay ? FourNeighbors : EightNeighbors;

        var width = source.Width;
        var height = source.Height;
        var visited = new bool[checked(width * height)];
        var queue = new Queue<int>();
        var output = Clone(source);
        var changed = 0;
        var components = 0;

        for (var start = 0; start < visited.Length; start++)
        {
            if ((start & 0x3FFF) == 0) cancellationToken.ThrowIfCancellationRequested();
            if (visited[start]) continue;
            var targetColor = source.GetColorIndex(start % width, start / width);
            if (paletteIndex.HasValue && targetColor != paletteIndex.Value)
            {
                visited[start] = true;
                continue;
            }

            var component = new List<int>();
            var borderCounts = new Dictionary<int, int>();
            queue.Clear();
            queue.Enqueue(start);
            visited[start] = true;

            while (queue.Count > 0)
            {
                if ((component.Count & 0x3FFF) == 0) cancellationToken.ThrowIfCancellationRequested();
                var current = queue.Dequeue();
                component.Add(current);
                var x = current % width;
                var y = current / width;
                foreach (var offset in componentNeighbors)
                {
                    var nx = x + offset.X;
                    var ny = y + offset.Y;
                    if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) continue;
                    var neighbor = ny * width + nx;
                    var neighborColor = source.GetColorIndex(nx, ny);
                    if (neighborColor == targetColor)
                    {
                        if (!visited[neighbor])
                        {
                            visited[neighbor] = true;
                            queue.Enqueue(neighbor);
                        }
                    }
                    else
                    {
                        borderCounts[neighborColor] = borderCounts.GetValueOrDefault(neighborColor) + 1;
                    }
                }
            }

            if (component.Count > maximumComponentKnots || borderCounts.Count == 0) continue;
            var replacementColor = borderCounts
                .OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key)
                .First().Key;
            components++;
            foreach (var index in component)
            {
                output.SetColorIndex(index % width, index / width, replacementColor);
                changed++;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetMapCleanupResult(output, changed, components);
    }

    /// <summary>
    /// Replaces a knot when at least minimumNeighborVotes of the selected four-way or
    /// eight-way neighborhood agree on another palette index. The neighborhood is
    /// always sampled from source.
    /// </summary>
    public static CarpetMapCleanupResult ApplyNeighborFilter(
        KnotGrid source,
        int minimumNeighborVotes = 5,
        int? paletteIndex = null,
        CancellationToken cancellationToken = default,
        CarpetNeighborConnectivity connectivity = CarpetNeighborConnectivity.EightWay)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (minimumNeighborVotes is < 1 or > 8)
            throw new ArgumentOutOfRangeException(nameof(minimumNeighborVotes));
        if (paletteIndex is < 0)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (!Enum.IsDefined(connectivity))
            throw new ArgumentOutOfRangeException(nameof(connectivity));

        var neighbors = connectivity == CarpetNeighborConnectivity.FourWay ? FourNeighbors : EightNeighbors;
        var maximumVotes = neighbors.Length;
        if (minimumNeighborVotes > maximumVotes)
            throw new ArgumentOutOfRangeException(nameof(minimumNeighborVotes), $"حداکثر رأی برای این نوع همسایگی {maximumVotes} است.");

        var output = Clone(source);
        var changed = 0;
        var filtered = 0;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            if (((y * source.Width + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var current = source.GetColorIndex(x, y);
            if (paletteIndex.HasValue && current != paletteIndex.Value) continue;

            var counts = new Dictionary<int, int>();
            foreach (var offset in neighbors)
            {
                var nx = x + offset.X;
                var ny = y + offset.Y;
                if ((uint)nx >= (uint)source.Width || (uint)ny >= (uint)source.Height) continue;
                var color = source.GetColorIndex(nx, ny);
                counts[color] = counts.GetValueOrDefault(color) + 1;
            }

            if (counts.Count == 0) continue;
            var majority = counts
                .OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key)
                .First();
            if (majority.Key == current || majority.Value < minimumNeighborVotes) continue;

            output.SetColorIndex(x, y, majority.Key);
            changed++;
            filtered++;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetMapCleanupResult(output, changed, filtered);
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
