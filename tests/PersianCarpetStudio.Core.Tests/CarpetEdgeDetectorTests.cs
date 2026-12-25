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
    [Fact]
    public void Detect_CanIncludeDiagonalBoundaries()
    {
        var grid = new KnotGrid(3, 3, 0);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(0, 2, 1);
        grid.SetColorIndex(2, 2, 1);
        var document = new CarpetDocument("diagonal", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255),
                new PaletteColor(255, 0, 0)]), new CarpetDensity(35, 35));

        var orthogonal = CarpetEdgeDetector.Detect(document, 20, 2, 0);
        var diagonal = CarpetEdgeDetector.Detect(document, 20, 2, 0, includeDiagonals: true);

        Assert.Equal(0, orthogonal.Grid.GetColorIndex(1, 1));
        Assert.Equal(2, diagonal.Grid.GetColorIndex(1, 1));
        Assert.True(diagonal.EdgeKnotCount > orthogonal.EdgeKnotCount);
    }

    [Fact]
    public void Detect_RejectsSourceIndexOutsidePaletteWithoutChangingSource()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 3);
        var document = new CarpetDocument("invalid-map", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(35, 35));

        Assert.Throws<ArgumentException>(() => CarpetEdgeDetector.Detect(document, 10, 0, 1));
        Assert.Equal(new[] { 0, 3 }, grid.ToArray());
    }

    [Fact]
    public void Detect_ObservesCancellation()
    {
        var document = new CarpetDocument("cancel", new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(35, 35));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            CarpetEdgeDetector.Detect(document, 10, 1, 0, cancellationToken: cancellation.Token));
    }

}
