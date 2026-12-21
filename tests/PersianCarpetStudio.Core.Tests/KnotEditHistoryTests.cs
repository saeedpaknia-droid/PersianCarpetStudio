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
