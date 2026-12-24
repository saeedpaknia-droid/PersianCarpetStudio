namespace PersianCarpetStudio.Core;

/// <summary>
/// A purchase plan for yarn sold in fixed-size skeins, cones, or packages.
/// The required mass should already include the project's waste allowance and stock deduction.
/// </summary>
public sealed record YarnPurchasePlan(
    double RequiredGrams,
    double PackageGrams,
    int PackagesToBuy,
    double PurchasedGrams,
    double SurplusGrams,
    double PricePerKilogram,
    double EstimatedCost);

/// <summary>Converts a yarn mass requirement into whole purchasable package quantities.</summary>
public static class YarnPurchasePlanner
{
    /// <param name="requiredGrams">Net additional yarn needed after available stock.</param>
    /// <param name="packageGrams">Mass of one purchasable package, in grams.</param>
    /// <param name="pricePerKilogram">Supplier price per kilogram in the user's chosen currency.</param>

    /// <summary>
    /// Plans packages using a material-specific package weight when configured,
    /// otherwise inheriting the shared default package weight.
    /// </summary>
    public static YarnPurchasePlan PlanForMaterial(
        double requiredGrams,
        double defaultPackageGrams,
        YarnMaterialProfile? profile)
    {
        if (!double.IsFinite(defaultPackageGrams) || defaultPackageGrams <= 0)
            throw new ArgumentOutOfRangeException(nameof(defaultPackageGrams),
                "Default package mass must be finite and greater than zero.");

        var materialPackageGrams = profile?.PackageWeightGrams ?? 0;
        if (!double.IsFinite(materialPackageGrams) || materialPackageGrams < 0)
            throw new ArgumentOutOfRangeException(nameof(profile),
                "Material package mass must be finite and non-negative.");

        var packageGrams = materialPackageGrams > 0
            ? materialPackageGrams
            : defaultPackageGrams;
        return Plan(requiredGrams, packageGrams, profile?.PricePerKilogram ?? 0);
    }

    public static YarnPurchasePlan Plan(
        double requiredGrams,
        double packageGrams,
        double pricePerKilogram)
    {
        if (!double.IsFinite(requiredGrams) || requiredGrams < 0)
            throw new ArgumentOutOfRangeException(nameof(requiredGrams),
                "Required yarn mass must be finite and non-negative.");
        if (!double.IsFinite(packageGrams) || packageGrams <= 0)
            throw new ArgumentOutOfRangeException(nameof(packageGrams),
                "Package mass must be finite and greater than zero.");
        if (!double.IsFinite(pricePerKilogram) || pricePerKilogram < 0)
            throw new ArgumentOutOfRangeException(nameof(pricePerKilogram),
                "Price per kilogram must be finite and non-negative.");

        var rawPackageCount = requiredGrams / packageGrams;
        if (!double.IsFinite(rawPackageCount) || rawPackageCount > int.MaxValue)
            throw new InvalidOperationException("The required package count exceeds the supported range.");

        var packages = requiredGrams == 0
            ? 0
            : checked((int)Math.Ceiling(rawPackageCount));
        var purchasedGrams = packages * packageGrams;
        var surplusGrams = Math.Max(0, purchasedGrams - requiredGrams);
        var estimatedCost = purchasedGrams / 1000d * pricePerKilogram;
        if (!double.IsFinite(purchasedGrams) ||
            !double.IsFinite(surplusGrams) ||
            !double.IsFinite(estimatedCost))
        {
            throw new InvalidOperationException("The yarn purchase plan exceeds the supported numeric range.");
        }

        return new YarnPurchasePlan(
            requiredGrams,
            packageGrams,
            packages,
            purchasedGrams,
            surplusGrams,
            pricePerKilogram,
            estimatedCost);
    }
}
