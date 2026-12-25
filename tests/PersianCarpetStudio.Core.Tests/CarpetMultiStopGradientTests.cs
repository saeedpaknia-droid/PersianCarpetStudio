using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMultiStopGradientTests
{
    [Fact]
    public void Apply_InterpolatesThroughAllStopsAndPreservesExistingPaletteIndices()
    {
        var grid = new KnotGrid(5, 1, 0);
        var palette = new CarpetPalette([
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 255, 0),
            new PaletteColor(0, 0, 255),
            new PaletteColor(12, 34, 56)
        ]);
        var document = new CarpetDocument("multi-gradient", grid, palette, new CarpetDensity(30, 30));
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 0, 0, 5, 1,
            RegionResizePolicy.Independent);
        CarpetGradientStop[] stops =
        [
            new(0, 0),
            new(0.5, 1),
            new(1, 2)
        ];

        var result = CarpetMultiStopGradient.Apply(document, region, stops, 5,
            CarpetGradientDirection.Horizontal);

        Assert.Equal(5, result.GradientPaletteIndices.Count);
        Assert.Equal(0, result.Document.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.Document.Grid.GetColorIndex(2, 0));
        Assert.Equal(2, result.Document.Grid.GetColorIndex(4, 0));
        Assert.Equal(palette[3], result.Document.Palette[3]);
        Assert.Equal(4, document.Palette.Count);
        Assert.Equal(0, document.Grid.GetColorIndex(4, 0));
    }

    [Fact]
    public void Apply_PreservesKnotsOutsideRegionAndSupportsRadialGradient()
    {
        var grid = new KnotGrid(5, 5, 0);
        var document = new CarpetDocument("radial", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 30));
        var region = new CarpetRegion("center", CarpetRegionKind.Custom, 1, 1, 3, 3,
            RegionResizePolicy.Independent);
        CarpetGradientStop[] stops = [new(0, 0), new(1, 1)];

        var result = CarpetMultiStopGradient.Apply(document, region, stops, 3,
            CarpetGradientDirection.Radial);

        Assert.Equal(0, result.Document.Grid.GetColorIndex(2, 2));
        Assert.Equal(0, result.Document.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.Document.Grid.GetColorIndex(1, 1));
        Assert.Equal(8, result.ChangedKnotCount);
    }

    [Fact]
    public void Apply_ContourGradientRunsFromOuterBorderTowardCenter()
    {
        var document = new CarpetDocument("contour", new KnotGrid(5, 5, 0),
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 30));
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 0, 0, 5, 5,
            RegionResizePolicy.Independent);
        CarpetGradientStop[] stops = [new(0, 0), new(1, 1)];

        var result = CarpetMultiStopGradient.Apply(document, region, stops, 3,
            CarpetGradientDirection.Contour);

        Assert.Equal(0, result.Document.Grid.GetColorIndex(0, 0));
        Assert.Equal(0, result.Document.Grid.GetColorIndex(2, 0));
        Assert.Equal(1, result.Document.Grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void Apply_RejectsUnorderedOrIncompleteStops()
    {
        var document = new CarpetDocument("invalid-stops", new KnotGrid(2, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 30));
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 0, 0, 2, 1,
            RegionResizePolicy.Independent);

        Assert.Throws<ArgumentException>(() => CarpetMultiStopGradient.Apply(document, region,
            [new(0, 0), new(0.8, 1)], 2, CarpetGradientDirection.Horizontal));
        Assert.Throws<ArgumentException>(() => CarpetMultiStopGradient.Apply(document, region,
            [new(0, 0), new(0.7, 1), new(0.6, 0), new(1, 1)], 4,
            CarpetGradientDirection.Horizontal));
    }

    [Fact]
    public void Apply_RejectsInvalidPaletteIndexAndInvalidStepCount()
    {
        var document = new CarpetDocument("invalid", new KnotGrid(2, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));
        var region = new CarpetRegion("field", CarpetRegionKind.Field, 0, 0, 2, 1,
            RegionResizePolicy.Independent);

        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMultiStopGradient.Apply(document, region,
            [new(0, 0), new(1, 4)], 2, CarpetGradientDirection.Horizontal));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMultiStopGradient.Apply(document, region,
            [new(0, 0), new(1, 0)], 1, CarpetGradientDirection.Horizontal));
    }
}
