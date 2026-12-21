using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class SmartCarpetResizerTests
{
    private static CarpetDocument CreateDocument(KnotGrid grid, CarpetRegion region) =>
        new("smart-resize-test", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 28), [region]);

    [Fact]
    public void Resize_RepeatPatternTilesTheOriginalRegion()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Border", CarpetRegionKind.Border, 0, 0, 2, 1, RegionResizePolicy.RepeatPattern));

        var result = SmartCarpetResizer.Resize(document, 4, 1);

        Assert.Equal(new[] { 0, 1, 0, 1 }, result.Grid.ToArray());
    }

    [Fact]
    public void Resize_PreserveAspectCentersRegionWithoutStretching()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(1, 1, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 2, 2, RegionResizePolicy.PreserveAspect));

        var result = SmartCarpetResizer.Resize(document, 4, 2);

        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(0, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(2, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(3, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(0, 1));
        Assert.Equal(1, result.Grid.GetColorIndex(1, 1));
        Assert.Equal(0, result.Grid.GetColorIndex(2, 1));
        Assert.Equal(0, result.Grid.GetColorIndex(3, 1));
    }

    [Fact]
    public void Resize_LeavesIndependentRegionOnStandardResizeMapping()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Custom", CarpetRegionKind.Custom, 0, 0, 2, 1, RegionResizePolicy.Independent));

        var result = SmartCarpetResizer.Resize(document, 4, 1);

        Assert.Equal(new[] { 0, 0, 1, 1 }, result.Grid.ToArray());
    }
}
