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
}
