using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class KnotGridTests
{
    [Fact]
    public void Grid_PreservesExactColorIndices()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(2, 1, 17);

        Assert.Equal(17, grid.GetColorIndex(2, 1));
        Assert.Equal(0, grid.GetColorIndex(0, 0));
    }

    [Fact]
    public void Grid_RejectsCoordinatesOutsideBounds()
    {
        var grid = new KnotGrid(2, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() => grid.GetColorIndex(2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetColorIndex(0, -1, 1));
    }

    [Fact]
    public void GridArray_IsDefensiveCopy()
    {
        var grid = new KnotGrid(1, 1);
        var copy = grid.ToArray();
        copy[0] = 99;

        Assert.Equal(0, grid.GetColorIndex(0, 0));
    }

    [Fact]
    public void Grid_RejectsMoreThanTheSharedKnotLimitBeforeAllocation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new KnotGrid(CarpetGridLimits.MaximumKnotCount + 1, 1));
    }

    [Fact]
    public void Grid_RejectsExtremeDimensionProductsBeforeIntegerOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new KnotGrid(int.MaxValue, int.MaxValue));
    }
}
