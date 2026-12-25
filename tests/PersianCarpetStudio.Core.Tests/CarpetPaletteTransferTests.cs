using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPaletteTransferTests
{
    [Fact]
    public void Apply_UsesGlobalOneToOneAssignmentAndRemapsIndexedKnots()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 2);
        var sourcePalette = new CarpetPalette([
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 255, 0),
            new PaletteColor(0, 0, 255)
        ]);
        var targetPalette = new CarpetPalette([
            new PaletteColor(0, 0, 255),
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 255, 0),
            new PaletteColor(255, 255, 255)
        ]);
        var purchase = YarnStockLedger.Purchase(0, 100, 8,
            DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var source = new CarpetDocument("transfer", grid, sourcePalette, new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new("Red wool", 2, 10),
                [1] = new("Green wool", 3, 20),
                [2] = new("Blue wool", 4, 30)
            },
            yarnStockMovements: [purchase]);

        var result = CarpetPaletteTransfer.Apply(source, targetPalette);

        Assert.Equal(targetPalette.ToArray(), result.Document.Palette.ToArray());
        Assert.Equal(new[] { 1, 2, 0 }, Enumerable.Range(0, 3)
            .Select(x => result.Document.Grid.GetColorIndex(x, 0)));
        Assert.Equal("Red wool", result.Document.YarnProfiles[1].MaterialName);
        Assert.Equal("Green wool", result.Document.YarnProfiles[2].MaterialName);
        Assert.Equal("Blue wool", result.Document.YarnProfiles[0].MaterialName);
        Assert.Equal(1, Assert.Single(result.Document.YarnStockMovements).PaletteIndex);
        Assert.Equal(110, YarnStockLedger.GetBalance(10, result.Document.YarnStockMovements, 1), 6);
        Assert.Equal(0, result.AverageDeltaE76, 6);
        Assert.Equal(0, result.MaximumDeltaE76, 6);
        Assert.Equal(new[] { 1, 2, 0 }, Enumerable.Range(0, 3)
            .Select(index => result.OldToNewPaletteIndex[index]));
        Assert.Equal(new[] { 0, 1, 2 }, source.Grid.ToArray());
    }

    [Fact]
    public void Apply_RejectsTargetPaletteWithFewerColorsRatherThanMergingYarnProfiles()
    {
        var source = new CarpetDocument("transfer", new KnotGrid(1, 1),
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(255, 255, 255)
            ]), new CarpetDensity(30, 30));

        Assert.Throws<ArgumentException>(() =>
            CarpetPaletteTransfer.Apply(source,
                new CarpetPalette([new PaletteColor(0, 0, 0)])));
    }
}
