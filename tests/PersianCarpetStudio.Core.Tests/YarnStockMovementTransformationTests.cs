using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnStockMovementTransformationTests
{
    private static CarpetDocument CreateDocument(bool useSecondColor = false)
    {
        var grid = new KnotGrid(2, 2);
        if (useSecondColor) grid.SetColorIndex(1, 0, 1);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 2.5, 100, 450000),
            [1] = new("Silk", 1.2, 80, 1800000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(0, 300, 450000, DateTimeOffset.Parse("2026-12-22T10:00:00Z"), "Wool purchase"),
            YarnStockLedger.Consumption(0, 25, DateTimeOffset.Parse("2026-12-22T11:00:00Z"), "Sample use")
        };
        return new CarpetDocument("ledger-map", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 150, 100)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);
    }

    [Fact]
    public void ColorReplacementAdditionAndResizing_PreserveYarnMovements()
    {
        var source = CreateDocument();

        var replaced = CarpetPaletteEditor.ReplaceColor(source, 0, new PaletteColor(30, 40, 50));
        var added = CarpetPaletteEditor.AddColor(source, new PaletteColor(90, 80, 70)).Document;
        var resized = CarpetResizer.ResizeNearestNeighbor(source, 4, 4);
        var smartResized = SmartCarpetResizer.Resize(source, 4, 4);

        Assert.Equal(source.YarnStockMovements, replaced.YarnStockMovements);
        Assert.Equal(source.YarnStockMovements, added.YarnStockMovements);
        Assert.Equal(source.YarnStockMovements, resized.YarnStockMovements);
        Assert.Equal(source.YarnStockMovements, smartResized.YarnStockMovements);
    }

    [Fact]
    public void RemovingUnusedEarlierPaletteColor_RemapsMovementAndProfileIndices()
    {
        var grid = new KnotGrid(2, 2);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, 1);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [1] = new("Silk", 1.2, 80, 1800000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(1, 200, 1800000, DateTimeOffset.Parse("2026-12-22T10:00:00Z"))
        };
        var source = new CarpetDocument("remove-color", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 150, 100)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);

        var result = CarpetPaletteEditor.RemoveUnusedColor(source, 0);

        Assert.Equal(0, result.YarnStockMovements.Single().PaletteIndex);
        Assert.True(result.YarnProfiles.ContainsKey(0));
        Assert.Equal(280, YarnStockLedger.GetBalance(80, result.YarnStockMovements, 0));
    }

    [Fact]
    public void RemovingPaletteColorWithStockHistory_IsRejected()
    {
        var grid = new KnotGrid(1, 1);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [1] = new("Silk", 1.2, 0, 1800000)
        };
        var movements = new[]
        {
            YarnStockLedger.Purchase(1, 200, 1800000, DateTimeOffset.Parse("2026-12-22T10:00:00Z"))
        };
        var source = new CarpetDocument("protected-color", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 150, 100)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles, yarnStockMovements: movements);

        Assert.Throws<InvalidOperationException>(() => CarpetPaletteEditor.RemoveUnusedColor(source, 1));
    }

    [Fact]
    public void ImageConversionWithoutColorMerging_PreservesAndRemapsLedger()
    {
        var source = CreateDocument();

        var converted = CarpetMapConverter.Convert(source, 2, 2, maximumColors: 2);

        Assert.Equal(source.YarnStockMovements, converted.YarnStockMovements);
        Assert.Equal(375, YarnStockLedger.GetBalance(100, converted.YarnStockMovements, 0));
    }

    [Fact]
    public void ImageConversionThatMergesColors_IsRejectedWhenLedgerExists()
    {
        var source = CreateDocument(useSecondColor: true);

        Assert.Throws<InvalidOperationException>(() =>
            CarpetMapConverter.Convert(source, 2, 2, maximumColors: 1));
    }
}
