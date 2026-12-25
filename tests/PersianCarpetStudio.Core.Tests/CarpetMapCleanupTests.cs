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
}
