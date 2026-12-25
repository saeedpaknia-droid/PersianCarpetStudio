namespace PersianCarpetStudio.Core;

public readonly record struct CarpetSelectionPoint(double X, double Y);

public sealed record CarpetPolygonSelection(
    int Width,
    int Height,
    int KnotCount,
    int MinimumX,
    int MinimumY,
    int MaximumX,
    int MaximumY,
    IReadOnlyList<int> KnotIndices);

/// <summary>Polygon/lasso selection over knot-center coordinates.</summary>
public static class CarpetPolygonSelector
{
    public static CarpetPolygonSelection Select(
        KnotGrid source,
        IReadOnlyList<CarpetSelectionPoint> polygon,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(polygon);
        if (polygon.Count is < 3 or > 4096)
            throw new ArgumentOutOfRangeException(nameof(polygon), "چندضلعی باید بین ۳ تا ۴۰۹۶ رأس داشته باشد.");
        foreach (var point in polygon)
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y) ||
                point.X < 0 || point.Y < 0 ||
                point.X > source.Width - 1 || point.Y > source.Height - 1)
                throw new ArgumentOutOfRangeException(nameof(polygon), "تمام رأس‌ها باید داخل محدودهٔ نقشه باشند.");

        var minX = Math.Max(0, (int)Math.Floor(polygon.Min(p => p.X)));
        var minY = Math.Max(0, (int)Math.Floor(polygon.Min(p => p.Y)));
        var maxX = Math.Min(source.Width - 1, (int)Math.Ceiling(polygon.Max(p => p.X)));
        var maxY = Math.Min(source.Height - 1, (int)Math.Ceiling(polygon.Max(p => p.Y)));
        var selected = new List<int>();

        for (var y = minY; y <= maxY; y++)
        for (var x = minX; x <= maxX; x++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ContainsOrTouchesBoundary(polygon, x, y))
                selected.Add(y * source.Width + x);
        }

        return new CarpetPolygonSelection(source.Width, source.Height, selected.Count,
            minX, minY, maxX, maxY, selected.AsReadOnly());
    }

    public static KnotGrid Replace(KnotGrid source, CarpetPolygonSelection selection, int paletteIndex)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selection);
        if (source.Width != selection.Width || source.Height != selection.Height)
            throw new ArgumentException("ابعاد نقشه با انتخاب چندضلعی یکسان نیست.", nameof(selection));
        if (paletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        var selected = new bool[checked(source.Width * source.Height)];
        foreach (var index in selection.KnotIndices)
        {
            if ((uint)index >= (uint)selected.Length)
                throw new ArgumentException("انتخاب شامل اندیس خارج از نقشه است.", nameof(selection));
            selected[index] = true;
        }

        var output = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var index = y * source.Width + x;
            output.SetColorIndex(x, y, selected[index] ? paletteIndex : source.GetColorIndex(x, y));
        }
        return output;
    }

    private static bool ContainsOrTouchesBoundary(
        IReadOnlyList<CarpetSelectionPoint> polygon, double x, double y)
    {
        var inside = false;
        for (var i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
        {
            var a = polygon[j];
            var b = polygon[i];
            if (OnSegment(a, b, x, y))
                return true;
            if ((a.Y > y) != (b.Y > y) &&
                x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }
        return inside;
    }

    private static bool OnSegment(CarpetSelectionPoint a, CarpetSelectionPoint b, double x, double y)
    {
        const double epsilon = 1e-9;
        var cross = (x - a.X) * (b.Y - a.Y) - (y - a.Y) * (b.X - a.X);
        if (Math.Abs(cross) > epsilon) return false;
        return x >= Math.Min(a.X, b.X) - epsilon && x <= Math.Max(a.X, b.X) + epsilon &&
               y >= Math.Min(a.Y, b.Y) - epsilon && y <= Math.Max(a.Y, b.Y) + epsilon;
    }
}
