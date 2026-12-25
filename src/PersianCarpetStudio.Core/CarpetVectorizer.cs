namespace PersianCarpetStudio.Core;

public enum CarpetVectorizationMode
{
    Outline,
    Fill,
    OutlineAndFill
}

public enum CarpetVectorFillDirection
{
    Horizontal,
    Vertical,
    Angled,
    NestedContours,
    ContinuousSpiral
}

public enum CarpetVectorPathKind
{
    Outline,
    Fill,
    Centerline
}

public readonly record struct CarpetVectorPoint(double X, double Y);

/// <summary>A single outline or fill stroke in knot-grid coordinate space.</summary>
public sealed class CarpetVectorPath
{
    private readonly CarpetVectorPoint[] _points;

    public CarpetVectorPath(int paletteIndex, CarpetVectorPathKind kind, bool isClosed,
        IEnumerable<CarpetVectorPoint> points)
    {
        if (paletteIndex < 0) throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        ArgumentNullException.ThrowIfNull(points);
        _points = points.ToArray();
        if (_points.Length < 2)
            throw new ArgumentException("A vector path must contain at least two points.", nameof(points));
        if (_points.Any(point => !double.IsFinite(point.X) || !double.IsFinite(point.Y)))
            throw new ArgumentException("Vector coordinates must be finite.", nameof(points));
        if (isClosed && _points[0] != _points[^1])
            throw new ArgumentException("A closed path must explicitly return to its first point.", nameof(points));

        PaletteIndex = paletteIndex;
        Kind = kind;
        IsClosed = isClosed;
    }

    public int PaletteIndex { get; }
    public CarpetVectorPathKind Kind { get; }
    public bool IsClosed { get; }
    public IReadOnlyList<CarpetVectorPoint> Points => Array.AsReadOnly(_points);

    public double Length
    {
        get
        {
            var length = 0d;
            for (var index = 1; index < _points.Length; index++)
            {
                var dx = _points[index].X - _points[index - 1].X;
                var dy = _points[index].Y - _points[index - 1].Y;
                length += Math.Sqrt(dx * dx + dy * dy);
            }
            return length;
        }
    }

    public double SignedArea
    {
        get
        {
            if (!IsClosed) return 0;
            var area = 0d;
            for (var index = 1; index < _points.Length; index++)
                area += _points[index - 1].X * _points[index].Y -
                        _points[index].X * _points[index - 1].Y;
            return area / 2d;
        }
    }
}

public sealed record CarpetVectorizationOptions
{
    public CarpetVectorizationMode Mode { get; init; } = CarpetVectorizationMode.OutlineAndFill;
    public CarpetVectorFillDirection FillDirection { get; init; } = CarpetVectorFillDirection.Horizontal;
    public int MinimumComponentKnots { get; init; } = 1;
    public int? PaletteIndex { get; init; }
    public double FillAngleDegrees { get; init; } = 45;
    public bool SimplifyCollinearPoints { get; init; } = true;
}

public sealed record CarpetVectorizationResult(
    IReadOnlyList<CarpetVectorPath> Paths,
    int ComponentCount,
    int OmittedSmallComponentCount);

/// <summary>
/// Converts indexed knot regions to closed raster-boundary paths and scanline fill strokes.
/// The original knot grid is never modified. Four-connectivity keeps diagonal-only color
/// contacts as separate components, avoiding accidental joins between touching corners.
/// </summary>
public static class CarpetVectorizer
{
    private readonly record struct Vertex(int X, int Y);
    private readonly record struct Edge(Vertex Start, Vertex End);

    public static CarpetVectorizationResult Vectorize(
        CarpetDocument document,
        CarpetVectorizationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Vectorize(document.Grid, options, cancellationToken);
    }

    public static CarpetVectorizationResult Vectorize(
        KnotGrid grid,
        CarpetVectorizationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        options ??= new CarpetVectorizationOptions();
        if (!Enum.IsDefined(options.Mode)) throw new ArgumentOutOfRangeException(nameof(options.Mode));
        if (!Enum.IsDefined(options.FillDirection)) throw new ArgumentOutOfRangeException(nameof(options.FillDirection));
        if (options.MinimumComponentKnots < 1)
            throw new ArgumentOutOfRangeException(nameof(options.MinimumComponentKnots));
        if (options.PaletteIndex is < 0)
            throw new ArgumentOutOfRangeException(nameof(options.PaletteIndex));
        if (!double.IsFinite(options.FillAngleDegrees) ||
            options.FillAngleDegrees is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(options.FillAngleDegrees));

        var cellCount = checked(grid.Width * grid.Height);
        var visited = new bool[cellCount];
        var queue = new Queue<int>();
        var paths = new List<CarpetVectorPath>();
        var componentCount = 0;
        var omittedCount = 0;

        for (var start = 0; start < cellCount; start++)
        {
            if ((start & 0x3FFF) == 0) cancellationToken.ThrowIfCancellationRequested();
            if (visited[start]) continue;

            var startX = start % grid.Width;
            var startY = start / grid.Width;
            var colorIndex = grid.GetColorIndex(startX, startY);
            if (options.PaletteIndex.HasValue && options.PaletteIndex.Value != colorIndex)
            {
                visited[start] = true;
                continue;
            }

            var component = CollectComponent(grid, start, colorIndex, visited, queue, cancellationToken);
            if (component.Count < options.MinimumComponentKnots)
            {
                omittedCount++;
                continue;
            }

            componentCount++;
            var componentSet = new HashSet<int>(component);
            if (options.Mode is CarpetVectorizationMode.Outline or CarpetVectorizationMode.OutlineAndFill)
            {
                foreach (var loop in TraceBoundaryLoops(grid, componentSet, cancellationToken))
                {
                    var points = options.SimplifyCollinearPoints ? SimplifyClosedLoop(loop) : loop;
                    if (points.Count >= 4)
                        paths.Add(new CarpetVectorPath(colorIndex, CarpetVectorPathKind.Outline, true, points));
                }
            }

            if (options.Mode is CarpetVectorizationMode.Fill or CarpetVectorizationMode.OutlineAndFill)
                AddScanlineFillPaths(grid, component, componentSet, colorIndex, options.FillDirection, paths,
                    cancellationToken, options.FillAngleDegrees);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetVectorizationResult(paths.AsReadOnly(), componentCount, omittedCount);
    }

    private static List<int> CollectComponent(KnotGrid grid, int start, int colorIndex,
        bool[] visited, Queue<int> queue, CancellationToken cancellationToken)
    {
        var cells = new List<int>();
        queue.Clear();
        queue.Enqueue(start);
        visited[start] = true;

        while (queue.Count > 0)
        {
            if ((cells.Count & 0x3FFF) == 0) cancellationToken.ThrowIfCancellationRequested();
            var index = queue.Dequeue();
            cells.Add(index);
            var x = index % grid.Width;
            var y = index / grid.Width;

            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);
        }

        return cells;

        void Visit(int x, int y)
        {
            if ((uint)x >= (uint)grid.Width || (uint)y >= (uint)grid.Height) return;
            var index = y * grid.Width + x;
            if (visited[index] || grid.GetColorIndex(x, y) != colorIndex) return;
            visited[index] = true;
            queue.Enqueue(index);
        }
    }

    private static List<List<CarpetVectorPoint>> TraceBoundaryLoops(
        KnotGrid grid, HashSet<int> component, CancellationToken cancellationToken)
    {
        var edges = new List<Edge>();
        foreach (var index in component)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var x = index % grid.Width;
            var y = index / grid.Width;

            if (y == 0 || !component.Contains(index - grid.Width))
                edges.Add(new Edge(new Vertex(x, y), new Vertex(x + 1, y)));
            if (x == grid.Width - 1 || !component.Contains(index + 1))
                edges.Add(new Edge(new Vertex(x + 1, y), new Vertex(x + 1, y + 1)));
            if (y == grid.Height - 1 || !component.Contains(index + grid.Width))
                edges.Add(new Edge(new Vertex(x + 1, y + 1), new Vertex(x, y + 1)));
            if (x == 0 || !component.Contains(index - 1))
                edges.Add(new Edge(new Vertex(x, y + 1), new Vertex(x, y)));
        }

        var outgoing = new Dictionary<Vertex, List<Edge>>();
        foreach (var edge in edges)
        {
            if (!outgoing.TryGetValue(edge.Start, out var list))
                outgoing.Add(edge.Start, list = []);
            list.Add(edge);
        }

        var remaining = new HashSet<Edge>(edges);
        var loops = new List<List<CarpetVectorPoint>>();
        foreach (var first in edges)
        {
            if (!remaining.Contains(first)) continue;
            var points = new List<CarpetVectorPoint>
            {
                new(first.Start.X, first.Start.Y)
            };
            var current = first;
            var closed = false;

            for (var guard = 0; guard <= edges.Count; guard++)
            {
                if (!remaining.Remove(current)) break;
                points.Add(new CarpetVectorPoint(current.End.X, current.End.Y));
                if (current.End == first.Start)
                {
                    closed = true;
                    break;
                }

                if (!outgoing.TryGetValue(current.End, out var candidates)) break;
                var next = SelectNextEdge(current, candidates, remaining);
                if (next is null) break;
                current = next.Value;
            }

            if (closed && points.Count >= 5)
                loops.Add(points);
        }

        return loops;
    }

    private static Edge? SelectNextEdge(Edge current, IReadOnlyList<Edge> candidates, HashSet<Edge> remaining)
    {
        var currentDirection = Direction(current);
        Edge? best = null;
        var bestRank = int.MaxValue;
        foreach (var candidate in candidates)
        {
            if (!remaining.Contains(candidate)) continue;
            var turn = (Direction(candidate) - currentDirection + 4) % 4;
            // Keep the component on the right-hand side: right turn, straight, left, reverse.
            var rank = turn switch { 1 => 0, 0 => 1, 3 => 2, _ => 3 };
            if (rank < bestRank ||
                (rank == bestRank && best.HasValue &&
                 (candidate.End.Y < best.Value.End.Y ||
                  (candidate.End.Y == best.Value.End.Y && candidate.End.X < best.Value.End.X))))
            {
                best = candidate;
                bestRank = rank;
            }
        }
        return best;
    }

    private static int Direction(Edge edge)
    {
        if (edge.End.X > edge.Start.X) return 0;
        if (edge.End.Y > edge.Start.Y) return 1;
        if (edge.End.X < edge.Start.X) return 2;
        return 3;
    }

    private static List<CarpetVectorPoint> SimplifyClosedLoop(List<CarpetVectorPoint> loop)
    {
        var points = loop.Take(loop.Count - 1).ToList();
        var changed = true;
        while (changed && points.Count > 3)
        {
            changed = false;
            for (var index = 0; index < points.Count; index++)
            {
                var previous = points[(index + points.Count - 1) % points.Count];
                var current = points[index];
                var next = points[(index + 1) % points.Count];
                var firstX = current.X - previous.X;
                var firstY = current.Y - previous.Y;
                var secondX = next.X - current.X;
                var secondY = next.Y - current.Y;
                var cross = firstX * secondY - firstY * secondX;
                var dot = firstX * secondX + firstY * secondY;
                if (Math.Abs(cross) > 1e-9 || dot < 0) continue;
                points.RemoveAt(index);
                changed = true;
                break;
            }
        }

        if (points.Count > 0) points.Add(points[0]);
        return points;
    }

    private static void AddNestedContourFillPaths(
        KnotGrid grid,
        List<int> component,
        int colorIndex,
        List<CarpetVectorPath> output,
        CancellationToken cancellationToken,
        bool connectLoopsIntoSinglePath = false)
    {
        var remaining = new HashSet<int>(component);
        var originalRegion = new HashSet<int>(component);
        var continuousPoints = new List<CarpetVectorPoint>();
        CarpetVectorPoint? previousLoopEnd = null;
        var layerLimit = Math.Min(grid.Width, grid.Height);

        for (var layer = 0; layer < layerLimit && remaining.Count > 0; layer++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var loops = TraceBoundaryLoops(grid, remaining, cancellationToken);
            if (loops.Count == 0) break;

            var unvisited = loops.ToList();
            while (unvisited.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var bestLoopIndex = 0;
                var bestStartIndex = 0;
                var bestDistance = double.PositiveInfinity;

                for (var loopIndex = 0; loopIndex < unvisited.Count; loopIndex++)
                {
                    var loop = unvisited[loopIndex];
                    var uniqueCount = loop.Count - 1;
                    for (var pointIndex = 0; pointIndex < uniqueCount; pointIndex++)
                    {
                        var point = loop[pointIndex];
                        if (previousLoopEnd is null)
                        {
                            var currentBest = unvisited[bestLoopIndex][bestStartIndex];
                            if (point.Y < currentBest.Y ||
                                (point.Y == currentBest.Y && point.X < currentBest.X))
                            {
                                bestLoopIndex = loopIndex;
                                bestStartIndex = pointIndex;
                            }
                            continue;
                        }

                        var distance = SquaredDistance(previousLoopEnd.Value, point);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            bestLoopIndex = loopIndex;
                            bestStartIndex = pointIndex;
                        }
                    }
                }

                var selected = unvisited[bestLoopIndex];
                var count = selected.Count - 1;
                var orderedPoints = new List<CarpetVectorPoint>(count + 1);
                for (var offset = 0; offset < count; offset++)
                    orderedPoints.Add(selected[(bestStartIndex + offset) % count]);
                orderedPoints.Add(orderedPoints[0]);

                if (connectLoopsIntoSinglePath)
                {
                    if (continuousPoints.Count == 0)
                        continuousPoints.AddRange(orderedPoints);
                    else
                    {
                        // Route the connector through the original indexed region. A straight
                        // chord can cross holes or concavities and would stitch across background.
                        var connector = FindInRegionConnector(
                            grid.Width, grid.Height, originalRegion,
                            continuousPoints[^1], orderedPoints[0], cancellationToken);
                        if (connector is null)
                        {
                            unvisited.RemoveAt(bestLoopIndex);
                            continue;
                        }
                        continuousPoints.AddRange(connector.Skip(1));
                        continuousPoints.AddRange(orderedPoints.Skip(1));
                    }
                }
                else
                {
                    output.Add(new CarpetVectorPath(
                        colorIndex, CarpetVectorPathKind.Fill, true, orderedPoints));
                }

                previousLoopEnd = orderedPoints[^1];
                unvisited.RemoveAt(bestLoopIndex);
            }

            // Erode the active component by one knot. The next layer is an inward contour.
            var inner = new HashSet<int>();
            foreach (var index in remaining)
            {
                var x = index % grid.Width;
                var y = index / grid.Width;
                if (x == 0 || y == 0 || x == grid.Width - 1 || y == grid.Height - 1)
                    continue;
                if (remaining.Contains(index - 1) && remaining.Contains(index + 1) &&
                    remaining.Contains(index - grid.Width) && remaining.Contains(index + grid.Width))
                    inner.Add(index);
            }

            if (inner.Count == remaining.Count) break;
            remaining = inner;
        }

        if (connectLoopsIntoSinglePath && continuousPoints.Count >= 2)
        {
            var isClosed = continuousPoints[0] == continuousPoints[^1];
            output.Add(new CarpetVectorPath(
                colorIndex, CarpetVectorPathKind.Fill, isClosed, continuousPoints));
        }
    }

    private static IReadOnlyList<CarpetVectorPoint>? FindInRegionConnector(
        int width,
        int height,
        HashSet<int> component,
        CarpetVectorPoint fromBoundary,
        CarpetVectorPoint toBoundary,
        CancellationToken cancellationToken)
    {
        static int FindAdjacentCell(int width, int height, HashSet<int> cells, CarpetVectorPoint point)
        {
            var x = (int)Math.Round(point.X);
            var y = (int)Math.Round(point.Y);
            var candidates = new[]
            {
                (x - 1, y - 1), (x, y - 1), (x - 1, y), (x, y)
            };
            var best = -1;
            var bestDistance = double.PositiveInfinity;
            foreach (var (cellX, cellY) in candidates)
            {
                if ((uint)cellX >= (uint)width || (uint)cellY >= (uint)height) continue;
                var index = cellY * width + cellX;
                if (!cells.Contains(index)) continue;
                var dx = cellX + 0.5 - point.X;
                var dy = cellY + 0.5 - point.Y;
                var distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    best = index;
                    bestDistance = distance;
                }
            }
            return best;
        }

        var start = FindAdjacentCell(width, height, component, fromBoundary);
        var target = FindAdjacentCell(width, height, component, toBoundary);
        if (start < 0 || target < 0) return null;

        var parents = new Dictionary<int, int> { [start] = -1 };
        var costs = new Dictionary<int, int> { [start] = 0 };
        var frontier = new PriorityQueue<int, (int Estimate, int Cost)>();
        frontier.Enqueue(start, (Math.Abs(start % width - target % width) +
            Math.Abs(start / width - target / width), 0));

        while (frontier.TryDequeue(out var current, out _))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (current == target) break;
            var x = current % width;
            var y = current / width;
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);

            void Visit(int nextX, int nextY)
            {
                if ((uint)nextX >= (uint)width || (uint)nextY >= (uint)height) return;
                var next = nextY * width + nextX;
                if (!component.Contains(next)) return;
                var nextCost = costs[current] + 1;
                if (costs.TryGetValue(next, out var oldCost) && oldCost <= nextCost) return;
                costs[next] = nextCost;
                parents[next] = current;
                var heuristic = Math.Abs(nextX - target % width) + Math.Abs(nextY - target / width);
                frontier.Enqueue(next, (nextCost + heuristic, nextCost));
            }
        }

        if (!parents.ContainsKey(target)) return null;
        var cells = new List<int>();
        for (var current = target; current >= 0; current = parents[current])
            cells.Add(current);
        cells.Reverse();

        var points = new List<CarpetVectorPoint> { fromBoundary };
        foreach (var index in cells)
        {
            var center = new CarpetVectorPoint(index % width + 0.5, index / width + 0.5);
            if (points[^1] != center) points.Add(center);
        }
        if (points[^1] != toBoundary) points.Add(toBoundary);
        return points;
    }

    private static double SquaredDistance(CarpetVectorPoint first, CarpetVectorPoint second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return dx * dx + dy * dy;
    }

    private static void AddAngledFillPaths(
        KnotGrid grid,
        List<int> component,
        int colorIndex,
        double angleDegrees,
        List<CarpetVectorPath> output,
        CancellationToken cancellationToken)
    {
        var radians = angleDegrees * Math.PI / 180d;
        var directionX = Math.Cos(radians);
        var directionY = Math.Sin(radians);
        var normalX = -directionY;
        var normalY = directionX;
        var scanlines = new SortedDictionary<int, List<double>>();

        foreach (var index in component)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var centerX = index % grid.Width + 0.5;
            var centerY = index / grid.Width + 0.5;
            var along = centerX * directionX + centerY * directionY;
            var across = centerX * normalX + centerY * normalY;
            var scanline = (int)Math.Round(across, MidpointRounding.AwayFromZero);
            if (!scanlines.TryGetValue(scanline, out var positions))
                scanlines.Add(scanline, positions = []);
            positions.Add(along);
        }

        var strokeNumber = 0;
        foreach (var scanline in scanlines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var positions = scanline.Value;
            positions.Sort();
            var start = positions[0];
            var end = start;
            for (var index = 1; index <= positions.Count; index++)
            {
                if (index < positions.Count && positions[index] - end <= 1.5 + 1e-9)
                {
                    end = positions[index];
                    continue;
                }

                var across = scanline.Key;
                var first = RotateFromScanline(start - 0.5, across,
                    directionX, directionY, normalX, normalY);
                var last = RotateFromScanline(end + 0.5, across,
                    directionX, directionY, normalX, normalY);
                first = ClampPoint(first, grid.Width, grid.Height);
                last = ClampPoint(last, grid.Width, grid.Height);
                if (first != last)
                {
                    output.Add(new CarpetVectorPath(colorIndex, CarpetVectorPathKind.Fill, false,
                        (strokeNumber++ & 1) == 0 ? [first, last] : [last, first]));
                }

                if (index < positions.Count)
                    start = end = positions[index];
            }
        }
    }

    private static CarpetVectorPoint RotateFromScanline(double along, double across,
        double directionX, double directionY, double normalX, double normalY) =>
        new(directionX * along + normalX * across,
            directionY * along + normalY * across);

    private static CarpetVectorPoint ClampPoint(CarpetVectorPoint point, int width, int height) =>
        new(Math.Clamp(point.X, 0, width), Math.Clamp(point.Y, 0, height));

    private static void AddScanlineFillPaths(
        KnotGrid grid,
        List<int> component,
        HashSet<int> componentSet,
        int colorIndex,
        CarpetVectorFillDirection direction,
        List<CarpetVectorPath> output,
        CancellationToken cancellationToken,
        double angleDegrees = 45)
    {
        if (direction == CarpetVectorFillDirection.Angled)
        {
            AddAngledFillPaths(grid, component, colorIndex, angleDegrees, output, cancellationToken);
            return;
        }
        if (direction == CarpetVectorFillDirection.NestedContours)
        {
            AddNestedContourFillPaths(grid, component, colorIndex, output, cancellationToken);
            return;
        }
        if (direction == CarpetVectorFillDirection.ContinuousSpiral)
        {
            AddNestedContourFillPaths(
                grid, component, colorIndex, output, cancellationToken, connectLoopsIntoSinglePath: true);
            return;
        }

        var minX = grid.Width;
        var minY = grid.Height;
        var maxX = -1;
        var maxY = -1;
        foreach (var index in component)
        {
            var x = index % grid.Width;
            var y = index / grid.Width;
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x);
            maxY = Math.Max(maxY, y);
        }

        var lineNumber = 0;
        if (direction == CarpetVectorFillDirection.Horizontal)
        {
            for (var y = minY; y <= maxY; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var x = minX;
                while (x <= maxX)
                {
                    while (x <= maxX && !componentSet.Contains(y * grid.Width + x)) x++;
                    if (x > maxX) break;
                    var first = x;
                    while (x < maxX && componentSet.Contains(y * grid.Width + x + 1)) x++;
                    var lastExclusive = x + 1;
                    var start = new CarpetVectorPoint(first, y + 0.5);
                    var end = new CarpetVectorPoint(lastExclusive, y + 0.5);
                    output.Add(new CarpetVectorPath(colorIndex, CarpetVectorPathKind.Fill, false,
                        (lineNumber++ & 1) == 0 ? [start, end] : [end, start]));
                    x++;
                }
            }
        }
        else
        {
            for (var x = minX; x <= maxX; x++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var y = minY;
                while (y <= maxY)
                {
                    while (y <= maxY && !componentSet.Contains(y * grid.Width + x)) y++;
                    if (y > maxY) break;
                    var first = y;
                    while (y < maxY && componentSet.Contains((y + 1) * grid.Width + x)) y++;
                    var lastExclusive = y + 1;
                    var start = new CarpetVectorPoint(x + 0.5, first);
                    var end = new CarpetVectorPoint(x + 0.5, lastExclusive);
                    output.Add(new CarpetVectorPath(colorIndex, CarpetVectorPathKind.Fill, false,
                        (lineNumber++ & 1) == 0 ? [start, end] : [end, start]));
                    y++;
                }
            }
        }
    }
}
