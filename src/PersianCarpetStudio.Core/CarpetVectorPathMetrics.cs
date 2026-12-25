namespace PersianCarpetStudio.Core;

public sealed record CarpetVectorPathMetric(
    int PathIndex,
    int PaletteIndex,
    CarpetVectorPathKind Kind,
    bool IsClosed,
    int PointCount,
    double LengthKnots,
    double LengthMillimeters,
    double SignedAreaSquareMillimeters,
    double MinimumX,
    double MinimumY,
    double MaximumX,
    double MaximumY);

public sealed record CarpetVectorPathMetricsResult(
    IReadOnlyList<CarpetVectorPathMetric> Paths,
    double TotalLengthMillimeters,
    double TotalClosedAreaSquareMillimeters,
    int ClosedPathCount,
    int OpenPathCount);

/// <summary>Physical measurement report for vector paths using the document knot density.</summary>
public static class CarpetVectorPathMetrics
{
    public static CarpetVectorPathMetricsResult Analyze(
        IEnumerable<CarpetVectorPath> paths,
        CarpetDensity density)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(density);

        var horizontalMmPerKnot = 70d / density.Horizontal;
        var verticalMmPerKnot = 70d / density.Vertical;
        var result = new List<CarpetVectorPathMetric>();
        var index = 0;
        foreach (var path in paths)
        {
            ArgumentNullException.ThrowIfNull(path);
            var points = path.Points;
            var lengthKnots = path.Length;
            var lengthMm = 0d;
            for (var pointIndex = 1; pointIndex < points.Count; pointIndex++)
            {
                var dx = (points[pointIndex].X - points[pointIndex - 1].X) * horizontalMmPerKnot;
                var dy = (points[pointIndex].Y - points[pointIndex - 1].Y) * verticalMmPerKnot;
                lengthMm += Math.Sqrt(dx * dx + dy * dy);
            }

            var signedAreaMm = path.SignedArea * horizontalMmPerKnot * verticalMmPerKnot;
            result.Add(new CarpetVectorPathMetric(
                index++, path.PaletteIndex, path.Kind, path.IsClosed, points.Count,
                lengthKnots, lengthMm, signedAreaMm,
                points.Min(point => point.X), points.Min(point => point.Y),
                points.Max(point => point.X), points.Max(point => point.Y)));
        }

        var readOnly = result.AsReadOnly();
        return new CarpetVectorPathMetricsResult(
            readOnly,
            result.Sum(metric => metric.LengthMillimeters),
            result.Where(metric => metric.IsClosed).Sum(metric => Math.Abs(metric.SignedAreaSquareMillimeters)),
            result.Count(metric => metric.IsClosed),
            result.Count(metric => !metric.IsClosed));
    }
}
