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


    [Fact]
    public void Resize_PreservesPhysicalSizeWhenRequestedAndKeepsYarnProfiles()
    {
        var grid = new KnotGrid(10, 20);
        var palette = new CarpetPalette([new PaletteColor(0,0,0)]);
        var profile = new YarnMaterialProfile("Wool", 12, 30, 50);
        var source = new CarpetDocument("physical", grid, palette, new CarpetDensity(30, 28),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile> { [0] = profile });

        var result = CarpetResizer.ResizeNearestNeighbor(source, 20, 10, preservePhysicalSize: true);

        Assert.Equal(60, result.Density.Horizontal);
        Assert.Equal(14, result.Density.Vertical);
        Assert.Equal(profile, result.YarnProfiles[0]);
    }

    [Fact]
    public void ResizeNearestNeighbor_DownscalingSamplesExactSourceIndicesWithoutBlending()
    {
        var grid = new KnotGrid(4, 4);
        var sourceIndices = new[,]
        {
            { 0, 1, 2, 1 },
            { 2, 0, 1, 2 },
            { 1, 2, 0, 1 },
            { 2, 1, 2, 0 },
        };
        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++)
            grid.SetColorIndex(x, y, sourceIndices[y, x]);

        var document = new CarpetDocument("downscale", grid,
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(127, 127, 127),
                new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 28));

        var result = CarpetResizer.ResizeNearestNeighbor(document, 2, 2);

        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(0, 1));
        Assert.Equal(0, result.Grid.GetColorIndex(1, 1));
        Assert.All(result.Grid.ToArray(), index => Assert.Contains(index, new[] { 0, 1, 2 }));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(2, 0)]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    public void ResizeNearestNeighbor_RejectsNonPositiveDimensions(int width, int height)
    {
        var source = new CarpetDocument("source", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(1, 1));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => CarpetResizer.ResizeNearestNeighbor(source, width, height));
    }

}
