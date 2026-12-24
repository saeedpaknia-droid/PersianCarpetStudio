using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnConsumptionEstimatorTests
{
    private static CarpetDocument CreateTwoColorDocument()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(1, 0, 1);
        return new CarpetDocument("yarn", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(14, 7));
    }

    [Fact]
    public void Estimate_CalculatesConsumptionByPaletteColorAndWaste()
    {
        var result = YarnConsumptionEstimator.Estimate(CreateTwoColorDocument(), 25, 10);

        Assert.Equal(4, result.TotalKnots);
        Assert.Equal(0.1, result.BaseGrams, 10);
        Assert.Equal(0.01, result.WasteGrams, 10);
        Assert.Equal(0.11, result.TotalGrams, 10);
        Assert.Equal(0.075, result.Colors[0].Grams, 10);
        Assert.Equal(0.025, result.Colors[1].Grams, 10);
    }

    [Fact]
    public void Estimate_UsesIndependentMaterialCalibrationAndSubtractsStock()
    {
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 20, 0.05, 200000),
            [1] = new("Silk", 100, 0, 800000)
        };

        var result = YarnConsumptionEstimator.Estimate(CreateTwoColorDocument(), profiles, 20);

        Assert.Equal("Wool", result.Colors[0].MaterialName);
        Assert.Equal(0.06, result.Colors[0].Grams, 10);
        Assert.Equal(0.022, result.Colors[0].PurchaseGrams, 10);
        Assert.Equal("Silk", result.Colors[1].MaterialName);
        Assert.Equal(0.1, result.Colors[1].Grams, 10);
        Assert.Equal(0.12, result.Colors[1].PurchaseGrams, 10);
        Assert.Equal(0.142, result.TotalPurchaseGrams, 10);
        Assert.Equal(0.05, result.TotalInventoryGrams, 10);
        Assert.Equal(4.4, result.Colors[0].EstimatedPurchaseCost, 10);
        Assert.Equal(96, result.Colors[1].EstimatedPurchaseCost, 10);
        Assert.Equal(100.4, result.TotalEstimatedPurchaseCost, 10);
    }

    [Fact]
    public void Estimate_RejectsNegativeOrNonFinitePrice()
    {
        var document = CreateTwoColorDocument();
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 20, 0, -1),
            [1] = new("Silk", 100, 0, 0)
        };
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document, profiles));
    }

    [Fact]
    public void Estimate_UsesAvailableStockBeforeCalculatingPurchaseCost()
    {
        var document = new CarpetDocument("stock", new KnotGrid(2, 1),
            new CarpetPalette([new PaletteColor(10, 20, 30)]), new CarpetDensity(7, 7));
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 100, 0.25, 500000)
        };

        var result = YarnConsumptionEstimator.Estimate(document, profiles, 25);

        Assert.Equal(0.25, result.TotalGrams, 10);
        Assert.Equal(0.25, result.TotalInventoryGrams, 10);
        Assert.Equal(0, result.TotalPurchaseGrams, 10);
        Assert.Equal(0, result.TotalEstimatedPurchaseCost, 10);
    }

    [Fact]
    public void Estimate_RequiresProfileForEveryUsedColor()
    {
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 20)
        };

        Assert.Throws<ArgumentException>(() =>
            YarnConsumptionEstimator.Estimate(CreateTwoColorDocument(), profiles));
    }

    [Fact]
    public void Estimate_RejectsMissingOrInvalidCalibrationAndInventory()
    {
        var document = new CarpetDocument("yarn", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(7, 7));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document, 10, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document,
                new Dictionary<int, YarnMaterialProfile> { [0] = new("Wool", 10, -1) }));
    }
    [Fact]
    public void Estimate_RejectsNegativeOrNonFinitePerColorPackageWeight()
    {
        var document = new CarpetDocument("package", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(7, 7));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document,
                new Dictionary<int, YarnMaterialProfile>
                {
                    [0] = new("Wool", 10, 0, 0, -1)
                }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document,
                new Dictionary<int, YarnMaterialProfile>
                {
                    [0] = new("Wool", 10, 0, 0, double.NaN)
                }));
    }

    [Fact]
    public void MaterialProfile_CanStoreAnIndependentPackageWeightPerColor()
    {
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 20, 0, 200000, 250),
            [1] = new("Silk", 100, 0, 800000, 100)
        };

        Assert.Equal(250, profiles[0].PackageWeightGrams);
        Assert.Equal(100, profiles[1].PackageWeightGrams);
    }


    [Fact]
    public void PlanForMaterial_UsesDifferentConfiguredPackageWeightsPerColor()
    {
        var wool = YarnPurchasePlanner.PlanForMaterial(
            requiredGrams: 520, defaultPackageGrams: 1000,
            new YarnMaterialProfile("Wool", 20, 0, 200000, 250));
        var silk = YarnPurchasePlanner.PlanForMaterial(
            requiredGrams: 520, defaultPackageGrams: 1000,
            new YarnMaterialProfile("Silk", 20, 0, 800000, 100));
        var cotton = YarnPurchasePlanner.PlanForMaterial(
            requiredGrams: 520, defaultPackageGrams: 1000,
            new YarnMaterialProfile("Cotton", 20, 0, 100000, 0));

        Assert.Equal(250, wool.PackageGrams);
        Assert.Equal(3, wool.PackagesToBuy);
        Assert.Equal(100, silk.PackageGrams);
        Assert.Equal(6, silk.PackagesToBuy);
        Assert.Equal(1000, cotton.PackageGrams);
        Assert.Equal(1, cotton.PackagesToBuy);
    }

    [Fact]
    public void PlanForMaterial_RejectsInvalidConfiguredPackageWeight()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnPurchasePlanner.PlanForMaterial(100, 1000,
                new YarnMaterialProfile("Wool", 20, 0, 0, double.NaN)));
    }

    [Fact]
    public void PurchasePlanner_RoundsUpToWholePackagesAndCalculatesSurplusAndCost()
    {
        var result = YarnPurchasePlanner.Plan(215, 100, 500000);

        Assert.Equal(3, result.PackagesToBuy);
        Assert.Equal(300, result.PurchasedGrams, 10);
        Assert.Equal(85, result.SurplusGrams, 10);
        Assert.Equal(150000, result.EstimatedCost, 10);
    }

    [Fact]
    public void PurchasePlanner_ReturnsZeroPackagesWhenStockCoversRequirement()
    {
        var result = YarnPurchasePlanner.Plan(0, 100, 500000);

        Assert.Equal(0, result.PackagesToBuy);
        Assert.Equal(0, result.PurchasedGrams, 10);
        Assert.Equal(0, result.EstimatedCost, 10);
    }

    [Theory]
    [InlineData(-1, 100, 10)]
    [InlineData(10, 0, 10)]
    [InlineData(10, 100, -1)]
    [InlineData(double.NaN, 100, 10)]
    [InlineData(10, double.PositiveInfinity, 10)]
    public void PurchasePlanner_RejectsInvalidInputs(double required, double package, double price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnPurchasePlanner.Plan(required, package, price));
    }


    [Fact]
    public void Estimate_RejectsOverflowingPerColorConsumptionAndPurchaseCost()
    {
        var grid = new KnotGrid(2000, 1);
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        var document = new CarpetDocument("overflow", grid, palette, new CarpetDensity(7, 7));

        Assert.Throws<InvalidOperationException>(() =>
            YarnConsumptionEstimator.Estimate(document,
                new Dictionary<int, YarnMaterialProfile>
                {
                    [0] = new("Wool", double.MaxValue)
                }));

        Assert.Throws<InvalidOperationException>(() =>
            YarnConsumptionEstimator.Estimate(document,
                new Dictionary<int, YarnMaterialProfile>
                {
                    [0] = new("Wool", 1_000_000, 0, double.MaxValue)
                }));
    }

    [Fact]
    public void PurchasePlanner_RejectsOverflowingPackageCountAndCost()
    {
        Assert.Throws<InvalidOperationException>(() =>
            YarnPurchasePlanner.Plan(double.MaxValue, double.Epsilon, 1));

        Assert.Throws<InvalidOperationException>(() =>
            YarnPurchasePlanner.Plan(1_000_000, 1_000_000, double.MaxValue));
    }

    [Fact]
    public void Estimate_RejectsIncompletePerColorDetailsForHighColorSourceMaps()
    {
        const int colorCount = 513;
        var colors = Enumerable.Range(0, colorCount)
            .Select(index => new PaletteColor(
                (byte)index,
                (byte)(index >> 8),
                (byte)(index >> 16)))
            .ToArray();
        var palette = new CarpetPalette(colors);
        var grid = new KnotGrid(colorCount, 1);
        for (var index = 0; index < colorCount; index++)
            grid.SetColorIndex(index, 0, index);
        var document = new CarpetDocument("many-colors", grid, palette, new CarpetDensity(30, 30));
        var profiles = Enumerable.Range(0, colorCount)
            .ToDictionary(index => index, _ => new YarnMaterialProfile("Wool", 20));

        var perColorException = Assert.Throws<InvalidOperationException>(() =>
            YarnConsumptionEstimator.Estimate(document, profiles));
        var sharedException = Assert.Throws<InvalidOperationException>(() =>
            YarnConsumptionEstimator.Estimate(document, gramsPerThousandKnots: 20));

        Assert.Contains("complete per-color profiles", perColorException.Message);
        Assert.Contains("complete per-color profiles", sharedException.Message);
    }
}
