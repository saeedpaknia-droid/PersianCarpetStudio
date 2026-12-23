using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class KnotSelectionTests
{
    [Fact]
    public void FromDrag_NormalizesReverseDrag_AndUsesInclusiveBounds()
    {
        var grid = new KnotGrid(10, 8);

        var selection = KnotSelection.FromDrag(grid, 7, 6, 2, 1);

        Assert.Equal(2, selection.Left);
        Assert.Equal(1, selection.Top);
        Assert.Equal(7, selection.Right);
        Assert.Equal(6, selection.Bottom);
        Assert.Equal(6, selection.Width);
        Assert.Equal(6, selection.Height);
        Assert.Equal(36, selection.KnotCount);
        Assert.True(selection.Contains(2, 1));
        Assert.True(selection.Contains(7, 6));
        Assert.False(selection.Contains(8, 6));
        Assert.False(selection.Contains(2, 0));
    }

    [Fact]
    public void FromDrag_RejectsCoordinatesOutsideGrid()
    {
        var grid = new KnotGrid(4, 3);

        Assert.Throws<ArgumentOutOfRangeException>(() => KnotSelection.FromDrag(grid, 0, 0, 4, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => KnotSelection.FromDrag(grid, 0, -1, 2, 2));
    }

    [Fact]
    public void FromDrag_SupportsSingleKnotSelection()
    {
        var selection = KnotSelection.FromDrag(new KnotGrid(2, 2), 1, 1, 1, 1);

        Assert.Equal(1, selection.Width);
        Assert.Equal(1, selection.Height);
        Assert.Equal(1, selection.KnotCount);
    }

    [Fact]
    public void MirrorCopy_TransformsOnlyTheSelectedRegion_AndLeavesSourceUnchanged()
    {
        var grid = new KnotGrid(5, 4, 9);
        var values = new[,] { { 1, 2, 3 }, { 4, 5, 6 } };
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            grid.SetColorIndex(x + 1, y + 1, values[y, x]);
        var original = grid.ToArray();
        var selection = KnotSelection.FromDrag(grid, 3, 2, 1, 1);

        var mirrored = selection.MirrorCopy(grid, horizontal: true);

        Assert.Equal(new[] { 3, 2, 1, 6, 5, 4 }, mirrored.ToArray());
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void MirrorCopy_VerticalReversesRowsOnly()
    {
        var grid = new KnotGrid(3, 2);
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            grid.SetColorIndex(x, y, y * 3 + x + 1);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 1);

        var mirrored = selection.MirrorCopy(grid, horizontal: false);

        Assert.Equal(new[] { 4, 5, 6, 1, 2, 3 }, mirrored.ToArray());
    }

    [Theory]
    [InlineData(90, 2, 3, new[] { 4, 1, 5, 2, 6, 3 })]
    [InlineData(180, 3, 2, new[] { 6, 5, 4, 3, 2, 1 })]
    [InlineData(270, 2, 3, new[] { 3, 6, 2, 5, 1, 4 })]
    public void RotateCopy_ReturnsCorrectDimensionsAndPreservesExactIndices(int degrees, int width, int height, int[] expected)
    {
        var grid = new KnotGrid(5, 4, 0);
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            grid.SetColorIndex(x + 1, y + 1, y * 3 + x + 1);
        var original = grid.ToArray();
        var selection = KnotSelection.FromDrag(grid, 1, 1, 3, 2);

        var rotated = selection.RotateCopy(grid, degrees);

        Assert.Equal(width, rotated.Width);
        Assert.Equal(height, rotated.Height);
        Assert.Equal(expected, rotated.ToArray());
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void RotateCopy_RejectsUnsupportedAngle()
    {
        var grid = new KnotGrid(2, 2);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => selection.RotateCopy(grid, 45));
    }

    [Fact]
    public void MirrorCopy_RejectsSelectionFromDifferentGridDimensions()
    {
        var selection = KnotSelection.FromDrag(new KnotGrid(3, 2), 0, 0, 1, 1);

        Assert.Throws<ArgumentException>(() => selection.MirrorCopy(new KnotGrid(4, 2), horizontal: true));
    }
}
