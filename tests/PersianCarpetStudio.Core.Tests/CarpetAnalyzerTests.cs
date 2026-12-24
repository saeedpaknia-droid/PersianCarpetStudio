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
        Assert.Equal(1, result.WidthCentimeters);
        Assert.Equal(2, result.HeightCentimeters);
        Assert.Equal(3, result.Colors[0].KnotCount);
        Assert.Equal(1, result.Colors[1].KnotCount);
        Assert.Equal(25, result.Colors[1].Percentage);
    }

    [Fact]
    public void Analyze_OmitsDetailRowsWhenDistinctColorsExceedInteractiveLimit()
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

        var result = CarpetAnalyzer.Analyze(document);

        Assert.Equal(colorCount, result.UsedColorCount);
        Assert.Equal(colorCount, result.OmittedColorCount);
        Assert.Empty(result.Colors);
        Assert.Equal(colorCount, result.TotalKnots);
    }

    [Fact]
    public void Analyze_ReturnsCompleteUsedColorRowsWhenWithinInteractiveLimit()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 1);
        var palette = new CarpetPalette(
        [
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255),
            new PaletteColor(128, 128, 128)
        ]);
        var document = new CarpetDocument("few-colors", grid, palette, new CarpetDensity(30, 30));

        var result = CarpetAnalyzer.Analyze(document);

        Assert.Equal(2, result.UsedColorCount);
        Assert.Equal(0, result.OmittedColorCount);
        Assert.Equal(2, result.Colors.Count);
        Assert.Equal(1, result.Colors[0].PaletteIndex);
        Assert.Equal(0, result.Colors[1].PaletteIndex);
        Assert.All(result.Colors, color => Assert.True(color.KnotCount > 0));
    }

    [Fact]
    public void Analyze_RejectsExcessiveDetailedColorLimit()
    {
        var document = new CarpetDocument("limit", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetAnalyzer.Analyze(document, maximumColorDetails: 4097));
    }
}
