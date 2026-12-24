namespace PersianCarpetStudio.Core;

/// <summary>Per-color yarn specification and measured calibration.</summary>
public sealed record YarnMaterialProfile(
    string MaterialName,
    double GramsPerThousandKnots,
    double InventoryGrams = 0,
    double PricePerKilogram = 0,
    double PackageWeightGrams = 0);

/// <summary>Estimated yarn consumption and stock requirement for one palette color.</summary>
public sealed record YarnColorEstimate(
    int PaletteIndex,
    PaletteColor Color,
    long KnotCount,
    double Grams,
    string MaterialName = "Unspecified",
    double InventoryGrams = 0,
    double PurchaseGrams = 0,
    double EstimatedPurchaseCost = 0);

/// <summary>Estimated yarn consumption based on measured calibrations.</summary>
public sealed record YarnConsumptionEstimate(
    long TotalKnots,
    double BaseGrams,
    double WasteGrams,
    double TotalGrams,
    IReadOnlyList<YarnColorEstimate> Colors)
{
    public double TotalInventoryGrams => Colors.Sum(color => color.InventoryGrams);
    public double TotalPurchaseGrams => Colors.Sum(color => color.PurchaseGrams);
    public double TotalEstimatedPurchaseCost => Colors.Sum(color => color.EstimatedPurchaseCost);
}

/// <summary>
/// Estimates yarn mass from user-measured grams-per-1,000-knots calibrations.
/// This is an estimate, not a physical yarn-length or material-specific simulation.
/// </summary>
public static class YarnConsumptionEstimator
{
    /// <summary>Uses one shared calibration for all colors (backward-compatible overload).</summary>
    public static YarnConsumptionEstimate Estimate(
        CarpetDocument document,
        double gramsPerThousandKnots,
        double wastePercent = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ValidateWaste(wastePercent);
        ValidateCalibration(gramsPerThousandKnots, nameof(gramsPerThousandKnots));

        var analysis = CarpetAnalyzer.Analyze(document);
        EnsureCompleteColorDetails(analysis);
        var profiles = analysis.Colors.ToDictionary(
            usage => usage.PaletteIndex,
            usage => document.YarnProfiles.TryGetValue(usage.PaletteIndex, out var existing)
                ? existing with { GramsPerThousandKnots = gramsPerThousandKnots }
                : new YarnMaterialProfile("Unspecified", gramsPerThousandKnots));
        return Estimate(document, profiles, wastePercent);
    }

    /// <summary>
    /// Uses an independent material calibration and stock quantity for each used palette color.
    /// Every used color must have a profile; unused palette entries do not need one.
    /// </summary>
    public static YarnConsumptionEstimate Estimate(
        CarpetDocument document,
        IReadOnlyDictionary<int, YarnMaterialProfile> profiles,
        double wastePercent = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(profiles);
        ValidateWaste(wastePercent);

        var analysis = CarpetAnalyzer.Analyze(document);
        EnsureCompleteColorDetails(analysis);
        var colors = new List<YarnColorEstimate>(analysis.UsedColorCount);
        foreach (var usage in analysis.Colors)
        {
            if (usage.KnotCount == 0) continue;
            if (!profiles.TryGetValue(usage.PaletteIndex, out var profile) || profile is null)
                throw new ArgumentException(
                    $"A yarn profile is required for used palette index {usage.PaletteIndex}.",
                    nameof(profiles));
            if (string.IsNullOrWhiteSpace(profile.MaterialName))
                throw new ArgumentException($"Material name is required for palette index {usage.PaletteIndex}.", nameof(profiles));
            ValidateCalibration(profile.GramsPerThousandKnots, nameof(profiles));
            if (!double.IsFinite(profile.InventoryGrams) || profile.InventoryGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(profiles),
                    $"Inventory for palette index {usage.PaletteIndex} must be a finite non-negative number.");

            if (!double.IsFinite(profile.PricePerKilogram) || profile.PricePerKilogram < 0)
                throw new ArgumentOutOfRangeException(nameof(profiles),
                    $"Price per kilogram for palette index {usage.PaletteIndex} must be finite and non-negative.");
            if (!double.IsFinite(profile.PackageWeightGrams) || profile.PackageWeightGrams < 0)
                throw new ArgumentOutOfRangeException(nameof(profiles),
                    $"Package weight for palette index {usage.PaletteIndex} must be finite and non-negative (zero uses the shared default).");

            var availableStock = YarnStockLedger.GetBalance(
                profile.InventoryGrams, document.YarnStockMovements, usage.PaletteIndex);
            var baseGrams = usage.KnotCount * (profile.GramsPerThousandKnots / 1000d);
            var requiredWithWaste = baseGrams * (1d + wastePercent / 100d);
            var purchaseGrams = Math.Max(0, requiredWithWaste - availableStock);
            var estimatedCost = purchaseGrams / 1000d * profile.PricePerKilogram;
            if (!double.IsFinite(baseGrams) ||
                !double.IsFinite(requiredWithWaste) ||
                !double.IsFinite(purchaseGrams) ||
                !double.IsFinite(estimatedCost))
            {
                throw new InvalidOperationException(
                    $"Yarn calculation for palette index {usage.PaletteIndex} exceeds the supported numeric range.");
            }

            colors.Add(new YarnColorEstimate(
                usage.PaletteIndex,
                usage.Color,
                usage.KnotCount,
                baseGrams,
                profile.MaterialName.Trim(),
                availableStock,
                purchaseGrams,
                estimatedCost));
        }

        var totalBase = colors.Sum(color => color.Grams);
        var totalWithWaste = totalBase * (1d + wastePercent / 100d);
        var totalInventory = colors.Sum(color => color.InventoryGrams);
        var totalPurchase = colors.Sum(color => color.PurchaseGrams);
        var totalCost = colors.Sum(color => color.EstimatedPurchaseCost);
        if (!double.IsFinite(totalBase) ||
            !double.IsFinite(totalWithWaste) ||
            !double.IsFinite(totalInventory) ||
            !double.IsFinite(totalPurchase) ||
            !double.IsFinite(totalCost))
        {
            throw new InvalidOperationException("The combined yarn estimate exceeds the supported numeric range.");
        }

        return new YarnConsumptionEstimate(
            analysis.TotalKnots,
            totalBase,
            totalWithWaste - totalBase,
            totalWithWaste,
            Array.AsReadOnly(colors.ToArray()));
    }


    private static void EnsureCompleteColorDetails(CarpetAnalysisResult analysis)
    {
        if (analysis.OmittedColorCount > 0)
            throw new InvalidOperationException(
                $"Yarn estimation requires complete per-color profiles. This map uses {analysis.UsedColorCount:N0} colors, above the interactive limit of {CarpetAnalyzer.MaximumDetailedColorCount:N0}. Convert it to a 1–256 color weaving palette first.");
    }

    private static void ValidateCalibration(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(parameterName,
                "Grams per 1,000 knots must be a finite positive number.");
    }

    private static void ValidateWaste(double value)
    {
        if (!double.IsFinite(value) || value < 0 || value > 500)
            throw new ArgumentOutOfRangeException(nameof(value),
                "Waste allowance must be between 0 and 500 percent.");
    }
}
