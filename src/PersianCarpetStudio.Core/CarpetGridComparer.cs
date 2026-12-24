namespace PersianCarpetStudio.Core;

/// <summary>Exact palette-index comparison between two equally sized knot maps.</summary>
public sealed record CarpetGridComparisonReport(
    int Width,
    int Height,
    long ComparedKnots,
    long MismatchedKnots,
    double ExactMatchPercent,
    int ReferenceColorCount,
    int CandidateColorCount,
    IReadOnlyList<int> MissingColorIndices);

/// <summary>
/// Compares knot maps without color blending. Palette indices are treated as stable
/// identifiers, so the caller should compare maps that share the same palette ordering.
/// </summary>
public static class CarpetGridComparer
{
    public static CarpetGridComparisonReport Compare(KnotGrid reference, KnotGrid candidate)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(candidate);
        if (reference.Width != candidate.Width || reference.Height != candidate.Height)
            throw new ArgumentException("Knot maps must have identical dimensions for an exact comparison.", nameof(candidate));

        var maximumIndex = 0;
        for (var y = 0; y < reference.Height; y++)
        for (var x = 0; x < reference.Width; x++)
        {
            maximumIndex = Math.Max(maximumIndex, reference.GetColorIndex(x, y));
            maximumIndex = Math.Max(maximumIndex, candidate.GetColorIndex(x, y));
        }

        var referenceColors = new PaletteIndexUsage(maximumIndex);
        var candidateColors = new PaletteIndexUsage(maximumIndex);
        long mismatches = 0;
        for (var y = 0; y < reference.Height; y++)
        for (var x = 0; x < reference.Width; x++)
        {
            var expected = reference.GetColorIndex(x, y);
            var actual = candidate.GetColorIndex(x, y);
            referenceColors.Add(expected);
            candidateColors.Add(actual);
            if (expected != actual) mismatches++;
        }

        var total = (long)reference.Width * reference.Height;
        var missing = referenceColors.Indices
            .Where(index => !candidateColors.Contains(index))
            .ToArray();
        return new CarpetGridComparisonReport(
            reference.Width,
            reference.Height,
            total,
            mismatches,
            total == 0 ? 100d : (total - mismatches) * 100d / total,
            referenceColors.Count,
            candidateColors.Count,
            Array.AsReadOnly(missing));
    }
}
