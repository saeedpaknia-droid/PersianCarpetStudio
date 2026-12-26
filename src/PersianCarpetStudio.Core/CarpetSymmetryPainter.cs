namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetSymmetryAxes
{
    None = 0,
    Vertical = 1,
    Horizontal = 2,
    MainDiagonal = 4,
    AntiDiagonal = 8
}

/// <summary>
/// Applies a knot-level drawing stroke to a copied map and mirrors every stroke knot
/// across the selected center axes. Diagonal symmetry is available on square maps.
/// </summary>
public static class CarpetSymmetryPainter
{
    public static KnotGrid ApplyStroke(
        KnotGrid source,
        IEnumerable<(int X, int Y)> stroke,
        int paletteIndex,
        int paletteCount,
        CarpetSymmetryAxes axes)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(stroke);
        if (paletteCount < 1 || paletteIndex < 0 || paletteIndex >= paletteCount)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));
        if ((axes & ~(CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal |
                      CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)) != 0)
            throw new ArgumentOutOfRangeException(nameof(axes));
        if ((axes & (CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)) != 0 &&
            source.Width != source.Height)
            throw new ArgumentException("Diagonal symmetry requires a square knot map.", nameof(axes));

        var points = stroke.ToArray();
        if (points.Length == 0) throw new ArgumentException("The drawing stroke is empty.", nameof(stroke));
        foreach (var point in points)
        {
            if ((uint)point.X >= (uint)source.Width || (uint)point.Y >= (uint)source.Height)
                throw new ArgumentOutOfRangeException(nameof(stroke), "Stroke points must be inside the knot map.");
        }
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            if (source.GetColorIndex(x, y) >= paletteCount)
                throw new ArgumentException("The source map contains a palette index outside the active palette.", nameof(source));

        var result = new KnotGrid(source.Width, source.Height);
        var cells = source.ToArray();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            result.SetColorIndex(x, y, cells[y * source.Width + x]);

        foreach (var point in points)
        {
            var pending = new HashSet<(int X, int Y)> { point };
            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var current in pending.ToArray())
                {
                    if (axes.HasFlag(CarpetSymmetryAxes.Vertical))
                        changed |= pending.Add((source.Width - 1 - current.X, current.Y));
                    if (axes.HasFlag(CarpetSymmetryAxes.Horizontal))
                        changed |= pending.Add((current.X, source.Height - 1 - current.Y));
                    if (axes.HasFlag(CarpetSymmetryAxes.MainDiagonal))
                        changed |= pending.Add((current.Y, current.X));
                    if (axes.HasFlag(CarpetSymmetryAxes.AntiDiagonal))
                        changed |= pending.Add((source.Width - 1 - current.Y, source.Height - 1 - current.X));
                }
            }
            foreach (var mirrored in pending)
                result.SetColorIndex(mirrored.X, mirrored.Y, paletteIndex);
        }
        return result;
    }
}
