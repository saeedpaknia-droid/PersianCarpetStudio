using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class KnotEditHistoryTests
{
    [Fact]
    public void PaintUndoRedo_RestoresExactIndices()
    {
        var grid = new KnotGrid(2, 1);
        var history = new KnotEditHistory(grid);
        Assert.True(history.Paint(1, 0, 3));
        Assert.Equal(3, grid.GetColorIndex(1, 0));
        Assert.True(history.Undo());
        Assert.Equal(0, grid.GetColorIndex(1, 0));
        Assert.True(history.Redo());
        Assert.Equal(3, grid.GetColorIndex(1, 0));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MirrorSelection_CanBeUndoneAndRedone(bool horizontal)
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(2, 0, 3);
        grid.SetColorIndex(0, 1, 4);
        grid.SetColorIndex(1, 1, 5);
        grid.SetColorIndex(2, 1, 6);
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 1);

        Assert.Equal(6, history.MirrorSelection(selection, horizontal));
        if (horizontal)
        {
            Assert.Equal(new[] { 3, 2, 1, 6, 5, 4 }, grid.ToArray());
        }
        else
        {
            Assert.Equal(new[] { 4, 5, 6, 1, 2, 3 }, grid.ToArray());
        }
        Assert.True(history.Undo());
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, grid.ToArray());
        Assert.True(history.Redo());
    }

    [Fact]
    public void NewPaint_ClearsRedoHistory()
    {
        var grid = new KnotGrid(2, 1);
        var history = new KnotEditHistory(grid);
        history.Paint(0, 0, 1);
        history.Undo();
        history.Paint(1, 0, 2);
        Assert.False(history.CanRedo);
    }
}
