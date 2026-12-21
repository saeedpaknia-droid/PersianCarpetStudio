using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class SelectionFillTests
{
    [Fact]
    public void FillSelection_ChangesOnlySelectedKnots_AndUndoRedoAreAtomic()
    {
        var grid = new KnotGrid(4, 3);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(3, 2, 1);
        var selection = KnotSelection.FromDrag(grid, 2, 2, 1, 0);
        var history = new KnotEditHistory(grid);

        Assert.Equal(4, history.FillSelection(selection, 2));
        Assert.Equal(new[] { 1, 0, 0, 0, 0, 2, 2, 0, 0, 2, 2, 1 }, grid.ToArray());
        Assert.True(history.Undo());
        Assert.Equal(new[] { 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 }, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(2, grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void FillSelection_RejectsSelectionFromDifferentGridWithoutChangingData()
    {
        var grid = new KnotGrid(2, 2);
        var selection = KnotSelection.FromDrag(new KnotGrid(4, 4), 0, 0, 3, 3);
        var history = new KnotEditHistory(grid);

        Assert.Throws<ArgumentException>(() => history.FillSelection(selection, 1));
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void FillSelection_EnforcesSafetyLimitAtomically()
    {
        var grid = new KnotGrid(4, 4);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 3, 3);
        var history = new KnotEditHistory(grid);

        Assert.Throws<InvalidOperationException>(() => history.FillSelection(selection, 1, 15));
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.False(history.CanUndo);
    }
}
