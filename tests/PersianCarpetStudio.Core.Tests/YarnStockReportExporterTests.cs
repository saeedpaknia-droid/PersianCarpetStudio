using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnStockReportExporterTests
{
    private static CarpetDocument CreateDocument()
    {
        var grid = new KnotGrid(100, 100);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 10, 20, 500000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(0, 30, 500000,
                DateTimeOffset.Parse("2026-12-22T10:00:00Z"),
                "Received, checked", "Supplier, Inc", "INV-\"42\""),
            YarnStockLedger.Consumption(0, 5,
                DateTimeOffset.Parse("2026-12-22T11:00:00Z"), "Used in sample")
        };
        return new CarpetDocument("stock-report", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);
    }

    [Fact]
    public void BalanceSummary_ReportsCurrentStockAndLowStockShortfall()
    {
        var row = Assert.Single(YarnStockReportExporter.GetBalanceSummary(CreateDocument()));

        Assert.Equal(20, row.OpeningStockGrams);
        Assert.Equal(45, row.CurrentStockGrams);
        Assert.Equal(100, row.ExpectedConsumptionGrams);
        Assert.Equal(55, row.ShortfallGrams);
        Assert.True(row.IsLowStock);
    }

    [Fact]
    public void ExportCsv_IncludesReceiptFieldsAndEscapesCommasAndQuotes()
    {
        var csv = YarnStockReportExporter.ExportCsv(CreateDocument());

        Assert.Contains("\"Supplier, Inc\"", csv);
        Assert.Contains("\"INV-\"\"42\"\"\"", csv);
        Assert.Contains("\"Received, checked\"", csv);
        Assert.Contains("\"Current stock (g)\"", csv);
    }
}
