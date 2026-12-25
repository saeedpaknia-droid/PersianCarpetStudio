using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetGradientGeneratorTests
{
    [Fact]
    public void Apply_HorizontalGradientCreatesIntermediatePaletteColors()
    {
        var grid = new KnotGrid(5, 1, 0);
        var palette = new CarpetPalette([
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 0, 255)
        ]);
        var document = new CarpetDocument("gradient", grid, palette, new CarpetDensity(30, 30));
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 0, 0, 5, 1,
            RegionResizePolicy.Independent);

        var result = CarpetGradientGenerator.Apply(document, region, 0, 1, 5,
            CarpetGradientDirection.Horizontal);

        Assert.Equal(5, result.GradientPaletteIndices.Count);
        Assert.Equal(0, result.Document.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.Document.Grid.GetColorIndex(4, 0));
        Assert.Equal(5, result.Document.Palette.Count);
        Assert.Equal(5, result.ChangedKnotCount);
        Assert.Equal(0, document.Grid.GetColorIndex(0, 0));
    }

    [Fact]
    public void Apply_LeavesKnotsOutsideRequestedRegionUnchanged()
    {
        var grid = new KnotGrid(4, 3, 0);
        var palette = new CarpetPalette([
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255)
        ]);
        var document = new CarpetDocument("gradient", grid, palette, new CarpetDensity(30, 30));
        var region = new CarpetRegion("selection", CarpetRegionKind.Custom, 1, 1, 2, 1,
            RegionResizePolicy.Independent);

        var result = CarpetGradientGenerator.Apply(document, region, 0, 1, 4,
            CarpetGradientDirection.Horizontal);

        Assert.Equal(0, result.Document.Grid.GetColorIndex(0, 1));
        Assert.Equal(0, result.Document.Grid.GetColorIndex(3, 1));
        Assert.NotEqual(0, result.Document.Grid.GetColorIndex(1, 1));
    }

    [Fact]
    public void Apply_RejectsRegionOutsideTheMap()
    {
        var document = new CarpetDocument("gradient", new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));
        var region = new CarpetRegion("outside", CarpetRegionKind.Custom, 1, 1, 2, 2,
            RegionResizePolicy.Independent);

        Assert.Throws<ArgumentException>(() => CarpetGradientGenerator.Apply(document,
            region, 0, 0, 2, CarpetGradientDirection.Horizontal));
    }
}
