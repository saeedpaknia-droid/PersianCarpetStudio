namespace PersianCarpetStudio.Core;

/// <summary>Combines a detected frame band with independently measured side thickness.</summary>
public sealed record CarpetFrameBandAnalysis(
    CarpetFrameBandSuggestion Band,
    CarpetFrameSideThickness SideThickness);

/// <summary>
/// Runs frame-band detection and side-thickness measurement as one analysis operation.
/// Results are metadata only; the source knot grid and palette indices are never changed.
/// </summary>
public static class CarpetFrameBandAnalyzer
{
    public static IReadOnlyList<CarpetFrameBandAnalysis> Analyze(
        KnotGrid grid, double similarityThreshold = 0.78)
    {
        ArgumentNullException.ThrowIfNull(grid);
        if (similarityThreshold is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(similarityThreshold));

        return CarpetFrameBandDetector.Suggest(grid)
            .Select(band => new CarpetFrameBandAnalysis(
                band,
                CarpetFrameSideThicknessAnalyzer.Analyze(
                    grid, band.Inset, band.Thickness, similarityThreshold)))
            .ToArray();
    }
}
