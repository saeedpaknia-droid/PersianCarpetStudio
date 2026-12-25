using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetRegionSelectorTests
{
    [Fact]
    public void Select_FourConnectivity_ExcludesDiagonalPixels()
    {
        var grid = new KnotGrid(3, 3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 1, 0);
        var result = CarpetRegionSelector.Select(grid, 0, 0);
        Assert.Equal(1, result.KnotCount);
        Assert.Equal((0, 0, 0, 0), (result.MinimumX, result.MinimumY, result.MaximumX, result.MaximumY));
    }

    [Fact]
    public void Select_EightConnectivity_IncludesDiagonalPixels()
    {
        var grid = new KnotGrid(3, 3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 1, 0);
        var result = CarpetRegionSelector.Select(grid, 0, 0, CarpetRegionConnectivity.Eight);
        Assert.Equal(2, result.KnotCount);
        Assert.Equal(1, result.MaximumX);
        Assert.Equal(1, result.MaximumY);
    }

    [Fact]
    public void Replace_ChangesOnlySelectedRegionAndKeepsSourceImmutable()
    {
        var grid = new KnotGrid(4, 2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 0);
        grid.SetColorIndex(3, 1, 0);
        var selection = CarpetRegionSelector.Select(grid, 0, 0);
        var output = CarpetRegionSelector.Replace(grid, selection, 2);
        Assert.Equal(2, output.GetColorIndex(0, 0));
        Assert.Equal(2, output.GetColorIndex(1, 0));
        Assert.Equal(0, output.GetColorIndex(3, 1));
        Assert.Equal(0, grid.GetColorIndex(0, 0));
        Assert.Equal(0, grid.GetColorIndex(3, 1));
    }

    [Fact]
    public void Replace_RejectsSelectionWhenSourceRegionHasChanged()
    {
        var grid = new KnotGrid(3, 2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 0);
        var selection = CarpetRegionSelector.Select(grid, 0, 0);

        grid.SetColorIndex(1, 0, 2);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            CarpetRegionSelector.Replace(grid, selection, 3));
        Assert.Contains("دوباره ناحیه را انتخاب کنید", exception.Message);
        Assert.Equal(2, grid.GetColorIndex(1, 0));
    }

    [Fact]
    public void Select_ValidatesSeedAndConnectivity()
    {
        var grid = new KnotGrid(2, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetRegionSelector.Select(grid, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetRegionSelector.Select(grid, 0, 0, (CarpetRegionConnectivity)6));
    }

    [Fact]
    public void Replace_RejectsSelectionFromDifferentDimensions()
    {
        var selection = CarpetRegionSelector.Select(new KnotGrid(2, 2), 0, 0);
        Assert.Throws<ArgumentException>(() => CarpetRegionSelector.Replace(new KnotGrid(3, 2), selection, 1));
    }
}
