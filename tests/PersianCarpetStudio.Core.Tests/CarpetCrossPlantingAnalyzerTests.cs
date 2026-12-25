using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCrossPlantingAnalyzerTests
{
    [Fact]
    public void Analyze_ReportsUsedColorsAndFramesOverTheMachineColorLimit()
    {
        var grid = new KnotGrid(3, 3);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 2);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(0, 2, 2);
        var document = new CarpetDocument("cross planting", grid,
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(255, 0, 0),
                new PaletteColor(0, 0, 255)
            ]), new CarpetDensity(30, 30));

        var report = CarpetCrossPlantingAnalyzer.Analyze(document, plantHeightKnots: 2,
            maximumColorsPerFrame: 2);

        Assert.Equal(2, report.FrameCount);
        Assert.False(report.Frames[0].WithinColorLimit);
        Assert.True(report.Frames[1].WithinColorLimit);
        Assert.Equal(1, report.FramesOverColorLimit);
        Assert.Contains(report.Frames[1].Colors, color => color.PaletteIndex == 2 && color.KnotCount == 1);
    }

    [Fact]
    public void Analyze_RejectsKnotIndexesOutsideTheDocumentPalette()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 2);
        var document = new CarpetDocument("invalid cross planting", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));

        var error = Assert.Throws<InvalidDataException>(() =>
            CarpetCrossPlantingAnalyzer.Analyze(document, plantHeightKnots: int.MaxValue,
                maximumColorsPerFrame: 2));

        Assert.Contains("palette index 2", error.Message);
    }

    [Fact]
    public void Analyze_HandlesPlantHeightLargerThanMapWithoutIntegerOverflow()
    {
        var grid = new KnotGrid(1, 2);
        var document = new CarpetDocument("large frame", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));

        var report = CarpetCrossPlantingAnalyzer.Analyze(document, int.MaxValue, 1);

        Assert.Single(report.Frames);
        Assert.Equal(2, report.Frames[0].EndRowExclusive);
    }
}
