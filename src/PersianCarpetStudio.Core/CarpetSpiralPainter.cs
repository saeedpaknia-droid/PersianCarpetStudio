namespace PersianCarpetStudio.Core;

/// <summary>
/// Rasterizes an Archimedean spiral onto a copied knot grid. The brush is a circular
/// knot-radius stamp; optional symmetry is applied after the base stroke is rasterized.
/// </summary>
public static class CarpetSpiralPainter
{
    public static KnotGrid Draw(
        KnotGrid source,
        double centerX,
        double centerY,
        double turns,
        double startRadius,
        double endRadius,
        int paletteIndex,
        int paletteCount,
        bool clockwise = true,
        int brushRadius = 0,
        CarpetSymmetryAxes symmetryAxes = CarpetSymmetryAxes.None)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!double.IsFinite(centerX) || !double.IsFinite(centerY) ||
            centerX < 0 || centerX > source.Width - 1 ||
            centerY < 0 || centerY > source.Height - 1)
            throw new ArgumentOutOfRangeException(nameof(centerX), "The spiral center must be inside the knot grid.");
        if (!double.IsFinite(turns) || turns is <= 0 or > 64)
            throw new ArgumentOutOfRangeException(nameof(turns));
        if (!double.IsFinite(startRadius) || startRadius < 0)
            throw new ArgumentOutOfRangeException(nameof(startRadius));
        if (!double.IsFinite(endRadius) || endRadius <= startRadius)
            throw new ArgumentOutOfRangeException(nameof(endRadius));
        if ((uint)paletteIndex >= (uint)paletteCount || paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if (brushRadius is < 0 or > 20)
            throw new ArgumentOutOfRangeException(nameof(brushRadius));
        const CarpetSymmetryAxes allowedAxes = CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal |
            CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal;
        if ((symmetryAxes & ~allowedAxes) != 0)
            throw new ArgumentOutOfRangeException(nameof(symmetryAxes));
        if ((symmetryAxes & (CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)) != 0 &&
            source.Width != source.Height)
            throw new ArgumentException("Diagonal symmetry requires a square knot grid.", nameof(symmetryAxes));

        var maximumSafeRadius = Math.Min(
            Math.Min(centerX, source.Width - 1 - centerX),
            Math.Min(centerY, source.Height - 1 - centerY));
        if (endRadius > maximumSafeRadius + 1e-9)
            throw new ArgumentOutOfRangeException(nameof(endRadius),
                "The spiral radius must fit inside the map around its center.");

        var estimatedLength = 2 * Math.PI * turns * (startRadius + endRadius) / 2;
        var sampleCount = Math.Clamp((int)Math.Ceiling(estimatedLength * 4), 16, 1_000_000);
        var stroke = new List<(int X, int Y)>(Math.Min(sampleCount, 100_000));
        (int X, int Y)? previous = null;
        for (var sample = 0; sample <= sampleCount; sample++)
        {
            var t = sample / (double)sampleCount;
            var radius = startRadius + (endRadius - startRadius) * t;
            var angle = (clockwise ? 1 : -1) * 2 * Math.PI * turns * t;
            var x = (int)Math.Round(centerX + radius * Math.Cos(angle), MidpointRounding.AwayFromZero);
            var y = (int)Math.Round(centerY + radius * Math.Sin(angle), MidpointRounding.AwayFromZero);
            if (previous is { } previousPoint)
                AppendLine(stroke, previousPoint.X, previousPoint.Y, x, y);
            else
                stroke.Add((x, y));
            previous = (x, y);
        }

        var stamped = new HashSet<(int X, int Y)>();
        var outputStroke = new List<(int X, int Y)>();
        foreach (var (x, y) in stroke)
        {
            for (var dy = -brushRadius; dy <= brushRadius; dy++)
            for (var dx = -brushRadius; dx <= brushRadius; dx++)
            {
                if (dx * dx + dy * dy > brushRadius * brushRadius) continue;
                var point = (X: x + dx, Y: y + dy);
                if ((uint)point.X >= (uint)source.Width || (uint)point.Y >= (uint)source.Height)
                    continue;
                if (stamped.Add(point)) outputStroke.Add(point);
            }
        }

        var result = CarpetSymmetryPainter.ApplyStroke(source, outputStroke, paletteIndex, paletteCount, symmetryAxes);
        return result;
    }

    private static void AppendLine(List<(int X, int Y)> points, int x0, int y0, int x1, int y1)
    {
        var dx = Math.Abs(x1 - x0);
        var sx = x0 < x1 ? 1 : -1;
        var dy = -Math.Abs(y1 - y0);
        var sy = y0 < y1 ? 1 : -1;
        var error = dx + dy;
        while (true)
        {
            points.Add((x0, y0));
            if (x0 == x1 && y0 == y1) break;
            var twiceError = 2 * error;
            if (twiceError >= dy) { error += dy; x0 += sx; }
            if (twiceError <= dx) { error += dx; y0 += sy; }
        }
    }
}
