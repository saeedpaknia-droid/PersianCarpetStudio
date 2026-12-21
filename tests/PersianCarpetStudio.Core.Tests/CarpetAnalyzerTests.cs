using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetAnalyzerTests
{
    [Fact]
    public void Analyze_CountsPaletteUsageAndPhysicalDimensions()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(1, 0, 1);
        var document = new CarpetDocument("analysis", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(14, 7));

        var result = CarpetAnalyzer.Analyze(document);

        Assert.Equal(4, result.TotalKnots);
        Assert.Equal(2, result.UsedColorCount);
        Assert.Equal(3.5, result.WidthCentimeters);
        Assert.Equal(4, result.HeightCentimeters);
        Assert.Equal(3, result.Colors[0].KnotCount);
        Assert.Equal(1, result.Colors[1].KnotCount);
        Assert.Equal(25, result.Colors[1].Percentage);
    }
}
