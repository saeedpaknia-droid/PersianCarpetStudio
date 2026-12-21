namespace PersianCarpetStudio.Core;

/// <summary>Estimated yarn consumption for one palette color.</summary>
public sealed record YarnColorEstimate(
    int PaletteIndex,
    PaletteColor Color,
    long KnotCount,
    double Grams);

/// <summary>Estimated yarn consumption based on a measured calibration.</summary>
public sealed record YarnConsumptionEstimate(
    long TotalKnots,
    double BaseGrams,
    double WasteGrams,
    double TotalGrams,
    IReadOnlyList<YarnColorEstimate> Colors);

/// <summary>
/// Estimates yarn mass from a user-measured grams-per-1,000-knots calibration.
/// This is an estimate, not a physical yarn-length or material-specific simulation.
/// </summary>
public static class YarnConsumptionEstimator
{
    public static YarnConsumptionEstimate Estimate(
        CarpetDocument document,
        double gramsPerThousandKnots,
        double wastePercent = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!double.IsFinite(gramsPerThousandKnots) || gramsPerThousandKnots <= 0)
            throw new ArgumentOutOfRangeException(nameof(gramsPerThousandKnots));
        if (!double.IsFinite(wastePercent) || wastePercent < 0 || wastePercent > 500)
            throw new ArgumentOutOfRangeException(nameof(wastePercent));

        var analysis = CarpetAnalyzer.Analyze(document);
        var factor = gramsPerThousandKnots / 1000d;
        var colors = analysis.Colors
            .Select(usage => new YarnColorEstimate(
                usage.PaletteIndex,
                usage.Color,
                usage.KnotCount,
                usage.KnotCount * factor))
            .ToArray();

        var baseGrams = colors.Sum(color => color.Grams);
        var wasteGrams = baseGrams * wastePercent / 100d;
        return new YarnConsumptionEstimate(
            analysis.TotalKnots,
            baseGrams,
            wasteGrams,
            baseGrams + wasteGrams,
            Array.AsReadOnly(colors));
    }
}
