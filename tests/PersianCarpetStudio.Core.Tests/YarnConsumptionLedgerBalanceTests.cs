using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnConsumptionLedgerBalanceTests
{
    [Fact]
    public void Estimate_UsesCurrentLedgerBalanceInsteadOfOpeningInventory()
    {
        var grid = new KnotGrid(100, 100);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 10, 100, 500000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(0, 300, 500000, DateTimeOffset.Parse("2026-12-22T10:00:00Z")),
            YarnStockLedger.Consumption(0, 25, DateTimeOffset.Parse("2026-12-22T11:00:00Z"))
        };
        var document = new CarpetDocument("live-yarn-stock", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);

        var estimate = YarnConsumptionEstimator.Estimate(document, profiles);

        Assert.Single(estimate.Colors);
        Assert.Equal(375, estimate.Colors[0].InventoryGrams);
        Assert.Equal(0, estimate.Colors[0].PurchaseGrams);
    }
    [Fact]
    public void SharedCalibration_UsesOpeningStockAndExistingLedgerMovements()
    {
        var grid = new KnotGrid(100, 100);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 10, 100, 500000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(0, 100, 500000, DateTimeOffset.Parse("2026-12-22T10:00:00Z")),
            YarnStockLedger.Consumption(0, 25, DateTimeOffset.Parse("2026-12-22T11:00:00Z"))
        };
        var document = new CarpetDocument("shared-calibration-live-stock", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);

        var estimate = YarnConsumptionEstimator.Estimate(document, 10);

        Assert.Equal(175, Assert.Single(estimate.Colors).InventoryGrams);
    }

}
