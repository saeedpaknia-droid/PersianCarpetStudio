namespace PersianCarpetStudio.Core;

public sealed record CarpetToolpathOptimizationOptions
{
    /// <summary>Machine stitch speed in millimetres per second.</summary>
    public double StitchSpeedMmPerSecond { get; init; } = 120;

    /// <summary>Non-stitching travel speed in millimetres per second.</summary>
    public double TravelSpeedMmPerSecond { get; init; } = 500;

    /// <summary>Local 2-opt improvement passes. Set to zero to use greedy ordering only.</summary>
    public int TwoOptPasses { get; init; } = 2;

    /// <summary>2-opt is disabled above this path count to keep preview latency bounded.</summary>
    public int TwoOptPathLimit { get; init; } = 120;

    /// <summary>Bounded 3-opt passes for small jobs; set to zero to disable.</summary>
    public int ThreeOptPasses { get; init; } = 1;

    /// <summary>3-opt is disabled above this path count because each candidate is fully remeasured (O(n⁴)).</summary>
    public int ThreeOptPathLimit { get; init; } = 28;

    /// <summary>For very large jobs, keep the input order instead of doing quadratic greedy search.</summary>
    public int MaximumGreedyPathCount { get; init; } = 3000;

    /// <summary>Or-opt variable-neighborhood passes that relocate chains of up to three paths.</summary>
    public int OrOptPasses { get; init; } = 1;

    /// <summary>Or-opt is limited to this many paths to keep full-route candidate measurement bounded.</summary>
    public int OrOptPathLimit { get; init; } = 64;

    /// <summary>Machine starting position in knot-grid coordinates.</summary>
    public CarpetVectorPoint StartPointKnots { get; init; } = new(0, 0);
}

public sealed record CarpetToolpathOptimizationResult(
    IReadOnlyList<CarpetVectorPath> Paths,
    double BeforeTravelLengthMm,
    double AfterTravelLengthMm,
    double StitchingLengthMm,
    double BeforeProductionTimeSeconds,
    double AfterProductionTimeSeconds,
    double OptimizationPercentage,
    bool OrderingApplied,
    bool TwoOptApplied,
    bool ThreeOptApplied,
    bool SearchSkippedForPerformance,
    bool OrOptApplied = false);

/// <summary>
/// Reorders paths to reduce non-stitching travel. Open paths may be reversed and
/// closed contours may be rotated to a nearer start vertex without changing winding.
/// The bounded 2-opt/3-opt local search is a practical baseline, not a Lin-Kernighan implementation. The objective estimates production time from stitch length, travel length and speeds.
/// </summary>
public static class CarpetToolpathOptimizer
{
    private sealed record RouteMeasurement(
        IReadOnlyList<CarpetVectorPath> OrientedPaths,
        double TravelLengthMm,
        double StitchingLengthMm,
        double ProductionTimeSeconds);

    public static CarpetToolpathOptimizationResult Optimize(
        IReadOnlyList<CarpetVectorPath> paths,
        CarpetDensity density,
        CarpetToolpathOptimizationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(density);
        options ??= new CarpetToolpathOptimizationOptions();
        ValidateOptions(options);

        if (paths.Any(path => path is null))
            throw new ArgumentException("The path collection cannot contain null entries.", nameof(paths));

        var xMillimetersPerKnot = 70d / density.Horizontal;
        var yMillimetersPerKnot = 70d / density.Vertical;
        var identityOrder = Enumerable.Range(0, paths.Count).ToArray();
        var before = Measure(paths, identityOrder, options.StartPointKnots,
            xMillimetersPerKnot, yMillimetersPerKnot, options, cancellationToken);

        var searchSkipped = paths.Count > options.MaximumGreedyPathCount;
        var order = searchSkipped
            ? identityOrder
            : BuildGreedyOrder(paths, options.StartPointKnots,
                xMillimetersPerKnot, yMillimetersPerKnot, cancellationToken);

        var best = Measure(paths, order, options.StartPointKnots,
            xMillimetersPerKnot, yMillimetersPerKnot, options, cancellationToken);
        if (best.ProductionTimeSeconds + 1e-9 >= before.ProductionTimeSeconds)
        {
            // Greedy construction can be worse than the user's input order. Start local
            // search from the original route instead of skipping 2-opt completely.
            order = identityOrder;
            best = before;
        }

        var twoOptApplied = false;
        if (paths.Count >= 3 && paths.Count <= options.TwoOptPathLimit)
        {
            for (var pass = 0; pass < options.TwoOptPasses; pass++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var improvedThisPass = false;
                for (var first = 0; first < order.Length - 1; first++)
                for (var last = first + 1; last < order.Length; last++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var candidateOrder = (int[])order.Clone();
                    Array.Reverse(candidateOrder, first, last - first + 1);
                    var candidate = Measure(paths, candidateOrder, options.StartPointKnots,
                        xMillimetersPerKnot, yMillimetersPerKnot, options, cancellationToken);
                    if (candidate.ProductionTimeSeconds + 1e-9 >= best.ProductionTimeSeconds) continue;
                    order = candidateOrder;
                    best = candidate;
                    improvedThisPass = true;
                    twoOptApplied = true;
                }

                if (!improvedThisPass) break;
            }
        }

        var threeOptApplied = false;
        if (options.ThreeOptPasses > 0 &&
            paths.Count >= 4 &&
            paths.Count <= options.ThreeOptPathLimit)
        {
            for (var pass = 0; pass < options.ThreeOptPasses; pass++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var improvedThisPass = false;
                for (var first = 0; first < order.Length - 3; first++)
                for (var middle = first + 1; middle < order.Length - 2; middle++)
                for (var last = middle + 1; last < order.Length - 1; last++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    for (var mode = 1; mode <= 7; mode++)
                    {
                        var candidateOrder = BuildThreeOptCandidate(order, first, middle, last, mode);
                        var candidate = Measure(paths, candidateOrder, options.StartPointKnots,
                            xMillimetersPerKnot, yMillimetersPerKnot, options, cancellationToken);
                        if (candidate.ProductionTimeSeconds + 1e-9 >= best.ProductionTimeSeconds) continue;
                        order = candidateOrder;
                        best = candidate;
                        improvedThisPass = true;
                        threeOptApplied = true;
                    }
                }

                if (!improvedThisPass) break;
            }
        }

        var orOptApplied = false;
        if (options.OrOptPasses > 0 &&
            paths.Count >= 3 &&
            paths.Count <= options.OrOptPathLimit)
        {
            for (var pass = 0; pass < options.OrOptPasses; pass++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var improvedThisPass = false;
                for (var segmentStart = 0; segmentStart < order.Length; segmentStart++)
                {
                    for (var segmentLength = 1; segmentLength <= Math.Min(3, order.Length - segmentStart); segmentLength++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var remaining = order.ToList();
                        var segment = remaining.GetRange(segmentStart, segmentLength);
                        remaining.RemoveRange(segmentStart, segmentLength);

                        for (var insertionIndex = 0; insertionIndex <= remaining.Count; insertionIndex++)
                        {
                            if (insertionIndex == segmentStart) continue;
                            for (var reverse = 0; reverse < 2; reverse++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                var candidateOrder = new List<int>(order.Length);
                                candidateOrder.AddRange(remaining.Take(insertionIndex));
                                candidateOrder.AddRange(reverse == 0 ? segment : segment.AsEnumerable().Reverse());
                                candidateOrder.AddRange(remaining.Skip(insertionIndex));
                                var candidate = Measure(paths, candidateOrder, options.StartPointKnots,
                                    xMillimetersPerKnot, yMillimetersPerKnot, options, cancellationToken);
                                if (candidate.ProductionTimeSeconds + 1e-9 >= best.ProductionTimeSeconds) continue;
                                order = candidateOrder.ToArray();
                                best = candidate;
                                improvedThisPass = true;
                                orOptApplied = true;
                                break;
                            }
                            if (improvedThisPass) break;
                        }
                        if (improvedThisPass) break;
                    }
                    if (improvedThisPass) break;
                }

                if (!improvedThisPass) break;
            }
        }

        var orderingApplied = best.ProductionTimeSeconds + 1e-9 < before.ProductionTimeSeconds;
        var percentage = before.ProductionTimeSeconds <= 0
            ? 0
            : Math.Max(0, (before.ProductionTimeSeconds - best.ProductionTimeSeconds) /
                         before.ProductionTimeSeconds * 100);

        return new CarpetToolpathOptimizationResult(
            best.OrientedPaths,
            before.TravelLengthMm,
            best.TravelLengthMm,
            best.StitchingLengthMm,
            before.ProductionTimeSeconds,
            best.ProductionTimeSeconds,
            percentage,
            orderingApplied,
            twoOptApplied,
            threeOptApplied,
            searchSkipped,
            orOptApplied);
    }

    private static int[] BuildThreeOptCandidate(
        IReadOnlyList<int> order,
        int first,
        int middle,
        int last,
        int mode)
    {
        var prefix = order.Take(first + 1);
        var firstSegment = order.Skip(first + 1).Take(middle - first);
        var secondSegment = order.Skip(middle + 1).Take(last - middle);
        var suffix = order.Skip(last + 1);

        IEnumerable<int> Reverse(IEnumerable<int> segment) => segment.Reverse();
        IEnumerable<int> candidate = mode switch
        {
            1 => prefix.Concat(Reverse(firstSegment)).Concat(secondSegment).Concat(suffix),
            2 => prefix.Concat(firstSegment).Concat(Reverse(secondSegment)).Concat(suffix),
            3 => prefix.Concat(Reverse(firstSegment)).Concat(Reverse(secondSegment)).Concat(suffix),
            4 => prefix.Concat(secondSegment).Concat(firstSegment).Concat(suffix),
            5 => prefix.Concat(Reverse(secondSegment)).Concat(firstSegment).Concat(suffix),
            6 => prefix.Concat(secondSegment).Concat(Reverse(firstSegment)).Concat(suffix),
            7 => prefix.Concat(Reverse(secondSegment)).Concat(Reverse(firstSegment)).Concat(suffix),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
        return candidate.ToArray();
    }

    private static void ValidateOptions(CarpetToolpathOptimizationOptions options)
    {
        if (!double.IsFinite(options.StitchSpeedMmPerSecond) || options.StitchSpeedMmPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(options.StitchSpeedMmPerSecond));
        if (!double.IsFinite(options.TravelSpeedMmPerSecond) || options.TravelSpeedMmPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(options.TravelSpeedMmPerSecond));
        if (options.TwoOptPasses is < 0 or > 5)
            throw new ArgumentOutOfRangeException(nameof(options.TwoOptPasses));
        if (options.TwoOptPathLimit is < 1 or > 512)
            throw new ArgumentOutOfRangeException(nameof(options.TwoOptPathLimit));
        if (options.ThreeOptPasses is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(options.ThreeOptPasses));
        if (options.ThreeOptPathLimit is < 4 or > 64)
            throw new ArgumentOutOfRangeException(nameof(options.ThreeOptPathLimit));
        if (options.MaximumGreedyPathCount is < 1 or > 10000)
            throw new ArgumentOutOfRangeException(nameof(options.MaximumGreedyPathCount));
        if (options.OrOptPasses is < 0 or > 3)
            throw new ArgumentOutOfRangeException(nameof(options.OrOptPasses));
        if (options.OrOptPathLimit is < 3 or > 128)
            throw new ArgumentOutOfRangeException(nameof(options.OrOptPathLimit));
        if (!double.IsFinite(options.StartPointKnots.X) || !double.IsFinite(options.StartPointKnots.Y))
            throw new ArgumentOutOfRangeException(nameof(options.StartPointKnots));
    }

    private static int[] BuildGreedyOrder(
        IReadOnlyList<CarpetVectorPath> paths,
        CarpetVectorPoint start,
        double xScale,
        double yScale,
        CancellationToken cancellationToken)
    {
        var remaining = new bool[paths.Count];
        Array.Fill(remaining, true);
        var order = new int[paths.Count];
        var current = start;

        for (var step = 0; step < paths.Count; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bestIndex = -1;
            var bestDistance = double.PositiveInfinity;
            for (var index = 0; index < paths.Count; index++)
            {
                if (!remaining[index]) continue;
                var distance = DistanceToEntry(paths[index], current, xScale, yScale);
                if (distance + 1e-9 < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = index;
                }
            }

            if (bestIndex < 0) throw new InvalidOperationException("The path ordering search lost a remaining path.");
            order[step] = bestIndex;
            remaining[bestIndex] = false;
            current = OrientPath(paths[bestIndex], current, xScale, yScale).Points[^1];
        }

        return order;
    }

    private static double DistanceToEntry(CarpetVectorPath path, CarpetVectorPoint current,
        double xScale, double yScale)
    {
        var points = path.Points;
        if (path.IsClosed)
        {
            var uniqueCount = points.Count > 1 && points[0] == points[^1] ? points.Count - 1 : points.Count;
            var best = double.PositiveInfinity;
            for (var index = 0; index < uniqueCount; index++)
                best = Math.Min(best, Distance(current, points[index], xScale, yScale));
            return best;
        }

        return Math.Min(
            Distance(current, points[0], xScale, yScale),
            Distance(current, points[^1], xScale, yScale));
    }

    private static RouteMeasurement Measure(
        IReadOnlyList<CarpetVectorPath> paths,
        IReadOnlyList<int> order,
        CarpetVectorPoint start,
        double xScale,
        double yScale,
        CarpetToolpathOptimizationOptions options,
        CancellationToken cancellationToken)
    {
        var oriented = new List<CarpetVectorPath>(order.Count);
        var current = start;
        var travelLength = 0d;
        var stitchingLength = 0d;

        foreach (var index in order)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = OrientPath(paths[index], current, xScale, yScale);
            var first = path.Points[0];
            travelLength += Distance(current, first, xScale, yScale);
            stitchingLength += GetLengthMm(path, xScale, yScale);
            current = path.Points[^1];
            oriented.Add(path);
        }

        var productionTime =
            stitchingLength / options.StitchSpeedMmPerSecond +
            travelLength / options.TravelSpeedMmPerSecond;
        return new RouteMeasurement(oriented.AsReadOnly(), travelLength, stitchingLength, productionTime);
    }

    private static CarpetVectorPath OrientPath(
        CarpetVectorPath path,
        CarpetVectorPoint current,
        double xScale,
        double yScale)
    {
        var source = path.Points;
        if (path.IsClosed)
        {
            var uniqueCount = source.Count > 1 && source[0] == source[^1] ? source.Count - 1 : source.Count;
            var bestIndex = 0;
            var bestDistance = double.PositiveInfinity;
            for (var index = 0; index < uniqueCount; index++)
            {
                var distance = Distance(current, source[index], xScale, yScale);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = index;
                }
            }

            var rotated = new List<CarpetVectorPoint>(uniqueCount + 1);
            for (var offset = 0; offset < uniqueCount; offset++)
                rotated.Add(source[(bestIndex + offset) % uniqueCount]);
            rotated.Add(rotated[0]);
            return new CarpetVectorPath(path.PaletteIndex, path.Kind, true, rotated);
        }

        var reverse = Distance(current, source[^1], xScale, yScale) <
                      Distance(current, source[0], xScale, yScale);
        return new CarpetVectorPath(path.PaletteIndex, path.Kind, false,
            reverse ? source.Reverse() : source);
    }

    private static double GetLengthMm(CarpetVectorPath path, double xScale, double yScale)
    {
        var length = 0d;
        for (var index = 1; index < path.Points.Count; index++)
            length += Distance(path.Points[index - 1], path.Points[index], xScale, yScale);
        return length;
    }

    private static double Distance(CarpetVectorPoint first, CarpetVectorPoint second,
        double xScale, double yScale)
    {
        var dx = (second.X - first.X) * xScale;
        var dy = (second.Y - first.Y) * yScale;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
