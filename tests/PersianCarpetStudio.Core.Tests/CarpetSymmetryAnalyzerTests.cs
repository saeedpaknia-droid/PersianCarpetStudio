using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSymmetryAnalyzerTests
{
    [Fact]
    public void Analyze_ReturnsOneHundredPercentForFullySymmetricGrid()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(3, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(3, 1, 1);
        var document = new CarpetDocument("symmetric", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 30));

        var result = CarpetSymmetryAnalyzer.Analyze(document);

        Assert.Equal(100, result.HorizontalPercent);
        Assert.Equal(100, result.VerticalPercent);
    }

    [Fact]
    public void Analyze_ReportsHorizontalAndVerticalScoresIndependently()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 1);
        var document = new CarpetDocument("partly-symmetric", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 30));

        var result = CarpetSymmetryAnalyzer.Analyze(document);

        Assert.Equal(100, result.HorizontalPercent);
        Assert.Equal(0, result.VerticalPercent);
    }
}
