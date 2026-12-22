using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameBandAnalyzerTests
{
    [Fact]
    public void Analyze_CombinesDetectedBandAndFourSideThickness()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, inset: 8, thickness: 3, color: 1);

        var results = CarpetFrameBandAnalyzer.Analyze(grid);

        var result = Assert.Single(results.Where(item =>
            item.Band.Inset == 8 && item.Band.Thickness == 3));
        Assert.Equal(new CarpetFrameSideThickness(3, 3, 3, 3), result.SideThickness);
    }

    [Fact]
    public void Analyze_PreservesOriginalKnotIndices()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, inset: 8, thickness: 3, color: 2);
        var before = new int[grid.Width * grid.Height];
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            before[y * grid.Width + x] = grid.GetColorIndex(x, y);

        _ = CarpetFrameBandAnalyzer.Analyze(grid);

        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            Assert.Equal(before[y * grid.Width + x], grid.GetColorIndex(x, y));
    }

    [Fact]
    public void Analyze_RejectsInvalidSimilarityThreshold()
    {
        var grid = new KnotGrid(100, 100);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetFrameBandAnalyzer.Analyze(grid, similarityThreshold: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetFrameBandAnalyzer.Analyze(grid, similarityThreshold: 1.01));
    }

    private static void PaintRing(KnotGrid grid, int inset, int thickness, int color)
    {
        for (var y = inset; y < grid.Height - inset; y++)
        for (var x = inset; x < grid.Width - inset; x++)
        {
            var edgeDistance = Math.Min(Math.Min(x - inset, grid.Width - inset - 1 - x),
                Math.Min(y - inset, grid.Height - inset - 1 - y));
            if (edgeDistance < thickness)
                grid.SetColorIndex(x, y, color);
        }
    }
}
