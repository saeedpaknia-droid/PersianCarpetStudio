using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizePreflightAnalyzerTests
{
    [Fact]
    public void Analyze_ReportsPaletteIndicesLostByDownsampling()
    {
        var sourceGrid = new KnotGrid(2, 1);
        sourceGrid.SetColorIndex(0, 0, 0);
        sourceGrid.SetColorIndex(1, 0, 1);
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]);
        var source = new CarpetDocument("source", sourceGrid, palette, new CarpetDensity(30, 30));
        var candidate = CarpetResizer.ResizeNearestNeighbor(source, 1, 1);

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.Equal(new[] { 0, 1 }, report.LostPaletteIndices);
        Assert.Equal(2, report.SourceUsedColors);
        Assert.Equal(1, report.TargetUsedColors);
        Assert.True(report.HasWarnings);
    }

    [Fact]
    public void Analyze_FlagsRegionReducedToSingleKnotThickness()
    {
        var grid = new KnotGrid(4, 4);
        var region = new CarpetRegion("Fine medallion", CarpetRegionKind.Medallion,
            0, 0, 4, 4, RegionResizePolicy.PreserveAspect);
        var source = new CarpetDocument("source", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 30), [region]);
        var candidate = SmartCarpetResizer.Resize(source, 1, 1);

        var report = CarpetResizePreflightReport.Analyze(source, candidate);
        var risk = Assert.Single(report.RegionRisks);

        Assert.True(risk.IsAtRisk);
        Assert.Contains("one knot", risk.Reason);
        Assert.True(report.HasWarnings);
    }

    [Fact]
    public void Analyze_LeavesNormallyScaledRegionsWithoutWarnings()
    {
        var grid = new KnotGrid(4, 4);
        var region = new CarpetRegion("Border", CarpetRegionKind.Border,
            0, 0, 4, 4, RegionResizePolicy.RepeatPattern);
        var source = new CarpetDocument("source", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 30), [region]);
        var candidate = SmartCarpetResizer.Resize(source, 8, 8);

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.False(report.HasWarnings);
        Assert.False(Assert.Single(report.RegionRisks).IsAtRisk);
    }
}
