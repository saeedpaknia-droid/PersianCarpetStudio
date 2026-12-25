using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMapColorOperationsTests
{
    [Fact]
    public void ReplaceIndex_FindsAllMatchesAndLeavesSourceUnchanged()
    {
        var grid = new KnotGrid(3, 2, 1);
        grid.SetColorIndex(1, 0, 2);
        var result = CarpetMapColorOperations.ReplaceIndex(grid, 1, 0, 3);
        Assert.Equal(5, result.MatchingKnotCount);
        Assert.Equal(5, result.ChangedKnotCount);
        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, grid.GetColorIndex(0, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(1, 0));
    }

    [Fact]
    public void SwapIndexes_SwapsOnlyTheTwoRequestedIndices()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        var result = CarpetMapColorOperations.SwapIndexes(grid, 1, 2, 3);
        Assert.Equal(new[] { 2, 1, 0 }, result.Grid.ToArray());
        Assert.Equal(2, result.ChangedKnotCount);
    }

    [Fact]
    public void ShiftRange_WrapsWithinSelectedIndexRange()
    {
        var grid = new KnotGrid(5, 1);
        for (var x = 0; x < 5; x++) grid.SetColorIndex(x, 0, x);
        var result = CarpetMapColorOperations.ShiftRange(grid, 1, 3, 1, 5);
        Assert.Equal(new[] { 0, 2, 3, 1, 4 }, result.Grid.ToArray());
        Assert.Equal(3, result.ChangedKnotCount);
        Assert.Equal(3, result.MatchingKnotCount);
    }

    [Fact]
    public void ShiftRange_NormalizesNegativeOffsets()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 2);
        var result = CarpetMapColorOperations.ShiftRange(grid, 0, 2, -1, 3);
        Assert.Equal(new[] { 2, 0, 1 }, result.Grid.ToArray());
    }

    [Fact]
    public void ShiftRange_RejectsSourceIndicesOutsidePalette()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 4);

        Assert.Throws<ArgumentException>(() =>
            CarpetMapColorOperations.ShiftRange(grid, 0, 1, 1, 3));
        Assert.Equal(new[] { 0, 1, 4 }, grid.ToArray());
    }

    [Fact]
    public void ReplaceAndSwap_RejectSourceIndicesOutsidePalette()
    {
        var replaceGrid = new KnotGrid(2, 1);
        replaceGrid.SetColorIndex(0, 0, 0);
        replaceGrid.SetColorIndex(1, 0, 3);
        Assert.Throws<ArgumentException>(() =>
            CarpetMapColorOperations.ReplaceIndex(replaceGrid, 0, 1, 2));
        Assert.Equal(new[] { 0, 3 }, replaceGrid.ToArray());

        var swapGrid = new KnotGrid(2, 1);
        swapGrid.SetColorIndex(0, 0, 1);
        swapGrid.SetColorIndex(1, 0, 3);
        Assert.Throws<ArgumentException>(() =>
            CarpetMapColorOperations.SwapIndexes(swapGrid, 0, 1, 2));
        Assert.Equal(new[] { 1, 3 }, swapGrid.ToArray());
    }

    [Fact]
    public void ShiftRange_RejectsPaletteLargerThanWeavingLimit()
    {
        var grid = new KnotGrid(1, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetMapColorOperations.ShiftRange(grid, 0, 256, 1, 257));
    }

    [Fact]
    public void ShiftRange_ZeroOffsetReturnsIdenticalCopy()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 2);

        var result = CarpetMapColorOperations.ShiftRange(grid, 0, 2, 0, 3);

        Assert.Equal(grid.ToArray(), result.Grid.ToArray());
        Assert.NotSame(grid, result.Grid);
        Assert.Equal(0, result.ChangedKnotCount);
        Assert.Equal(3, result.MatchingKnotCount);
    }

    [Fact]
    public void Operations_ValidatePaletteIndices()
    {
        var grid = new KnotGrid(2, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMapColorOperations.ReplaceIndex(grid, 0, 2, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMapColorOperations.ShiftRange(grid, 1, 0, 1, 2));
    }
}
