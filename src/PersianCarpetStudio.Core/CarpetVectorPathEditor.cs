namespace PersianCarpetStudio.Core;

/// <summary>Safe immutable editing operations for RoboTuft-like vector paths.</summary>
public static class CarpetVectorPathEditor
{
    public static CarpetVectorPath MovePoint(
        CarpetVectorPath path,
        int pointIndex,
        CarpetVectorPoint newPoint,
        double width,
        double height)
    {
        ArgumentNullException.ThrowIfNull(path);
        ValidateBounds(width, height);
        ValidatePoint(newPoint, width, height);
        if ((uint)pointIndex >= (uint)path.Points.Count)
            throw new ArgumentOutOfRangeException(nameof(pointIndex));

        var points = path.Points.ToArray();
        points[pointIndex] = newPoint;
        if (path.IsClosed) points[^1] = points[0];
        EnsureValid(path, points);
        return new CarpetVectorPath(path.PaletteIndex, path.Kind, path.IsClosed, points);
    }

    /// <summary>Inserts a knot-coordinate vertex after segmentStartIndex.</summary>
    public static CarpetVectorPath AddPoint(
        CarpetVectorPath path,
        int segmentStartIndex,
        CarpetVectorPoint point,
        double width,
        double height)
    {
        ArgumentNullException.ThrowIfNull(path);
        ValidateBounds(width, height);
        ValidatePoint(point, width, height);
        var segmentCount = path.IsClosed ? path.Points.Count - 1 : path.Points.Count - 1;
        if ((uint)segmentStartIndex >= (uint)segmentCount)
            throw new ArgumentOutOfRangeException(nameof(segmentStartIndex));

        var points = path.Points.Take(path.IsClosed ? path.Points.Count - 1 : path.Points.Count).ToList();
        points.Insert(segmentStartIndex + 1, point);
        if (path.IsClosed) points.Add(points[0]);
        EnsureValid(path, points);
        return new CarpetVectorPath(path.PaletteIndex, path.Kind, path.IsClosed, points);
    }

    public static CarpetVectorPath RemovePoint(CarpetVectorPath path, int pointIndex)
    {
        ArgumentNullException.ThrowIfNull(path);
        var uniqueCount = path.IsClosed ? path.Points.Count - 1 : path.Points.Count;
        if ((uint)pointIndex >= (uint)uniqueCount)
            throw new ArgumentOutOfRangeException(nameof(pointIndex));
        if (uniqueCount <= (path.IsClosed ? 3 : 2))
            throw new InvalidOperationException("The path would have too few vertices after deleting this point.");

        var points = path.Points.Take(uniqueCount).ToList();
        points.RemoveAt(pointIndex);
        if (path.IsClosed) points.Add(points[0]);
        EnsureValid(path, points);
        return new CarpetVectorPath(path.PaletteIndex, path.Kind, path.IsClosed, points);
    }

    public static CarpetVectorPath Reverse(CarpetVectorPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.IsClosed)
        {
            var unique = path.Points.Take(path.Points.Count - 1).Reverse().ToList();
            unique.Add(unique[0]);
            return new CarpetVectorPath(path.PaletteIndex, path.Kind, true, unique);
        }

        return new CarpetVectorPath(path.PaletteIndex, path.Kind, false, path.Points.Reverse());
    }

    /// <summary>
    /// Joins two open paths of the same palette and kind. It selects the nearest pair
    /// of endpoints and reverses either path when that produces a shorter connector.
    /// The connector is kept explicit in the returned polyline.
    /// </summary>
    public static CarpetVectorPath Join(
        CarpetVectorPath first,
        CarpetVectorPath second,
        double maximumGapKnots)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (first.IsClosed || second.IsClosed)
            throw new ArgumentException("Only open paths can be joined.");
        if (first.PaletteIndex != second.PaletteIndex || first.Kind != second.Kind)
            throw new ArgumentException("Paths must have the same palette index and path kind.");
        if (!double.IsFinite(maximumGapKnots) || maximumGapKnots < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumGapKnots));

        var a = first.Points.ToArray();
        var b = second.Points.ToArray();
        var candidates = new[]
        {
            (ReverseFirst:false, ReverseSecond:false, Distance:Distance(a[^1], b[0])),
            (ReverseFirst:false, ReverseSecond:true, Distance:Distance(a[^1], b[^1])),
            (ReverseFirst:true, ReverseSecond:false, Distance:Distance(a[0], b[0])),
            (ReverseFirst:true, ReverseSecond:true, Distance:Distance(a[0], b[^1]))
        };
        var best = candidates.OrderBy(candidate => candidate.Distance).First();
        if (best.Distance > maximumGapKnots + 1e-9)
            throw new InvalidOperationException("The two paths are farther apart than the allowed join gap.");

        if (best.ReverseFirst) Array.Reverse(a);
        if (best.ReverseSecond) Array.Reverse(b);
        var joined = a.Concat(b).ToArray();
        return new CarpetVectorPath(first.PaletteIndex, first.Kind, false, joined);
    }

    /// <summary>Splits an open path at the selected vertex; both pieces include the split vertex.</summary>
    public static (CarpetVectorPath First, CarpetVectorPath Second) Split(
        CarpetVectorPath path,
        int pointIndex)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.IsClosed)
            throw new ArgumentException("Closed contours must be opened at a seam before splitting.", nameof(path));
        if (pointIndex <= 0 || pointIndex >= path.Points.Count - 1)
            throw new ArgumentOutOfRangeException(nameof(pointIndex),
                "A split vertex must be inside the open path.");
        var first = path.Points.Take(pointIndex + 1).ToArray();
        var second = path.Points.Skip(pointIndex).ToArray();
        return (
            new CarpetVectorPath(path.PaletteIndex, path.Kind, false, first),
            new CarpetVectorPath(path.PaletteIndex, path.Kind, false, second));
    }

    /// <summary>Removes redundant intermediate vertices using the Ramer-Douglas-Peucker algorithm.</summary>
    public static CarpetVectorPath Simplify(
        CarpetVectorPath path,
        double toleranceKnots)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!double.IsFinite(toleranceKnots) || toleranceKnots < 0)
            throw new ArgumentOutOfRangeException(nameof(toleranceKnots));
        if (toleranceKnots == 0) return path;

        var closed = path.IsClosed;
        var source = path.Points.Take(closed ? path.Points.Count - 1 : path.Points.Count).ToArray();
        if (source.Length <= (closed ? 3 : 2)) return path;

        List<CarpetVectorPoint> simplified;
        if (closed)
        {
            // Split the ring at a farthest pair so Douglas-Peucker simplifies both arcs
            // while respecting the closing edge instead of treating it as a missing chord.
            var opposite = 1;
            var farthestDistance = 0d;
            for (var index = 1; index < source.Length; index++)
            {
                var distance = DistanceSquared(source[0], source[index]);
                if (distance > farthestDistance)
                {
                    farthestDistance = distance;
                    opposite = index;
                }
            }

            var firstArc = source.Take(opposite + 1).ToArray();
            var secondArc = source.Skip(opposite).Concat([source[0]]).ToArray();
            var firstSimplified = SimplifyOpen(firstArc, toleranceKnots);
            var secondSimplified = SimplifyOpen(secondArc, toleranceKnots);
            simplified = firstSimplified.Concat(secondSimplified.Skip(1)).ToList();
            if (simplified.Count < 4 || simplified[0] != simplified[^1])
                return path; // Keep original geometry if the requested tolerance collapses it.
        }
        else
        {
            simplified = SimplifyOpen(source, toleranceKnots).ToList();
            if (simplified.Count < 2)
                throw new InvalidOperationException("Simplification would collapse the open path.");
        }

        return new CarpetVectorPath(path.PaletteIndex, path.Kind, closed, simplified);
    }

    private static IReadOnlyList<CarpetVectorPoint> SimplifyOpen(
        IReadOnlyList<CarpetVectorPoint> points,
        double tolerance)
    {
        var keep = new bool[points.Count];
        keep[0] = true;
        keep[^1] = true;
        var stack = new Stack<(int Start, int End)>();
        stack.Push((0, points.Count - 1));
        var toleranceSquared = tolerance * tolerance;

        while (stack.Count > 0)
        {
            var (start, end) = stack.Pop();
            var bestIndex = -1;
            var bestDistance = toleranceSquared;
            for (var index = start + 1; index < end; index++)
            {
                var distance = DistanceSquaredToSegment(points[index], points[start], points[end]);
                if (distance > bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = index;
                }
            }

            if (bestIndex < 0) continue;
            keep[bestIndex] = true;
            stack.Push((start, bestIndex));
            stack.Push((bestIndex, end));
        }

        return points.Where((_, index) => keep[index]).ToArray();
    }

    private static double DistanceSquaredToSegment(
        CarpetVectorPoint point,
        CarpetVectorPoint start,
        CarpetVectorPoint end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var lengthSquared = dx * dx + dy * dy;
        if (lengthSquared <= 1e-18) return DistanceSquared(point, start);
        var projection = Math.Clamp(((point.X - start.X) * dx + (point.Y - start.Y) * dy) /
                                    lengthSquared, 0, 1);
        var nearest = new CarpetVectorPoint(start.X + projection * dx, start.Y + projection * dy);
        return DistanceSquared(point, nearest);
    }

    private static void EnsureValid(CarpetVectorPath original, IReadOnlyList<CarpetVectorPoint> points)
    {
        if (points.Count < 2)
            throw new InvalidOperationException("The operation would collapse the vector path.");
        if (points.Any(point => !double.IsFinite(point.X) || !double.IsFinite(point.Y)))
            throw new ArgumentException("Vector coordinates must be finite.");
        if (original.IsClosed && points[0] != points[^1])
            throw new InvalidOperationException("Closed path edits must preserve the closing point.");
    }

    private static void ValidateBounds(double width, double height)
    {
        if (!double.IsFinite(width) || width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (!double.IsFinite(height) || height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
    }

    private static void ValidatePoint(CarpetVectorPoint point, double width, double height)
    {
        if (!double.IsFinite(point.X) || !double.IsFinite(point.Y) ||
            point.X < 0 || point.Y < 0 || point.X > width || point.Y > height)
            throw new ArgumentOutOfRangeException(nameof(point), "Vector point must lie inside the carpet bounds.");
    }

    private static double Distance(CarpetVectorPoint first, CarpetVectorPoint second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double DistanceSquared(CarpetVectorPoint first, CarpetVectorPoint second)
    {
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return dx * dx + dy * dy;
    }
}
