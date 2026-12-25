using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetEdgeDetectorTests
{
    [Fact]
    public void Detect_MarksBothSidesOfPerceptuallyDifferentBoundary()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(2, 0, 1);
        var document = new CarpetDocument("edge-test", grid,
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(255, 255, 255),
                new PaletteColor(255, 0, 0),
                new PaletteColor(0, 255, 0)
            ]), new CarpetDensity(35, 35));

        var result = CarpetEdgeDetector.Detect(document, 20, 2, 3);

        Assert.Equal(2, result.EdgeKnotCount);
        Assert.Equal(3, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(2, 0));
        Assert.Equal(0, grid.GetColorIndex(0, 0));
        Assert.Equal(1, grid.GetColorIndex(2, 0));
    }

    [Fact]
    public void Detect_LeavesUniformColorMapWithoutEdges()
    {
        var grid = new KnotGrid(4, 4, 0);
        var document = new CarpetDocument("uniform", grid,
            new CarpetPalette([new PaletteColor(80, 90, 100), new PaletteColor(0, 0, 0)]),
            new CarpetDensity(35, 35));

        var result = CarpetEdgeDetector.Detect(document, 10, 1, 0);

        Assert.Equal(0, result.EdgeKnotCount);
        Assert.All(result.Grid.ToArray(), value => Assert.Equal(0, value));
    }

    [Fact]
    public void Detect_RejectsInvalidIndicesAndThreshold()
    {
        var document = new CarpetDocument("invalid", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(35, 35));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetEdgeDetector.Detect(document, 0, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetEdgeDetector.Detect(document, 10, 2, 1));
        Assert.Throws<ArgumentException>(() =>
            CarpetEdgeDetector.Detect(document, 10, 0, 0));
    }
}
