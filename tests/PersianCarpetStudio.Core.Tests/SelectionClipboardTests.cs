using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class SelectionClipboardTests
{
    [Fact]
    public void CopyFrom_ReturnsIndependentExactColorGrid()
    {
        var grid = new KnotGrid(4, 3);
        grid.SetColorIndex(1, 0, 3);
        grid.SetColorIndex(2, 1, 7);
        var selection = KnotSelection.FromDrag(grid, 1, 0, 2, 1);

        var copy = selection.CopyFrom(grid);
        grid.SetColorIndex(1, 0, 9);

        Assert.Equal(2, copy.Width);
        Assert.Equal(2, copy.Height);
        Assert.Equal(new[] { 3, 0, 0, 7 }, copy.ToArray());
    }

    [Fact]
    public void CutSelection_ClearsOnlySelection_AndUndoRedoAreAtomic()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(2, 1, 4);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 0);
        var history = new KnotEditHistory(grid);

        var cut = history.CutSelection(selection);

        Assert.Equal(new[] { 1, 2 }, cut.ToArray());
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 4 }, grid.ToArray());
        Assert.True(history.Undo());
        Assert.Equal(new[] { 1, 2, 0, 0, 0, 4 }, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(new[] { 0, 0, 0, 0, 0, 4 }, grid.ToArray());
    }

    [Fact]
    public void PasteSelection_UsesExactColors_AndUndoRedoAreAtomic()
    {
        var grid = new KnotGrid(4, 3);
        var source = new KnotGrid(2, 2);
        source.SetColorIndex(0, 0, 5);
        source.SetColorIndex(1, 1, 8);
        var history = new KnotEditHistory(grid);

        Assert.Equal(2, history.PasteSelection(source, 1, 1));
        Assert.Equal(5, grid.GetColorIndex(1, 1));
        Assert.Equal(8, grid.GetColorIndex(2, 2));
        Assert.True(history.Undo());
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.True(history.Redo());
        Assert.Equal(8, grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void PasteSelection_RejectsOutOfBoundsWithoutChangingGrid()
    {
        var grid = new KnotGrid(2, 2);
        var source = new KnotGrid(2, 2, 1);
        var history = new KnotEditHistory(grid);

        Assert.Throws<ArgumentException>(() => history.PasteSelection(source, 1, 0));
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void SelectionRejectsSameBoundsFromDifferentGridSize()
    {
        var original = new KnotGrid(4, 4);
        var selection = KnotSelection.FromDrag(original, 0, 0, 1, 1);
        var history = new KnotEditHistory(new KnotGrid(3, 4));

        Assert.Throws<ArgumentException>(() => history.FillSelection(selection, 2));
    }
}