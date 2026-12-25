using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPerspectiveCorrectorTests
{
    [Fact]
    public void Correct_IdentityQuadrilateralPreservesGridPaletteDensityAndRegions()
    {
        var grid = new KnotGrid(4, 4);
        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++)
            grid.SetColorIndex(x, y, (x + y) % 2);
        var palette = new CarpetPalette([
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255)
        ]);
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 1, 1, 2, 2,
            RegionResizePolicy.PreserveAspect);
        var document = new CarpetDocument("perspective", grid, palette,
            new CarpetDensity(30, 30), [region]);

        var result = CarpetPerspectiveCorrector.Correct(document,
            new CarpetPerspectiveCorners(
                new CarpetVectorPoint(0, 0),
                new CarpetVectorPoint(4, 0),
                new CarpetVectorPoint(4, 4),
                new CarpetVectorPoint(0, 4)), 4, 4);

        Assert.Equal(grid.ToArray(), result.Grid.ToArray());
        Assert.Equal(30, result.Density.Horizontal, 6);
        Assert.Equal(30, result.Density.Vertical, 6);
        var mappedRegion = Assert.Single(result.Regions);
        Assert.Equal(region.X, mappedRegion.X);
        Assert.Equal(region.Y, mappedRegion.Y);
        Assert.Equal(region.Width, mappedRegion.Width);
        Assert.Equal(region.Height, mappedRegion.Height);
    }

    [Fact]
    public void Correct_RectifiesConvexTrapezoidIntoRequestedDimensions()
    {
        var grid = new KnotGrid(6, 4);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, x < 3 ? 0 : 1);
        var document = new CarpetDocument("trapezoid", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 0, 0)]),
            new CarpetDensity(30, 30));

        var result = CarpetPerspectiveCorrector.Correct(document,
            new CarpetPerspectiveCorners(
                new CarpetVectorPoint(1, 0),
                new CarpetVectorPoint(5, 0),
                new CarpetVectorPoint(4, 4),
                new CarpetVectorPoint(2, 4)), 8, 6);

        Assert.Equal(8, result.Grid.Width);
        Assert.Equal(6, result.Grid.Height);
        Assert.All(result.Grid.ToArray(), index => Assert.InRange(index, 0, 1));
        Assert.True(result.Density.Horizontal > 0);
        Assert.True(result.Density.Vertical > 0);
        Assert.Equal(new[] { 0, 0, 0, 0, 1, 1, 1, 1 },
            Enumerable.Range(0, 8).Select(x => result.Grid.GetColorIndex(x, 0)));
    }

    [Fact]
    public void Correct_RejectsSelfIntersectingQuadrilateral()
    {
        var document = new CarpetDocument("invalid", new KnotGrid(4, 4),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));

        Assert.Throws<ArgumentException>(() => CarpetPerspectiveCorrector.Correct(document,
            new CarpetPerspectiveCorners(
                new CarpetVectorPoint(0, 0),
                new CarpetVectorPoint(4, 4),
                new CarpetVectorPoint(4, 0),
                new CarpetVectorPoint(0, 4)), 4, 4));
    }
}
