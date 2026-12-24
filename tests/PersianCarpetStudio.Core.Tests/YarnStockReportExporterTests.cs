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

    [Fact]
    public void ExportCsv_PrefixesFormulaLikeUserTextButKeepsNumericFieldsNumeric()
    {
        var grid = new KnotGrid(1, 1);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("=HYPERLINK(\"https://example.invalid\")", 20, 0, 1000)
        };
        var movement = YarnStockLedger.Purchase(
            0, 5, 1000, DateTimeOffset.UtcNow,
            note: "\t=1+1", supplierName: "@SUM(1,1)", referenceNumber: "+CMD");
        var document = new CarpetDocument(
            "=2+2", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(7, 7),
            yarnProfiles: profiles,
            yarnStockMovements: [movement]);

        var csv = YarnStockReportExporter.ExportCsv(document);

        Assert.Contains("\"'=2+2\"", csv);
        Assert.Contains("\"'=HYPERLINK", csv);
        Assert.Contains("\"'\t=1+1\"", csv);
        Assert.Contains("\"'@SUM(1,1)\"", csv);
        Assert.Contains("\"'+CMD\"", csv);
        Assert.Contains("\"-5\"", YarnStockReportExporter.ExportCsv(
            new CarpetDocument("numeric", new KnotGrid(1, 1),
                new CarpetPalette([new PaletteColor(1, 2, 3)]), new CarpetDensity(7, 7),
                yarnProfiles: new Dictionary<int, YarnMaterialProfile>
                {
                    [0] = new("Wool", 20, 10)
                },
                yarnStockMovements:
                [
                    YarnStockLedger.Adjustment(0, -5, DateTimeOffset.UtcNow)
                ])));
    }

    [Fact]
    public void BalanceSummary_RejectsOverflowingExpectedConsumption()
    {
        var document = new CarpetDocument(
            "overflow",
            new KnotGrid(2000, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new("Wool", double.MaxValue)
            });

        Assert.Throws<InvalidOperationException>(() =>
            YarnStockReportExporter.GetBalanceSummary(document));
    }

    [Fact]
    public void ExportCsv_ProtectsFormulaAfterInvisibleUnicodePrefix()
    {
        var document = new CarpetDocument(
            "\uFEFF=3+3",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(7, 7));

        var csv = YarnStockReportExporter.ExportCsv(document);

        Assert.Contains("\"'\uFEFF=3+3\"", csv);
    }
}
