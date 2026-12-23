using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class FloodFillTests
{
    [Fact]
    public void FloodFill_ReplacesFourConnectedRegion_AndUndoRedoAreAtomic()
    {
        var grid = new KnotGrid(3, 3);
        // Five zero-valued knots form one 4-connected path; the remaining
        // four knots are barriers and must not be changed.
        grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(2, 1, 1);
        grid.SetColorIndex(0, 2, 1);
        var history = new KnotEditHistory(grid);

        Assert.Equal(5, history.FloodFill(0, 0, 2));
        Assert.Equal(new[] { 2, 2, 1, 1, 2, 1, 1, 2, 2 }, grid.ToArray());
        Assert.True(history.Undo());
        Assert.Equal(new[] { 0, 0, 1, 1, 0, 1, 1, 0, 0 }, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(2, grid.GetColorIndex(2, 2));
        Assert.Equal(1, grid.GetColorIndex(2, 0));
    }

    [Fact]
    public void FloodFill_ExceedingLimitDoesNotChangeGridOrHistory()
    {
        var grid = new KnotGrid(3, 3);
        var history = new KnotEditHistory(grid);
        Assert.Throws<InvalidOperationException>(() => history.FloodFill(0, 0, 1, 4));
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.False(history.CanUndo);
    }
}
