namespace PersianCarpetStudio.Core;

/// <summary>Rasterizes cubic Bezier curves onto a knot grid using integer palette indices.</summary>
public static class CarpetCurvePainter
{
    public static KnotGrid DrawCubicBezier(
        KnotGrid source,
        (double X, double Y) start,
        (double X, double Y) control1,
        (double X, double Y) control2,
        (double X, double Y) end,
        int paletteIndex,
        int paletteCount,
        CarpetSymmetryAxes symmetry = CarpetSymmetryAxes.None)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (paletteCount < 1 || paletteIndex < 0 || paletteIndex >= paletteCount)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));

        var points = new[] { start, control1, control2, end };
        foreach (var point in points)
        {
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y) ||
                point.X < 0 || point.X > source.Width - 1 ||
                point.Y < 0 || point.Y > source.Height - 1)
                throw new ArgumentOutOfRangeException(nameof(start), "Bezier control points must be finite and inside the knot map.");
        }

        var controlLength = Distance(start, control1) + Distance(control1, control2) + Distance(control2, end);
        var steps = Math.Clamp((int)Math.Ceiling(controlLength * 4), 1, 1_000_000);
        var stroke = new HashSet<(int X, int Y)>();
        (int X, int Y)? previous = null;
        for (var i = 0; i <= steps; i++)
        {
            var t = (double)i / steps;
            var u = 1 - t;
            var x = u * u * u * start.X + 3 * u * u * t * control1.X +
                    3 * u * t * t * control2.X + t * t * t * end.X;
            var y = u * u * u * start.Y + 3 * u * u * t * control1.Y +
                    3 * u * t * t * control2.Y + t * t * t * end.Y;
            var current = ((int)Math.Round(x, MidpointRounding.AwayFromZero),
                           (int)Math.Round(y, MidpointRounding.AwayFromZero));
            if (previous is { } last) AddLine(stroke, last, current);
            else stroke.Add(current);
            previous = current;
        }

        return CarpetSymmetryPainter.ApplyStroke(source, stroke, paletteIndex, paletteCount, symmetry);
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static void AddLine(HashSet<(int X, int Y)> points, (int X, int Y) start, (int X, int Y) end)
    {
        var x = start.X;
        var y = start.Y;
        var dx = Math.Abs(end.X - x);
        var sx = x < end.X ? 1 : -1;
        var dy = -Math.Abs(end.Y - y);
        var sy = y < end.Y ? 1 : -1;
        var error = dx + dy;
        while (true)
        {
            points.Add((x, y));
            if (x == end.X && y == end.Y) break;
            var twice = 2 * error;
            if (twice >= dy) { error += dy; x += sx; }
            if (twice <= dx) { error += dx; y += sy; }
        }
    }
}
