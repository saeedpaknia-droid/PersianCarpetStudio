using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPolygonSelectorTests
{
    [Fact]
    public void Select_ContainsInteriorAndBoundaryKnotCenters()
    {
        var grid = new KnotGrid(5, 5, 0);
        var polygon = new[]
        {
            new CarpetSelectionPoint(1, 1), new CarpetSelectionPoint(3, 1),
            new CarpetSelectionPoint(3, 3), new CarpetSelectionPoint(1, 3)
        };
        var result = CarpetPolygonSelector.Select(grid, polygon);
        Assert.Equal(9, result.KnotCount);
        Assert.Equal(1, result.MinimumX);
        Assert.Equal(3, result.MaximumX);
    }

    [Fact]
    public void Replace_ChangesOnlyPolygonAndPreservesSource()
    {
        var grid = new KnotGrid(5, 5, 0);
        var polygon = new[]
        {
            new CarpetSelectionPoint(1, 1), new CarpetSelectionPoint(3, 1),
            new CarpetSelectionPoint(3, 3), new CarpetSelectionPoint(1, 3)
        };
        var selection = CarpetPolygonSelector.Select(grid, polygon);
        var result = CarpetPolygonSelector.Replace(grid, selection, 2);
        Assert.Equal(2, result.GetColorIndex(2, 2));
        Assert.Equal(0, result.GetColorIndex(0, 0));
        Assert.Equal(0, grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void Select_RejectsInvalidPolygon()
    {
        var grid = new KnotGrid(4, 4);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPolygonSelector.Select(grid,
            new[] { new CarpetSelectionPoint(0, 0), new CarpetSelectionPoint(1, 1) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPolygonSelector.Select(grid,
            new[] { new CarpetSelectionPoint(0, 0), new CarpetSelectionPoint(1, 0), new CarpetSelectionPoint(5, 2) }));
    }
}
