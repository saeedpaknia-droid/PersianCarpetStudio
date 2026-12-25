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
        Assert.True(report.Frames[0].WithinColorLimit);
        Assert.False(report.Frames[1].WithinColorLimit);
        Assert.Equal(1, report.FramesOverColorLimit);
        Assert.Contains(report.Frames[1].Colors, color => color.PaletteIndex == 2 && color.KnotCount == 1);
    }
}
