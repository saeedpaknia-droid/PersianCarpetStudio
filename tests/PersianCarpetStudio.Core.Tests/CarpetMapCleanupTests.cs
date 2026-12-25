using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMapCleanupTests
{
    [Fact]
    public void RemoveSmallComponents_ReplacesIsolatedSpotWithBoundaryMajority()
    {
        var grid = new KnotGrid(5, 5, 1);
        grid.SetColorIndex(2, 2, 2);
        var original = grid.ToArray();

        var result = CarpetMapCleanup.RemoveSmallComponents(grid, maximumComponentKnots: 1,
            paletteIndex: 2);

        Assert.Equal(1, result.ProcessedComponentCount);
        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(2, 2));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void RemoveSmallComponents_DoesNotRemoveLargeOrUnselectedComponents()
    {
        var grid = new KnotGrid(5, 5, 1);
        for (var y = 1; y <= 3; y++)
        for (var x = 1; x <= 3; x++)
            grid.SetColorIndex(x, y, 2);

        var result = CarpetMapCleanup.RemoveSmallComponents(grid, maximumComponentKnots: 2,
            paletteIndex: 2);

        Assert.Equal(0, result.ChangedKnotCount);
        Assert.Equal(2, result.Grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void RemoveSmallComponents_UsesFourWayConnectivityForComponents()
    {
        var grid = new KnotGrid(2, 2, 1);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(1, 1, 2);

        var result = CarpetMapCleanup.RemoveSmallComponents(grid, maximumComponentKnots: 1,
            paletteIndex: 2);

        Assert.Equal(2, result.ProcessedComponentCount);
        Assert.Equal(2, result.ChangedKnotCount);
        Assert.Equal(new[] { 1, 1, 1, 1 }, result.Grid.ToArray());
        Assert.Equal(new[] { 2, 1, 1, 2 }, grid.ToArray());
    }

    [Fact]
    public void RemoveSmallComponents_ObservesCancellation()
    {
        var grid = new KnotGrid(2, 2, 1);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            CarpetMapCleanup.RemoveSmallComponents(grid, 1, cancellationToken: cancellation.Token));
    }

    [Fact]
    public void ApplyNeighborFilter_ReplacesIsolatedCenterColorUsingOriginalNeighborhood()
    {
        var grid = new KnotGrid(5, 5, 1);
        grid.SetColorIndex(2, 2, 2);
        var original = grid.ToArray();

        var result = CarpetMapCleanup.ApplyNeighborFilter(grid, minimumNeighborVotes: 5,
            paletteIndex: 2);

        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(2, 2));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void ApplyNeighborFilter_DoesNotCascadeChangesDuringScan()
    {
        var grid = new KnotGrid(3, 1, 2);
        grid.SetColorIndex(0, 0, 1);

        var result = CarpetMapCleanup.ApplyNeighborFilter(grid, minimumNeighborVotes: 1);

        Assert.Equal(new[] { 2, 1, 2 }, result.Grid.ToArray());
        Assert.Equal(new[] { 1, 2, 2 }, grid.ToArray());
        Assert.Equal(1, result.ChangedKnotCount);
    }
    [Fact]
    public void ApplyNeighborFilter_FourWayUsesOnlyOrthogonalNeighbors()
    {
        var grid = new KnotGrid(3, 3, 1);
        grid.SetColorIndex(1, 1, 2);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(2, 0, 2);
        grid.SetColorIndex(0, 2, 2);
        grid.SetColorIndex(2, 2, 2);

        var result = CarpetMapCleanup.ApplyNeighborFilter(grid, minimumNeighborVotes: 4,
            paletteIndex: 2, connectivity: CarpetNeighborConnectivity.FourWay);

        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(1, 1));
        Assert.Equal(2, result.Grid.GetColorIndex(0, 0));
    }

    [Fact]
    public void ApplyNeighborFilter_FourWayRejectsMoreThanFourVotes()
    {
        var grid = new KnotGrid(3, 3, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetMapCleanup.ApplyNeighborFilter(grid, 5,
                connectivity: CarpetNeighborConnectivity.FourWay));
    }

    [Fact]
    public void ApplyNeighborFilter_EightWayRemainsDefault()
    {
        var grid = new KnotGrid(3, 3, 1);
        grid.SetColorIndex(1, 1, 2);

        var result = CarpetMapCleanup.ApplyNeighborFilter(grid, minimumNeighborVotes: 5,
            paletteIndex: 2);

        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(1, 1));
    }

    [Fact]
    public void RemoveSmallComponents_EightWayTreatsDiagonalKnotsAsOneComponent()
    {
        var grid = new KnotGrid(2, 2, 1);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(1, 1, 2);

        var result = CarpetMapCleanup.RemoveSmallComponents(grid, 1,
            paletteIndex: 2, connectivity: CarpetNeighborConnectivity.EightWay);

        Assert.Equal(0, result.ProcessedComponentCount);
        Assert.Equal(0, result.ChangedKnotCount);
        Assert.Equal(new[] { 2, 1, 1, 2 }, result.Grid.ToArray());
    }

    [Fact]
    public void RemoveSmallComponents_FourWayKeepsDiagonalComponentsSeparateByDefault()
    {
        var grid = new KnotGrid(2, 2, 1);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(1, 1, 2);

        var result = CarpetMapCleanup.RemoveSmallComponents(grid, 1, paletteIndex: 2);

        Assert.Equal(2, result.ProcessedComponentCount);
        Assert.Equal(new[] { 1, 1, 1, 1 }, result.Grid.ToArray());
    }

}
