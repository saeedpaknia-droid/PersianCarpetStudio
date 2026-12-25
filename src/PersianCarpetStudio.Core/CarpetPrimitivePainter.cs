namespace PersianCarpetStudio.Core;

/// <summary>
/// Draws deterministic geometric primitives on indexed knot maps.
/// All operations return a new grid and can mirror the completed primitive.
/// </summary>
public static class CarpetPrimitivePainter
{
    public static KnotGrid DrawLine(
        KnotGrid source, int startX, int startY, int endX, int endY,
        int paletteIndex, int paletteCount,
        CarpetSymmetryAxes symmetry = CarpetSymmetryAxes.None)
    {
        Validate(source, startX, startY, endX, endY, paletteIndex, paletteCount);
        return CarpetSymmetryPainter.ApplyStroke(source,
            RasterLine(startX, startY, endX, endY), paletteIndex, paletteCount, symmetry);
    }

    public static KnotGrid DrawRectangle(
        KnotGrid source, int firstX, int firstY, int secondX, int secondY,
        int paletteIndex, int paletteCount, bool filled = false,
        CarpetSymmetryAxes symmetry = CarpetSymmetryAxes.None)
    {
        Validate(source, firstX, firstY, secondX, secondY, paletteIndex, paletteCount);
        var left = Math.Min(firstX, secondX);
        var right = Math.Max(firstX, secondX);
        var top = Math.Min(firstY, secondY);
        var bottom = Math.Max(firstY, secondY);
        var points = new List<(int X, int Y)>();
        if (filled)
        {
            for (var y = top; y <= bottom; y++)
            for (var x = left; x <= right; x++)
                points.Add((x, y));
        }
        else
        {
            points.AddRange(RasterLine(left, top, right, top));
            points.AddRange(RasterLine(right, top, right, bottom));
            points.AddRange(RasterLine(right, bottom, left, bottom));
            points.AddRange(RasterLine(left, bottom, left, top));
        }
        return CarpetSymmetryPainter.ApplyStroke(source, points, paletteIndex, paletteCount, symmetry);
    }

    public static KnotGrid DrawEllipse(
        KnotGrid source, int firstX, int firstY, int secondX, int secondY,
        int paletteIndex, int paletteCount, bool filled = false,
        CarpetSymmetryAxes symmetry = CarpetSymmetryAxes.None)
    {
        Validate(source, firstX, firstY, secondX, secondY, paletteIndex, paletteCount);
        var left = Math.Min(firstX, secondX);
        var right = Math.Max(firstX, secondX);
        var top = Math.Min(firstY, secondY);
        var bottom = Math.Max(firstY, secondY);
        var centerX = (left + right) / 2.0;
        var centerY = (top + bottom) / 2.0;
        var radiusX = (right - left) / 2.0;
        var radiusY = (bottom - top) / 2.0;
        var points = new List<(int X, int Y)>();

        if (radiusX == 0 || radiusY == 0)
        {
            points.AddRange(RasterLine(left, top, right, bottom));
        }
        else if (filled)
        {
            for (var y = top; y <= bottom; y++)
            for (var x = left; x <= right; x++)
            {
                var dx = (x - centerX) / radiusX;
                var dy = (y - centerY) / radiusY;
                if ((dx * dx) + (dy * dy) <= 1.0000001)
                    points.Add((x, y));
            }
        }
        else
        {
            var samples = Math.Clamp((int)Math.Ceiling(2 * Math.PI * Math.Max(radiusX, radiusY) * 4), 16, 1_000_000);
            (int X, int Y)? previous = null;
            for (var i = 0; i <= samples; i++)
            {
                var angle = 2 * Math.PI * i / samples;
                var point = (
                    X: (int)Math.Round(centerX + radiusX * Math.Cos(angle)),
                    Y: (int)Math.Round(centerY + radiusY * Math.Sin(angle)));
                if (previous is { } prior)
                    points.AddRange(RasterLine(prior.X, prior.Y, point.X, point.Y));
                else
                    points.Add(point);
                previous = point;
            }
        }

        return CarpetSymmetryPainter.ApplyStroke(source, points, paletteIndex, paletteCount, symmetry);
    }

    private static void Validate(KnotGrid source, int x1, int y1, int x2, int y2,
        int paletteIndex, int paletteCount)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount ||
            (uint)paletteIndex >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if ((uint)x1 >= (uint)source.Width || (uint)x2 >= (uint)source.Width ||
            (uint)y1 >= (uint)source.Height || (uint)y2 >= (uint)source.Height)
            throw new ArgumentOutOfRangeException(nameof(x1), "Primitive bounds must lie inside the knot map.");
    }

    private static IEnumerable<(int X, int Y)> RasterLine(int x0, int y0, int x1, int y1)
    {
        var dx = Math.Abs(x1 - x0);
        var sx = x0 < x1 ? 1 : -1;
        var dy = -Math.Abs(y1 - y0);
        var sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;
        while (true)
        {
            yield return (x0, y0);
            if (x0 == x1 && y0 == y1) yield break;
            var twiceError = 2 * error;
            if (twiceError >= dy) { error += dy; x0 += sx; }
            if (twiceError <= dx) { error += dx; y0 += sy; }
        }
    }
}
