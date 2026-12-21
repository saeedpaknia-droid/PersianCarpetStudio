using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizerTests
{
    [Fact]
    public void ResizeNearestNeighbor_PreservesOnlyOriginalPaletteIndices()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(1, 1, 0);
        var document = new CarpetDocument("test", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 28));

        var result = CarpetResizer.ResizeNearestNeighbor(document, 4, 4);

        Assert.Equal(4, result.Grid.Width);
        Assert.Equal(4, result.Grid.Height);
        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(3, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(0, 3));
        Assert.Equal(0, result.Grid.GetColorIndex(3, 3));
        Assert.Equal(30, result.Density.Horizontal);
        Assert.Equal(28, result.Density.Vertical);
    }
    [Fact]
    public void ResizeNearestNeighbor_ScalesSemanticRegionBounds()
    {
        var grid = new KnotGrid(10, 10);
        var region = new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 1, 2, 2, 3,
            RegionResizePolicy.PreserveAspect);
        var document = new CarpetDocument("test", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 28), [region]);

        var result = CarpetResizer.ResizeNearestNeighbor(document, 20, 30);

        var resizedRegion = Assert.Single(result.Regions);
        Assert.Equal(2, resizedRegion.X);
        Assert.Equal(6, resizedRegion.Y);
        Assert.Equal(4, resizedRegion.Width);
        Assert.Equal(9, resizedRegion.Height);
        resizedRegion.ValidateAgainst(result.Grid);
    }

}
