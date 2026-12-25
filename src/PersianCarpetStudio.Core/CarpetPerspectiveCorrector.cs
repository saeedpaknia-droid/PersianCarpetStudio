namespace PersianCarpetStudio.Core;

public readonly record struct CarpetPerspectiveCorners(
    CarpetVectorPoint TopLeft,
    CarpetVectorPoint TopRight,
    CarpetVectorPoint BottomRight,
    CarpetVectorPoint BottomLeft);

/// <summary>
/// Rectifies a quadrilateral knot map using a projective homography and nearest-neighbor
/// indexed sampling. Palette indices are preserved exactly; no RGB interpolation occurs.
/// </summary>
public static class CarpetPerspectiveCorrector
{
    private readonly record struct Homography(double[] Values)
    {
        public CarpetVectorPoint Transform(CarpetVectorPoint point)
        {
            var h = Values;
            var denominator = h[6] * point.X + h[7] * point.Y + 1;
            if (!double.IsFinite(denominator) || Math.Abs(denominator) < 1e-12)
                throw new InvalidOperationException("Perspective transform reached a singular point.");
            var x = (h[0] * point.X + h[1] * point.Y + h[2]) / denominator;
            var y = (h[3] * point.X + h[4] * point.Y + h[5]) / denominator;
            if (!double.IsFinite(x) || !double.IsFinite(y))
                throw new InvalidOperationException("Perspective transform produced non-finite coordinates.");
            return new CarpetVectorPoint(x, y);
        }
    }

    public static CarpetDocument Correct(
        CarpetDocument source,
        CarpetPerspectiveCorners corners,
        int outputWidth,
        int outputHeight,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (outputWidth <= 0) throw new ArgumentOutOfRangeException(nameof(outputWidth));
        if (outputHeight <= 0) throw new ArgumentOutOfRangeException(nameof(outputHeight));

        var sourceCorners = new[]
        {
            corners.TopLeft, corners.TopRight, corners.BottomRight, corners.BottomLeft
        };
        ValidateQuadrilateral(sourceCorners, source.Grid.Width, source.Grid.Height);

        var unitCorners = new[]
        {
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(1, 0),
            new CarpetVectorPoint(1, 1),
            new CarpetVectorPoint(0, 1)
        };
        var unitToSource = SolveHomography(unitCorners, sourceCorners);
        var sourceToUnit = SolveHomography(sourceCorners, unitCorners);

        var output = new KnotGrid(outputWidth, outputHeight);
        for (var y = 0; y < outputHeight; y++)
        for (var x = 0; x < outputWidth; x++)
        {
            if (((y * outputWidth + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var normalized = new CarpetVectorPoint((x + 0.5) / outputWidth, (y + 0.5) / outputHeight);
            var sourcePoint = unitToSource.Transform(normalized);
            var sourceX = Math.Clamp((int)Math.Floor(sourcePoint.X), 0, source.Grid.Width - 1);
            var sourceY = Math.Clamp((int)Math.Floor(sourcePoint.Y), 0, source.Grid.Height - 1);
            output.SetColorIndex(x, y, source.Grid.GetColorIndex(sourceX, sourceY));
        }

        var sourceWidth = (Distance(corners.TopLeft, corners.TopRight) +
                           Distance(corners.BottomLeft, corners.BottomRight)) / 2d;
        var sourceHeight = (Distance(corners.TopLeft, corners.BottomLeft) +
                            Distance(corners.TopRight, corners.BottomRight)) / 2d;
        if (sourceWidth <= 1e-9 || sourceHeight <= 1e-9)
            throw new ArgumentException("Perspective quadrilateral has no usable physical area.", nameof(corners));

        var density = new CarpetDensity(
            outputWidth * source.Density.Horizontal / sourceWidth,
            outputHeight * source.Density.Vertical / sourceHeight);

        var regions = MapRegions(source.Regions, sourceToUnit, outputWidth, outputHeight);
        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetDocument(source.Name, output, source.Palette, density,
            regions, source.YarnProfiles, source.YarnStockMovements);
    }

    private static IReadOnlyList<CarpetRegion> MapRegions(
        IReadOnlyList<CarpetRegion> sourceRegions,
        Homography sourceToUnit,
        int outputWidth,
        int outputHeight)
    {
        var regions = new List<CarpetRegion>(sourceRegions.Count);
        foreach (var region in sourceRegions)
        {
            var corners = new[]
            {
                new CarpetVectorPoint(region.X, region.Y),
                new CarpetVectorPoint(region.RightExclusive, region.Y),
                new CarpetVectorPoint(region.RightExclusive, region.BottomExclusive),
                new CarpetVectorPoint(region.X, region.BottomExclusive)
            }.Select(sourceToUnit.Transform).ToArray();

            var minX = Math.Clamp(corners.Min(point => point.X), 0, 1);
            var minY = Math.Clamp(corners.Min(point => point.Y), 0, 1);
            var maxX = Math.Clamp(corners.Max(point => point.X), 0, 1);
            var maxY = Math.Clamp(corners.Max(point => point.Y), 0, 1);
            var left = Math.Clamp((int)Math.Floor(minX * outputWidth), 0, outputWidth);
            var top = Math.Clamp((int)Math.Floor(minY * outputHeight), 0, outputHeight);
            var right = Math.Clamp((int)Math.Ceiling(maxX * outputWidth), 0, outputWidth);
            var bottom = Math.Clamp((int)Math.Ceiling(maxY * outputHeight), 0, outputHeight);
            if (right <= left || bottom <= top) continue;
            regions.Add(new CarpetRegion(region.Name, region.Kind, left, top,
                right - left, bottom - top, region.ResizePolicy));
        }

        return regions.AsReadOnly();
    }

    private static void ValidateQuadrilateral(
        IReadOnlyList<CarpetVectorPoint> points,
        int width,
        int height)
    {
        foreach (var point in points)
        {
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y) ||
                point.X < 0 || point.Y < 0 || point.X > width || point.Y > height)
                throw new ArgumentException("Perspective corners must be finite and inside the source knot map.");
        }

        var sign = 0;
        for (var index = 0; index < 4; index++)
        {
            var a = points[index];
            var b = points[(index + 1) % 4];
            var c = points[(index + 2) % 4];
            if (Distance(a, b) < 1e-6)
                throw new ArgumentException("Perspective corners must be distinct.");
            var cross = Cross(a, b, c);
            if (Math.Abs(cross) < 1e-6)
                throw new ArgumentException("Perspective quadrilateral must be strictly convex.");
            var currentSign = Math.Sign(cross);
            if (sign != 0 && currentSign != sign)
                throw new ArgumentException("Perspective corners must form a convex quadrilateral in TL, TR, BR, BL order.");
            sign = currentSign;
        }
    }

    private static Homography SolveHomography(
        IReadOnlyList<CarpetVectorPoint> source,
        IReadOnlyList<CarpetVectorPoint> target)
    {
        var matrix = new double[8, 9];
        for (var index = 0; index < 4; index++)
        {
            var x = source[index].X;
            var y = source[index].Y;
            var u = target[index].X;
            var v = target[index].Y;
            var rowX = index * 2;
            var rowY = rowX + 1;

            matrix[rowX, 0] = x;
            matrix[rowX, 1] = y;
            matrix[rowX, 2] = 1;
            matrix[rowX, 6] = -u * x;
            matrix[rowX, 7] = -u * y;
            matrix[rowX, 8] = u;

            matrix[rowY, 3] = x;
            matrix[rowY, 4] = y;
            matrix[rowY, 5] = 1;
            matrix[rowY, 6] = -v * x;
            matrix[rowY, 7] = -v * y;
            matrix[rowY, 8] = v;
        }

        for (var pivot = 0; pivot < 8; pivot++)
        {
            var bestRow = pivot;
            var bestMagnitude = Math.Abs(matrix[pivot, pivot]);
            for (var row = pivot + 1; row < 8; row++)
            {
                var magnitude = Math.Abs(matrix[row, pivot]);
                if (magnitude > bestMagnitude)
                {
                    bestMagnitude = magnitude;
                    bestRow = row;
                }
            }

            if (bestMagnitude < 1e-12)
                throw new ArgumentException("Perspective quadrilateral produces a singular homography.");
            if (bestRow != pivot)
            {
                for (var column = pivot; column <= 8; column++)
                    (matrix[pivot, column], matrix[bestRow, column]) =
                        (matrix[bestRow, column], matrix[pivot, column]);
            }

            var divisor = matrix[pivot, pivot];
            for (var column = pivot; column <= 8; column++)
                matrix[pivot, column] /= divisor;

            for (var row = 0; row < 8; row++)
            {
                if (row == pivot) continue;
                var factor = matrix[row, pivot];
                for (var column = pivot; column <= 8; column++)
                    matrix[row, column] -= factor * matrix[pivot, column];
            }
        }

        var values = new double[8];
        for (var index = 0; index < 8; index++)
            values[index] = matrix[index, 8];
        return new Homography(values);
    }

    private static double Distance(CarpetVectorPoint a, CarpetVectorPoint b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static double Cross(CarpetVectorPoint a, CarpetVectorPoint b, CarpetVectorPoint c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
}
