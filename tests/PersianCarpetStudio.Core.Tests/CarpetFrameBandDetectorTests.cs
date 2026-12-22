using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameBandDetectorTests
{
    [Fact]
    public void Suggest_FindsTwoDistinctNestedFrameBands()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 4, 3, 1);
        PaintRing(grid, 12, 3, 2);

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.Contains(suggestions, item => item.Inset == 4 && item.Thickness == 3);
        Assert.Contains(suggestions, item => item.Inset == 12 && item.Thickness == 3);
        Assert.All(suggestions, item => Assert.InRange(item.Confidence, 0.48, 1));
    }

    [Fact]
    public void Suggest_RejectsUniformMap()
    {
        var grid = new KnotGrid(100, 80);
        Assert.Empty(CarpetFrameBandDetector.Suggest(grid));
    }

    [Fact]
    public void Suggest_ReturnsNoBandsForTinyMap()
    {
        var grid = new KnotGrid(12, 12);
        grid.SetColorIndex(0, 0, 1);
        Assert.Empty(CarpetFrameBandDetector.Suggest(grid));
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
