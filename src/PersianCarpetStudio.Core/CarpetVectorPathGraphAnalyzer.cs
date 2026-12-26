namespace PersianCarpetStudio.Core;

public sealed record CarpetVectorGraphNode(
    int Id,
    double X,
    double Y,
    int Degree,
    IReadOnlyList<int> PathIndices);

public sealed record CarpetVectorPathGraphResult(
    int PathCount,
    int OpenPathCount,
    int ClosedPathCount,
    int NodeCount,
    int ConnectedComponentCount,
    int DanglingNodeCount,
    int JunctionNodeCount,
    IReadOnlyList<CarpetVectorGraphNode> Nodes);

/// <summary>
/// Builds an endpoint connectivity graph for vector paths. Open-path endpoints
/// within the requested Euclidean tolerance share a graph node. Closed paths
/// are counted as independent loop edges because they have no exposed endpoint.
/// </summary>
public static class CarpetVectorPathGraphAnalyzer
{
    private readonly record struct Cell(long X, long Y);

    public static CarpetVectorPathGraphResult Analyze(
        IReadOnlyList<CarpetVectorPath> paths,
        double connectionTolerance = 0.01,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        if (!double.IsFinite(connectionTolerance) || connectionTolerance <= 0 || connectionTolerance > 1000)
            throw new ArgumentOutOfRangeException(nameof(connectionTolerance));
        if (paths.Any(path => path is null))
            throw new ArgumentException("Path collection cannot contain null entries.", nameof(paths));

        var nodes = new List<(double X, double Y, List<int> Paths)>();
        var buckets = new Dictionary<Cell, List<int>>();
        var pathNodes = new Dictionary<int, List<int>>();
        var closedCount = 0;

        for (var pathIndex = 0; pathIndex < paths.Count; pathIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = paths[pathIndex];
            if (path.IsClosed)
            {
                closedCount++;
                continue;
            }

            var endpoints = new[] { path.Points[0], path.Points[^1] };
            foreach (var endpoint in endpoints)
            {
                var cell = GetCell(endpoint);
                var match = -1;
                for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                {
                    if (!buckets.TryGetValue(new Cell(cell.X + dx, cell.Y + dy), out var candidates))
                        continue;
                    foreach (var candidate in candidates)
                    {
                        var node = nodes[candidate];
                        var deltaX = node.X - endpoint.X;
                        var deltaY = node.Y - endpoint.Y;
                        if (deltaX * deltaX + deltaY * deltaY <= connectionTolerance * connectionTolerance &&
                            (match < 0 || candidate < match))
                            match = candidate;
                    }
                }

                if (match < 0)
                {
                    match = nodes.Count;
                    nodes.Add((endpoint.X, endpoint.Y, []));
                    if (!buckets.TryGetValue(cell, out var bucket))
                        buckets[cell] = bucket = [];
                    bucket.Add(match);
                }

                nodes[match].Paths.Add(pathIndex);
                if (!pathNodes.TryGetValue(pathIndex, out var incident))
                    pathNodes[pathIndex] = incident = [];
                incident.Add(match);
            }
        }

        var parent = Enumerable.Range(0, paths.Count).ToArray();
        int Find(int value)
        {
            while (parent[value] != value)
            {
                parent[value] = parent[parent[value]];
                value = parent[value];
            }
            return value;
        }
        void Union(int left, int right)
        {
            left = Find(left);
            right = Find(right);
            if (left != right) parent[right] = left;
        }

        foreach (var node in nodes)
        {
            if (node.Paths.Count < 2) continue;
            var first = node.Paths[0];
            for (var index = 1; index < node.Paths.Count; index++)
                Union(first, node.Paths[index]);
        }

        var connected = new HashSet<int>();
        foreach (var pathIndex in pathNodes.Keys)
            connected.Add(Find(pathIndex));
        // Closed paths have no graph endpoints but each forms its own component.
        var componentCount = connected.Count + closedCount;
        var graphNodes = nodes.Select((node, index) => new CarpetVectorGraphNode(
            index,
            node.X,
            node.Y,
            node.Paths.Count,
            Array.AsReadOnly(node.Paths.Distinct().Order().ToArray()))).ToArray();

        return new CarpetVectorPathGraphResult(
            paths.Count,
            paths.Count - closedCount,
            closedCount,
            graphNodes.Length,
            componentCount,
            graphNodes.Count(node => node.Degree == 1),
            graphNodes.Count(node => node.Degree > 2),
            Array.AsReadOnly(graphNodes));

        Cell GetCell(CarpetVectorPoint point) => new(
            checked((long)Math.Floor(point.X / connectionTolerance)),
            checked((long)Math.Floor(point.Y / connectionTolerance)));
    }
}
