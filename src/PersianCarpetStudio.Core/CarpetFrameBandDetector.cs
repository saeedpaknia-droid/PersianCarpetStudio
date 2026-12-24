namespace PersianCarpetStudio.Core;

/// <summary>A rectangular inset band detected independently from editable rectangular regions.</summary>
/// <remarks>
/// The band describes a four-sided frame ring. It is metadata only and is not added to the
/// non-overlapping resize-region list, because nested frame rings are geometrically nested.
/// </remarks>
public enum CarpetFrameBandRole
{
    OuterFrame,
    InnerFrame,
    InnerAccent
}

[Flags]
public enum CarpetFrameBandRepeatSides
{
    None = 0,
    Top = 1,
    Bottom = 2,
    Left = 4,
    Right = 8
}

public sealed record CarpetFrameBandSuggestion(
    int Inset,
    int Thickness,
    double Confidence,
    string Evidence,
    int LayerIndex = 0,
    CarpetFrameBandRole Role = CarpetFrameBandRole.OuterFrame,
    int RepeatPeriodKnots = 0,
    double RepeatConfidence = 0,
    int RepeatSideCount = 0,
    CarpetFrameBandRepeatSides RepeatSides = CarpetFrameBandRepeatSides.None);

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

            // A true rectangular frame should separate the field on all four sides.
            // Aggregate ring contrast alone can be fooled by a strong band on only one edge.
            var sideContrast = (
                1 - Similarity(outer.Top, inner.Top) +
                1 - Similarity(outer.Bottom, inner.Bottom) +
                1 - Similarity(outer.Left, inner.Left) +
                1 - Similarity(outer.Right, inner.Right)) / 4;
            var opposite = (Similarity(outer.Top, outer.Bottom) +
                            Similarity(outer.Left, outer.Right)) / 2;
            var sideConsistency = (Similarity(outer.Top, outer.Left) +
                                   Similarity(outer.Top, outer.Right) +
                                   Similarity(outer.Bottom, outer.Left) +
                                   Similarity(outer.Bottom, outer.Right)) / 4;

            var confidence = Math.Clamp(0.12 + 0.30 * contrast +
                0.33 * sideContrast + 0.15 * opposite + 0.10 * sideConsistency, 0, 1);
            if (confidence < 0.48) continue;

            var repeat = MeasureRepeatPattern(grid, inset, thickness);
            candidates.Add(new CarpetFrameBandSuggestion(inset, thickness, confidence,
                $"Ring contrast: {contrast:P0}; four-side field separation: {sideContrast:P0}; opposite-side similarity: {opposite:P0}; " +
                (repeat.Period > 0
                    ? $"repeating motif: {repeat.Period} knots across {repeat.SupportingSides} sides, {repeat.Confidence:P0} consistency."
                    : "no stable repeated motif period found."),
                RepeatPeriodKnots: repeat.Period,
                RepeatConfidence: repeat.Confidence,
                RepeatSideCount: repeat.SupportingSides,
                RepeatSides: repeat.Sides));
        }

        var selected = new List<CarpetFrameBandSuggestion>();
        foreach (var candidate in candidates.OrderByDescending(item => item.Confidence).ThenByDescending(item => item.Thickness))
        {
            if (selected.Any(item => Math.Abs(item.Inset - candidate.Inset) <
                                     Math.Max(item.Thickness, candidate.Thickness)))
                continue;
            selected.Add(candidate);
        }

        var ordered = selected.OrderBy(item => item.Inset).ToArray();
        return ordered.Select((item, index) => item with
        {
            LayerIndex = index + 1,
            Role = index == 0 ? CarpetFrameBandRole.OuterFrame :
                index == ordered.Length - 1 ? CarpetFrameBandRole.InnerAccent :
                CarpetFrameBandRole.InnerFrame
        }).ToArray();
    }

    private static (
        Dictionary<int, double> All,
        Dictionary<int, double> Top,
        Dictionary<int, double> Bottom,
        Dictionary<int, double> Left,
        Dictionary<int, double> Right)
        RingHistogram(KnotGrid grid, int inset, int thickness)
    {
        // Source-image palettes can be large and sparse. Allocate histogram entries
        // only for colors actually present on this ring, not up to its largest index.
        var bins = new Dictionary<int, double>();
        var top = new Dictionary<int, double>();
        var bottom = new Dictionary<int, double>();
        var left = new Dictionary<int, double>();
        var right = new Dictionary<int, double>();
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

    private static (int Period, double Confidence, int SupportingSides, CarpetFrameBandRepeatSides Sides) MeasureRepeatPattern(
        KnotGrid grid, int inset, int thickness)
    {
        var x0 = inset;
        var y0 = inset;
        var x1 = grid.Width - inset;
        var y1 = grid.Height - inset;
        var offset = thickness / 2;
        var sequences = new[]
        {
            Enumerable.Range(x0, x1 - x0).Select(x => grid.GetColorIndex(x, y0 + offset)).ToArray(),
            Enumerable.Range(x0, x1 - x0).Select(x => grid.GetColorIndex(x, y1 - 1 - offset)).ToArray(),
            Enumerable.Range(y0, y1 - y0).Select(y => grid.GetColorIndex(x0 + offset, y)).ToArray(),
            Enumerable.Range(y0, y1 - y0).Select(y => grid.GetColorIndex(x1 - 1 - offset, y)).ToArray()
        };

        var candidates = new List<(int Period, double Score, int SupportingSides, CarpetFrameBandRepeatSides Sides)>();
        foreach (var period in Enumerable.Range(2, 23))
        {
            var sideScores = new List<(CarpetFrameBandRepeatSides Side, double Score)>();
            var sideFlags = new[] { CarpetFrameBandRepeatSides.Top, CarpetFrameBandRepeatSides.Bottom,
                CarpetFrameBandRepeatSides.Left, CarpetFrameBandRepeatSides.Right };
            for (var sideIndex = 0; sideIndex < sequences.Length; sideIndex++)
            {
                var sequence = sequences[sideIndex];
                if (sequence.Length < period * 3 || sequence.Distinct().Skip(1).Any() is false)
                    continue;
                var transitions = 0;
                for (var index = 1; index < sequence.Length; index++)
                    if (sequence[index] != sequence[index - 1]) transitions++;
                // Ignore mostly uniform sides with a few corner pixels: they can produce
                // deceptively high autocorrelation despite containing no repeated motif.
                if (transitions < 4) continue;
                var matches = 0;
                var comparisons = 0;
                for (var i = period; i < sequence.Length; i++)
                {
                    if (sequence[i] == sequence[i - period]) matches++;
                    comparisons++;
                }
                if (comparisons > 0) sideScores.Add((sideFlags[sideIndex], matches / (double)comparisons));
            }

            var supporting = sideScores.Where(item => item.Score >= 0.72).ToArray();
            if (supporting.Length < 2) continue;
            candidates.Add((period, supporting.Average(value => value.Score), supporting.Length,
                supporting.Aggregate(CarpetFrameBandRepeatSides.None,
                    (current, item) => current | item.Side)));
        }

        if (candidates.Count == 0)
            return (0, 0, 0, CarpetFrameBandRepeatSides.None);

        // Autocorrelation also scores integer multiples of a motif's fundamental period.
        // A longer multiple can appear on additional noisy sides simply because it has
        // fewer comparisons. Prefer the shortest period that is independently supported
        // by at least two sides; this avoids allowing a noisy side to promote 6 to 24.
        var selected = candidates
            .Where(item => item.Score >= 0.90)
            .OrderBy(item => item.Period)
            .ThenByDescending(item => item.Score)
            .ThenByDescending(item => item.SupportingSides)
            .FirstOrDefault();
        if (selected.Period == 0)
            selected = candidates
                .OrderByDescending(item => item.SupportingSides)
                .ThenByDescending(item => item.Score)
                .ThenBy(item => item.Period)
                .First();
        return (selected.Period, selected.Score, selected.SupportingSides, selected.Sides);
    }

    private static void Add(int color, Dictionary<int, double> side, Dictionary<int, double> all)
    {
        side[color] = side.GetValueOrDefault(color) + 1;
        all[color] = all.GetValueOrDefault(color) + 1;
    }

    private static double Similarity(
        IReadOnlyDictionary<int, double> left,
        IReadOnlyDictionary<int, double> right)
    {
        double dot = 0, aNorm = 0, bNorm = 0;
        foreach (var pair in left)
        {
            aNorm += pair.Value * pair.Value;
            if (right.TryGetValue(pair.Key, out var rightValue))
                dot += pair.Value * rightValue;
        }
        foreach (var value in right.Values)
            bNorm += value * value;

        if (aNorm == 0 || bNorm == 0) return 1;
        return Math.Clamp(dot / Math.Sqrt(aNorm * bNorm), 0, 1);
    }
}
