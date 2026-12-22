namespace PersianCarpetStudio.Core;

/// <summary>The resize treatment proposed for one side of a detected frame band.</summary>
public enum CarpetFrameSideResizeMode
{
    Preserve,
    RepeatPattern
}

/// <summary>An explainable, side-specific resize suggestion; it does not modify the carpet map.</summary>
public sealed record CarpetFrameSideResizeRecommendation(
    CarpetFrameBandRepeatSides Side,
    CarpetFrameSideResizeMode Mode,
    int RepeatPeriodKnots,
    string Reason,
    int LayerIndex = 0);

/// <summary>
/// Converts frame-band repeat evidence into conservative side-by-side resize guidance.
/// Only sides explicitly supported by the detector are recommended for repetition.
/// </summary>
public static class CarpetFrameBandResizeAdvisor
{
    private const double MinimumRepeatConfidence = 0.72;

    public static IReadOnlyList<CarpetFrameSideResizeRecommendation> Recommend(
        CarpetFrameBandSuggestion band)
    {
        ArgumentNullException.ThrowIfNull(band);

        var sides = new[]
        {
            CarpetFrameBandRepeatSides.Top,
            CarpetFrameBandRepeatSides.Bottom,
            CarpetFrameBandRepeatSides.Left,
            CarpetFrameBandRepeatSides.Right
        };

        var validEvidence = band.RepeatPeriodKnots >= 2 &&
            band.RepeatConfidence >= MinimumRepeatConfidence &&
            band.RepeatSideCount >= 2;

        return sides.Select(side =>
        {
            var confirmed = validEvidence && (band.RepeatSides & side) == side;
            return confirmed
                ? new CarpetFrameSideResizeRecommendation(side, CarpetFrameSideResizeMode.RepeatPattern,
                    band.RepeatPeriodKnots,
                    $"Repeat this side using the detected {band.RepeatPeriodKnots}-knot rhythm; confidence {band.RepeatConfidence:P0}.", band.LayerIndex)
                : new CarpetFrameSideResizeRecommendation(side, CarpetFrameSideResizeMode.Preserve, 0,
                    validEvidence
                        ? "No repeat pattern was confirmed on this side; preserve its original knots."
                        : "Repeat evidence is insufficient; preserve this side's original knots.", band.LayerIndex);
        }).ToArray();
    }
}
