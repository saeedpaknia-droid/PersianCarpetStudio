using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCreelMapTests
{
    [Fact]
    public void Apply_ReordersPaletteAndRemapsGridAndYarnHistory()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 2);
        var palette = new CarpetPalette([
            new PaletteColor(10, 0, 0),
            new PaletteColor(20, 0, 0),
            new PaletteColor(30, 0, 0)
        ]);
        var movement = YarnStockLedger.Purchase(1, 100, 2,
            DateTimeOffset.Parse("2026-01-01T00:00:00Z"));
        var source = new CarpetDocument("creel", grid, palette, new CarpetDensity(30, 30),
            yarnStockMovements: [movement]);

        var result = CarpetCreelMap.Apply(source,
        [
            new CarpetCreelAssignment(2, 1),
            new CarpetCreelAssignment(0, 3)
        ]);

        Assert.Equal(new[] { 2, 0, 1 }, result.Document.Palette.ToArray()
            .Select(color => Array.IndexOf(palette.ToArray(), color)));
        Assert.Equal(new[] { 1, 2, 0 }, Enumerable.Range(0, 3)
            .Select(x => result.Document.Grid.GetColorIndex(x, 0)));
        Assert.Equal(2, result.Document.YarnStockMovements[0].PaletteIndex);
        Assert.Equal(2, result.NewPaletteIndexByOldIndex[1]);
        Assert.Equal(new[] { 1, 3 }, result.AssignmentsByCreel.Select(item => item.CreelNumber));
        Assert.Equal(new[] { 0, 1, 2 }, source.Grid.ToArray());
    }

    [Fact]
    public void Apply_RejectsDuplicateCreelNumbers()
    {
        var document = new CarpetDocument("map", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));

        Assert.Throws<ArgumentException>(() => CarpetCreelMap.Apply(document,
        [
            new CarpetCreelAssignment(0, 1),
            new CarpetCreelAssignment(0, 2)
        ]));
    }
}
