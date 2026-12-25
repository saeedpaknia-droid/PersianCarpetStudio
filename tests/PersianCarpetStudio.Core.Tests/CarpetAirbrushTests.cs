using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetAirbrushTests
{
    [Fact]
    public void Apply_DensityOneFillsEntireCircularBrushAndPreservesSource()
    {
        var grid = new KnotGrid(9, 9, 0);
        var original = grid.ToArray();
        var result = CarpetAirbrush.Apply(grid,
            new CarpetAirbrushOptions(4, 4, 2, 1, 1, 7), 2);
        Assert.Equal(13, result.DepositedKnotCount);
        Assert.Equal(13, result.ChangedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(4, 4));
        Assert.Equal(0, result.Grid.GetColorIndex(6, 6));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Apply_IsDeterministicForSameSeedAndSettings()
    {
        var grid = new KnotGrid(20, 20, 0);
        var options = new CarpetAirbrushOptions(10, 10, 8, 1, 0.4, 123);
        var first = CarpetAirbrush.Apply(grid, options, 2);
        var second = CarpetAirbrush.Apply(grid, options, 2);
        Assert.Equal(first.Grid.ToArray(), second.Grid.ToArray());
        Assert.Equal(first.DepositedKnotCount, second.DepositedKnotCount);
    }

    [Fact]
    public void Apply_ValidatesPaletteDensityRadiusAndCenter()
    {
        var grid = new KnotGrid(4, 4);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetAirbrush.Apply(grid, new CarpetAirbrushOptions(0, 0, 1, 2), 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetAirbrush.Apply(grid, new CarpetAirbrushOptions(0, 0, 1, 0, 0), 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetAirbrush.Apply(grid, new CarpetAirbrushOptions(0, 0, 0, 0), 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetAirbrush.Apply(grid, new CarpetAirbrushOptions(4, 0, 1, 0), 1));
    }
}
