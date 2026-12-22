namespace PersianCarpetStudio.Core;

/// <summary>A rectangular inset band detected independently from editable rectangular regions.</summary>
/// <remarks>
/// The band describes a four-sided frame ring. It is metadata only and is not added to the
/// non-overlapping resize-region list, because nested frame rings are geometrically nested.
/// </remarks>
public sealed record CarpetFrameBandSuggestion(
    int Inset,
    int Thickness,
    double Confidence,
    string Evidence);

/// <summary>
/// Conservative knot-grid detector for secondary rectangular frame bands.
/// This is deterministic image analysis, not a trained semantic AI model.
/// </summary>
public static class CarpetFrameBandDetector
{
    public static IReadOnlyList<CarpetFrameBandSuggestion> Suggest(KnotGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var maxInset = Math.Min(grid.Width, grid.Height) / 3;
        if (grid.Width < 18 || grid.Height < 18 || maxInset < 2)
            return Array.Empty<CarpetFrameBandSuggestion>();

        var candidates = new List<CarpetFrameBandSuggestion>();
        var maxThickness = Math.Min(6, Math.Max(1, Math.Min(grid.Width, grid.Height) / 24));

        for (var thickness = 1; thickness <= maxThickness; thickness++)
        for (var inset = 1; inset + thickness * 2 < maxInset; inset++)
        {
            var outer = RingHistogram(grid, inset, thickness);
            var inner = RingHistogram(grid, inset + thickness, thickness);
            var contrast = 1 - Similarity(outer.All, inner.All);
            if (contrast < 0.12) continue;

            var opposite = (Similarity(outer.Top, outer.Bottom) +
                            Similarity(outer.Left, outer.Right)) / 2;
            var sideConsistency = (Similarity(outer.Top, outer.Left) +
                                   Similarity(outer.Top, outer.Right) +
                                   Similarity(outer.Bottom, outer.Left) +
                                   Similarity(outer.Bottom, outer.Right)) / 4;

            // Opposite-side agreement and contrast against the next inward band are
            // stronger signals than simple color difference alone.
            var confidence = Math.Clamp(0.15 + 0.45 * contrast +
                0.25 * opposite + 0.15 * sideConsistency, 0, 1);
            if (confidence < 0.48) continue;

            candidates.Add(new CarpetFrameBandSuggestion(inset, thickness, confidence,
                $"Four-sided band contrast: {contrast:P0}; opposite-side similarity: {opposite:P0}."));
        }

        // Keep only the strongest candidate in nearby depths so one physical band
        // does not appear repeatedly at slightly shifted inset positions.
        var selected = new List<CarpetFrameBandSuggestion>();
        foreach (var candidate in candidates.OrderByDescending(item => item.Confidence))
        {
            if (selected.Any(item => Math.Abs(item.Inset - candidate.Inset) <
                                     Math.Max(item.Thickness, candidate.Thickness)))
                continue;
            selected.Add(candidate);
        }

        return selected.OrderBy(item => item.Inset).ToArray();
    }

    private static (double[] All, double[] Top, double[] Bottom, double[] Left, double[] Right)
        RingHistogram(KnotGrid grid, int inset, int thickness)
    {
        var bins = new double[grid.PaletteColorCount];
        var top = new double[bins.Length];
        var bottom = new double[bins.Length];
        var left = new double[bins.Length];
        var right = new double[bins.Length];
        var x0 = inset;
        var y0 = inset;
        var x1 = grid.Width - inset;
        var y1 = grid.Height - inset;

        for (var offset = 0; offset < thickness; offset++)
        {
            for (var x = x0; x < x1; x++)
            {
                Add(grid.GetColorIndex(x, y0 + offset), top, bins);
                Add(grid.GetColorIndex(x, y1 - 1 - offset), bottom, bins);
            }
            for (var y = y0 + thickness; y < y1 - thickness; y++)
            {
                Add(grid.GetColorIndex(x0 + offset, y), left, bins);
                Add(grid.GetColorIndex(x1 - 1 - offset, y), right, bins);
            }
        }
        return (bins, top, bottom, left, right);
    }

    private static void Add(int color, double[] side, double[] all)
    {
        if (color >= side.Length)
        {
            Array.Resize(ref side, color + 1);
            Array.Resize(ref all, color + 1);
        }
        side[color]++;
        all[color]++;
    }

    private static double Similarity(double[] left, double[] right)
    {
        var length = Math.Max(left.Length, right.Length);
        double dot = 0, aNorm = 0, bNorm = 0;
        for (var i = 0; i < length; i++)
        {
            var a = i < left.Length ? left[i] : 0;
            var b = i < right.Length ? right[i] : 0;
            dot += a * b;
            aNorm += a * a;
            bNorm += b * b;
        }
        if (aNorm == 0 || bNorm == 0) return 1;
        return Math.Clamp(dot / Math.Sqrt(aNorm * bNorm), 0, 1);
    }
}
