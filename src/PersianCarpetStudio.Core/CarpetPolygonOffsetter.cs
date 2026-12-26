namespace PersianCarpetStudio.Core;

/// <summary>Offsets closed vector contours using a bounded miter join.</summary>
public static class CarpetPolygonOffsetter
{
    /// <summary>
    /// Positive distance expands the contour outwards; negative distance contracts it.
    /// Input coordinates and the original path are never modified. The operation rejects
    /// offsets that collapse or self-intersect rather than emitting unsafe machine geometry.
    /// </summary>
    public static CarpetVectorPath Offset(
        CarpetVectorPath source,
        double distanceKnots,
        double miterLimit = 4)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.IsClosed || source.Kind != CarpetVectorPathKind.Outline)
            throw new ArgumentException("Only closed outline paths can be offset.", nameof(source));
        if (!double.IsFinite(distanceKnots))
            throw new ArgumentOutOfRangeException(nameof(distanceKnots));
        if (!double.IsFinite(miterLimit) || miterLimit < 1 || miterLimit > 20)
            throw new ArgumentOutOfRangeException(nameof(miterLimit));

        var input = source.Points.Take(source.Points.Count - 1).ToArray();
        if (input.Length < 3)
            throw new ArgumentException("A polygon must contain at least three distinct vertices.", nameof(source));
        if (input.Distinct().Count() != input.Length)
            throw new ArgumentException("The source polygon contains repeated vertices.", nameof(source));
        if (Math.Abs(SignedArea(input)) < 1e-9)
            throw new ArgumentException("The source polygon has zero area.", nameof(source));
        if (HasSelfIntersections(input))
            throw new ArgumentException("The source polygon self-intersects.", nameof(source));
        if (Math.Abs(distanceKnots) < 1e-12)
            return new CarpetVectorPath(source.PaletteIndex, source.Kind, true, source.Points);

        var orientation = Math.Sign(SignedArea(input));
        var output = new List<CarpetVectorPoint>(input.Length + 4);
        for (var index = 0; index < input.Length; index++)
        {
            var previous = input[(index + input.Length - 1) % input.Length];
            var current = input[index];
            var next = input[(index + 1) % input.Length];

            var previousNormal = OutwardNormal(previous, current, orientation);
            var nextNormal = OutwardNormal(current, next, orientation);
            var normalX = previousNormal.X + nextNormal.X;
            var normalY = previousNormal.Y + nextNormal.Y;
            var normalLength = Math.Sqrt(normalX * normalX + normalY * normalY);

            if (normalLength < 1e-9)
            {
                output.Add(Add(current, Scale(previousNormal, distanceKnots)));
                output.Add(Add(current, Scale(nextNormal, distanceKnots)));
                continue;
            }

            var miter = new CarpetVectorPoint(normalX / normalLength, normalY / normalLength);
            var denominator = Dot(miter, nextNormal);
            if (Math.Abs(denominator) < 1e-6)
            {
                output.Add(Add(current, Scale(previousNormal, distanceKnots)));
                output.Add(Add(current, Scale(nextNormal, distanceKnots)));
                continue;
            }

            var miterDistance = distanceKnots / denominator;
            if (Math.Abs(miterDistance) > Math.Abs(distanceKnots) * miterLimit)
            {
                // Bevel a sharp corner instead of producing an extreme, unsafe spike.
                output.Add(Add(current, Scale(previousNormal, distanceKnots)));
                output.Add(Add(current, Scale(nextNormal, distanceKnots)));
            }
            else
            {
                output.Add(Add(current, Scale(miter, miterDistance)));
            }
        }

        RemoveAdjacentDuplicates(output);
        if (output.Count < 3 || Math.Abs(SignedArea(output)) < 1e-9)
            throw new InvalidOperationException("The requested offset collapses the polygon.");
        if (HasSelfIntersections(output))
            throw new InvalidOperationException("The requested offset self-intersects; use a smaller offset distance.");

        output.Add(output[0]);
        return new CarpetVectorPath(source.PaletteIndex, source.Kind, true, output);
    }

    private static CarpetVectorPoint OutwardNormal(CarpetVectorPoint start, CarpetVectorPoint end, int orientation)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-9)
            throw new ArgumentException("Polygon edges must have non-zero length.");
        return new CarpetVectorPoint(orientation * dy / length, -orientation * dx / length);
    }

    private static CarpetVectorPoint Add(CarpetVectorPoint a, CarpetVectorPoint b) =>
        new(a.X + b.X, a.Y + b.Y);

    private static CarpetVectorPoint Scale(CarpetVectorPoint point, double factor) =>
        new(point.X * factor, point.Y * factor);

    private static double Dot(CarpetVectorPoint a, CarpetVectorPoint b) =>
        a.X * b.X + a.Y * b.Y;

    private static double SignedArea(IReadOnlyList<CarpetVectorPoint> points)
    {
        var area = 0d;
        for (var index = 0; index < points.Count; index++)
        {
            var next = (index + 1) % points.Count;
            area += points[index].X * points[next].Y - points[next].X * points[index].Y;
        }
        return area / 2d;
    }

    private static void RemoveAdjacentDuplicates(List<CarpetVectorPoint> points)
    {
        for (var index = points.Count - 1; index > 0; index--)
            if (DistanceSquared(points[index], points[index - 1]) < 1e-12)
                points.RemoveAt(index);
        if (points.Count > 1 && DistanceSquared(points[0], points[^1]) < 1e-12)
            points.RemoveAt(points.Count - 1);
    }

    private static bool HasSelfIntersections(IReadOnlyList<CarpetVectorPoint> points)
    {
        for (var first = 0; first < points.Count; first++)
        {
            var firstNext = (first + 1) % points.Count;
            for (var second = first + 1; second < points.Count; second++)
            {
                var secondNext = (second + 1) % points.Count;
                if (first == second || firstNext == second || secondNext == first)
                    continue;
                if (SegmentsIntersect(points[first], points[firstNext], points[second], points[secondNext]))
                    return true;
            }
        }
        return false;
    }

    private static bool SegmentsIntersect(CarpetVectorPoint a, CarpetVectorPoint b,
        CarpetVectorPoint c, CarpetVectorPoint d)
    {
        var abC = Cross(a, b, c);
        var abD = Cross(a, b, d);
        var cdA = Cross(c, d, a);
        var cdB = Cross(c, d, b);
        return ((abC > 1e-9 && abD < -1e-9) || (abC < -1e-9 && abD > 1e-9)) &&
               ((cdA > 1e-9 && cdB < -1e-9) || (cdA < -1e-9 && cdB > 1e-9));
    }

    private static double Cross(CarpetVectorPoint a, CarpetVectorPoint b, CarpetVectorPoint c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    private static double DistanceSquared(CarpetVectorPoint a, CarpetVectorPoint b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }
}
