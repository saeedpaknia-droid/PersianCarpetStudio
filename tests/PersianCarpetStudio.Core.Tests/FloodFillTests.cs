using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class FloodFillTests
{
    [Fact]
    public void FloodFill_ReplacesFourConnectedRegion_AndUndoRedoAreAtomic()
    {
        var grid = new KnotGrid(3, 3);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(2, 1, 1);
        grid.SetColorIndex(1, 2, 1);
        var history = new KnotEditHistory(grid);

        Assert.Equal(5, history.FloodFill(0, 0, 2));
        Assert.True(history.Undo());
        Assert.Equal(new[] { 0, 1, 0, 1, 0, 1, 0, 1, 0 }, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(2, grid.GetColorIndex(2, 2));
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
