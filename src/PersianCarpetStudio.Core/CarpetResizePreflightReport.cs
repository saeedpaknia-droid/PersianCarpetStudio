using System.Collections;

namespace PersianCarpetStudio.Core;

public sealed record CarpetResizeRegionRisk(
    string Name,
    CarpetRegionKind Kind,
    int SourceWidth,
    int SourceHeight,
    int TargetWidth,
    int TargetHeight,
    double HorizontalScale,
    double VerticalScale,
    bool IsAtRisk,
    string Reason,
    bool IsMissingInCandidate = false,
    bool IsNewInCandidate = false);

public sealed record CarpetResizePreflightReport(
    int SourceWidth,
    int SourceHeight,
    int TargetWidth,
    int TargetHeight,
    int SourceUsedColors,
    int TargetUsedColors,
    IReadOnlyList<int> LostPaletteIndices,
    IReadOnlyList<CarpetResizeRegionRisk> RegionRisks)
{
    /// <summary>Exact number of lost palette colors, including those omitted from the bounded list.</summary>
    public int LostPaletteColorCount { get; init; } =
        LostPaletteIndices.Count;

    /// <summary>Number of additional lost colors not listed in the report.</summary>
    public int OmittedLostPaletteColorCount { get; init; }

    public bool HasWarnings =>
        LostPaletteColorCount > 0 || RegionRisks.Any(item => item.IsAtRisk);

    public static CarpetResizePreflightReport Analyze(CarpetDocument source, CarpetDocument candidate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(candidate);
        if (source.Palette.Count != candidate.Palette.Count)
            throw new ArgumentException("Source and candidate must use the same palette.", nameof(candidate));

        // Avoid cloning both complete knot arrays and building large HashSets for
        // maps that may contain tens of millions of knots. A bit per palette entry
        // records usage with predictable memory independent of grid dimensions.
        var sourceColors = GetUsedPaletteIndices(source.Grid, source.Palette.Count);
        var targetColors = GetUsedPaletteIndices(candidate.Grid, candidate.Palette.Count);
        var sourceUsedColorCount = CountSetBits(sourceColors);
        var targetUsedColorCount = CountSetBits(targetColors);
        const int maximumListedLostColors = 4096;
        var lost = new List<int>(Math.Min(sourceUsedColorCount, maximumListedLostColors));
        var lostColorCount = 0;
        for (var index = 0; index < sourceColors.Length; index++)
        {
            if (!sourceColors[index] || targetColors[index]) continue;
            lostColorCount++;
            if (lost.Count < maximumListedLostColors)
                lost.Add(index);
        }
        var risks = new List<CarpetResizeRegionRisk>();

        // Match semantic regions by stable identity first, not list position.
        // Region order may legitimately change between detector runs or editor saves.
        var candidateMatched = new bool[candidate.Regions.Count];
        for (var sourceIndex = 0; sourceIndex < source.Regions.Count; sourceIndex++)
        {
            var original = source.Regions[sourceIndex];
            var matchIndex = -1;
            for (var candidateIndex = 0; candidateIndex < candidate.Regions.Count; candidateIndex++)
            {
                if (candidateMatched[candidateIndex]) continue;
                var possible = candidate.Regions[candidateIndex];
                if (possible.Kind == original.Kind &&
                    string.Equals(possible.Name, original.Name, StringComparison.Ordinal))
                {
                    matchIndex = candidateIndex;
                    break;
                }
            }

            var identityChanged = false;
            if (matchIndex < 0 && sourceIndex < candidate.Regions.Count &&
                !candidateMatched[sourceIndex])
            {
                // Preserve a useful changed-identity warning when a region was renamed
                // or reclassified in place rather than reporting it as unrelated add/remove.
                matchIndex = sourceIndex;
                identityChanged = true;
            }

            if (matchIndex < 0)
            {
                risks.Add(new CarpetResizeRegionRisk(
                    original.Name, original.Kind, original.Width, original.Height,
                    0, 0, 0d, 0d, true,
                    "This source region is missing from the resized candidate.",
                    IsMissingInCandidate: true));
                continue;
            }

            candidateMatched[matchIndex] = true;
            var resized = candidate.Regions[matchIndex];
            var horizontal = (double)resized.Width / original.Width;
            var vertical = (double)resized.Height / original.Height;
            var collapsed = resized.Width < 2 || resized.Height < 2;
            var stronglyReduced = horizontal < 0.5 || vertical < 0.5;
            identityChanged |= original.Kind != resized.Kind ||
                !string.Equals(original.Name, resized.Name, StringComparison.Ordinal);
            var isAtRisk = collapsed || stronglyReduced || identityChanged;
            var reason = identityChanged
                ? "Region identity or semantic role changed; verify the mapping."
                : collapsed
                    ? "The region is only one knot thick in the target; fine detail may disappear."
                    : stronglyReduced
                        ? "The region is reduced below half its original size; inspect small motifs and outlines."
                        : "No severe dimensional reduction detected.";

            risks.Add(new CarpetResizeRegionRisk(
                original.Name, original.Kind, original.Width, original.Height,
                resized.Width, resized.Height, horizontal, vertical, isAtRisk, reason));
        }

        for (var candidateIndex = 0; candidateIndex < candidate.Regions.Count; candidateIndex++)
        {
            if (candidateMatched[candidateIndex]) continue;
            var added = candidate.Regions[candidateIndex];
            risks.Add(new CarpetResizeRegionRisk(
                added.Name, added.Kind, 0, 0,
                added.Width, added.Height, 0d, 0d, true,
                "This semantic region exists only in the resized candidate.",
                IsNewInCandidate: true));
        }

        return new CarpetResizePreflightReport(
            source.Grid.Width, source.Grid.Height,
            candidate.Grid.Width, candidate.Grid.Height,
            sourceUsedColorCount, targetUsedColorCount,
            Array.AsReadOnly(lost.ToArray()), Array.AsReadOnly(risks.ToArray()))
        {
            LostPaletteColorCount = lostColorCount,
            OmittedLostPaletteColorCount = lostColorCount - lost.Count
        };
    }

    private static BitArray GetUsedPaletteIndices(KnotGrid grid, int paletteCount)
    {
        var used = new BitArray(paletteCount);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var paletteIndex = grid.GetColorIndex(x, y);
            if ((uint)paletteIndex >= (uint)paletteCount)
                throw new InvalidDataException(
                    $"Grid cell ({x}, {y}) references palette index {paletteIndex}, " +
                    $"but the palette contains {paletteCount} colors.");
            used[paletteIndex] = true;
        }
        return used;
    }

    private static int CountSetBits(BitArray bits)
    {
        var count = 0;
        foreach (bool isSet in bits)
            if (isSet) count++;
        return count;
    }

}
