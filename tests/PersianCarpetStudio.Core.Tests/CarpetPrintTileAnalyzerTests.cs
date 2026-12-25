using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPrintTileAnalyzerTests
{
    [Fact]
    public void Analyze_CountsOnlyColorsInsideRequestedTile()
    {
        var document = CreateDocument();
        var tile = new CarpetPrintTile(1, 1, 1, 1, 0, 2, 2, 4, 4);

        var result = CarpetPrintTileAnalyzer.Analyze(document, tile);

        Assert.Equal(4, result.TotalKnots);
        Assert.Equal(2, result.Colors.Count);
        Assert.Equal(3, result.Colors[0].KnotCount);
        Assert.Equal(75, result.Colors[0].Percentage, 6);
        Assert.Equal(1, result.Colors[1].KnotCount);
        Assert.Equal(25, result.Colors[1].Percentage, 6);
    }

    [Fact]
    public void Analyze_RejectsTileOutsideMap()
    {
        var document = CreateDocument();
        var tile = new CarpetPrintTile(1, 1, 1, 3, 0, 2, 2, 4, 4);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrintTileAnalyzer.Analyze(document, tile));
    }

    private static CarpetDocument CreateDocument()
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(255, 0, 0, 0),
            new PaletteColor(255, 255, 0, 0),
            new PaletteColor(255, 0, 255, 0)
        ]);
        var grid = new KnotGrid(4, 3, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(2, 1, 2);
        return new CarpetDocument("Test", grid, palette, new CarpetDensity(35, 35));
    }
}
