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

        Assert.Equal(horizontal ? 4 : 6, history.MirrorSelection(selection, horizontal));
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

    [Theory]
    [InlineData(90, new int[] { 4, 1, 5, 2, 6, 3 })]
    [InlineData(180, new int[] { 6, 5, 4, 3, 2, 1 })]
    [InlineData(270, new int[] { 3, 6, 2, 5, 1, 4 })]
    public void RotateSelection_RotatesExactIndicesAndSupportsUndoRedo(int degrees, int[] expected)
    {
        var grid = new KnotGrid(4, 4);
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            grid.SetColorIndex(x, y, y * 3 + x + 1);
        var original = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 1);
        history.RotateSelection(selection, degrees);
        var actual = grid.ToArray();
        var resultWidth = degrees == 180 ? 3 : 2;
        var resultHeight = degrees == 180 ? 2 : 3;
        for (var y = 0; y < resultHeight; y++)
        for (var x = 0; x < resultWidth; x++)
            Assert.Equal(expected[y * resultWidth + x], grid.GetColorIndex(x, y));
        Assert.True(history.Undo());
        Assert.Equal(original, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(actual, grid.ToArray());
    }

    [Fact]
    public void RotateSelection_WhenRotatedBoundsDoNotFit_LeavesGridUnchanged()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(0, 0, 7);
        var original = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 1);
        Assert.Throws<ArgumentException>(() => history.RotateSelection(selection, 90));
        Assert.Equal(original, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void RotateSelection_RejectsUnsupportedAngle()
    {
        var grid = new KnotGrid(2, 2);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 1);
        var history = new KnotEditHistory(grid);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.RotateSelection(selection, 45));
    }

    [Theory]
    [InlineData(true, false, new int[] { 2, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0 })]
    [InlineData(false, true, new int[] { 2, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 0 })]
    [InlineData(true, true, new int[] { 2, 0, 0, 2, 0, 0, 0, 0, 2, 0, 0, 2 })]
    public void PaintSymmetric_PaintsMirroredKnotsAsOneUndoableEdit(bool horizontal, bool vertical, int[] expected)
    {
        var grid = new KnotGrid(4, 3);
        var history = new KnotEditHistory(grid);
        Assert.Equal(horizontal && vertical ? 4 : 2, history.PaintSymmetric(0, 0, 2, horizontal, vertical));
        Assert.Equal(expected, grid.ToArray());
        Assert.True(history.Undo());
        Assert.All(grid.ToArray(), value => Assert.Equal(0, value));
        Assert.True(history.Redo());
        Assert.Equal(expected, grid.ToArray());
    }

    [Fact]
    public void PaintSymmetric_CenterAxisDoesNotCreateDuplicateChanges()
    {
        var grid = new KnotGrid(3, 3);
        var history = new KnotEditHistory(grid);
        Assert.Equal(1, history.PaintSymmetric(1, 1, 5, true, true));
        Assert.Equal(5, grid.GetColorIndex(1, 1));
    }

    [Fact]
    public void RepeatSelection_HorizontallyPreservesColorsAndSupportsUndoRedo()
    {
        var grid = new KnotGrid(8, 2);
        grid.SetColorIndex(0, 0, 3);
        grid.SetColorIndex(1, 0, 7);
        grid.SetColorIndex(0, 1, 4);
        grid.SetColorIndex(1, 1, 8);
        var original = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 1);
        Assert.Equal(8, history.RepeatSelection(selection, 2, 1, horizontal: true));
        Assert.Equal(3, grid.GetColorIndex(3, 0));
        Assert.Equal(7, grid.GetColorIndex(4, 0));
        Assert.Equal(4, grid.GetColorIndex(3, 1));
        Assert.Equal(8, grid.GetColorIndex(4, 1));
        Assert.Equal(3, grid.GetColorIndex(6, 0));
        Assert.True(history.Undo());
        Assert.Equal(original, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(3, grid.GetColorIndex(6, 0));
    }

    [Fact]
    public void RepeatSelection_VerticallyHonorsGap()
    {
        var grid = new KnotGrid(2, 7);
        grid.SetColorIndex(0, 0, 9);
        grid.SetColorIndex(1, 0, 5);
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 0);
        Assert.Equal(4, history.RepeatSelection(selection, 2, 1, horizontal: false));
        Assert.Equal(9, grid.GetColorIndex(0, 2));
        Assert.Equal(5, grid.GetColorIndex(1, 2));
        Assert.Equal(9, grid.GetColorIndex(0, 4));
        Assert.Equal(0, grid.GetColorIndex(0, 1));
    }

    [Fact]
    public void RepeatSelection_WhenCopiesDoNotFitLeavesGridAndHistoryUnchanged()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(0, 0, 6);
        var original = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 0);
        Assert.Throws<ArgumentException>(() => history.RepeatSelection(selection, 2, 1, horizontal: true));
        Assert.Equal(original, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void RepeatSelection_RejectsInvalidCountAndGap()
    {
        var grid = new KnotGrid(5, 1);
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.RepeatSelection(selection, 0, 0, true));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.RepeatSelection(selection, 1, -1, true));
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

    [Fact]
    public void BorderPattern_TopBottomCanBeUndoneAsOneOperation()
    {
        var grid=new KnotGrid(8,6); grid.SetColorIndex(0,0,2); grid.SetColorIndex(1,0,3);
        var before=grid.ToArray(); var history=new KnotEditHistory(grid);
        var selection=KnotSelection.FromDrag(grid,0,0,1,0);
        Assert.True(history.RepeatPatternOnBorder(selection,CarpetBorderSides.Top|CarpetBorderSides.Bottom,1)>0);
        Assert.Equal(2,grid.GetColorIndex(0,0)); Assert.Equal(3,grid.GetColorIndex(1,0));
        Assert.True(history.Undo()); Assert.Equal(before,grid.ToArray()); Assert.True(history.Redo());
    }

    [Fact]
    public void BorderPattern_RejectsConflictingCornerOverlapsWithoutMutation()
    {
        var grid=new KnotGrid(4,4); grid.SetColorIndex(0,0,1); grid.SetColorIndex(1,0,2);
        grid.SetColorIndex(0,1,3); grid.SetColorIndex(1,1,4);
        var before=grid.ToArray(); var history=new KnotEditHistory(grid);
        var selection=KnotSelection.FromDrag(grid,0,0,1,1);
        Assert.Throws<InvalidOperationException>(()=>history.RepeatPatternOnBorder(selection,CarpetBorderSides.All,0));
        Assert.Equal(before,grid.ToArray()); Assert.False(history.CanUndo);
    }

    [Fact]
    public void MultiRowBorderPattern_CreatesNestedRowsAndSupportsUndoRedo()
    {
        var grid = new KnotGrid(8, 8);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(1, 0, 3);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 0);

        Assert.True(history.RepeatMultiRowBorderPattern(selection, CarpetBorderSides.Top, 2, 1, 1) > 0);
        Assert.Equal(2, grid.GetColorIndex(0, 0));
        Assert.Equal(3, grid.GetColorIndex(1, 0));
        Assert.Equal(2, grid.GetColorIndex(0, 2));
        Assert.Equal(3, grid.GetColorIndex(1, 2));
        Assert.True(history.Undo());
        Assert.Equal(before, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(2, grid.GetColorIndex(0, 2));
    }

    [Fact]
    public void MultiRowBorderPattern_RejectsRowsOutsideGridWithoutMutation()
    {
        var grid = new KnotGrid(6, 3);
        grid.SetColorIndex(0, 0, 7);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 0, 0);
        Assert.Throws<ArgumentException>(() =>
            history.RepeatMultiRowBorderPattern(selection, CarpetBorderSides.Top, 3, 0, 1));
        Assert.Equal(before, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void BorderPattern_VerticalRepeatsRectangularSelectionByItsWidthAndSupportsUndoRedo()
    {
        var grid = new KnotGrid(8, 9);
        for (var y = 0; y < 3; y++)
        for (var x = 0; x < 2; x++)
            grid.SetColorIndex(4 + x, 3 + y, y * 2 + x + 1);

        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 4, 3, 5, 5);

        Assert.Equal(18, history.RepeatPatternOnBorder(selection, CarpetBorderSides.Left, gap: 1));

        // The 2x3 source is rotated to a 3x2 vertical tile. Its two-knot
        // repeat length, not its three-knot thickness, determines the stride.
        Assert.Equal(1, grid.GetColorIndex(2, 0));
        Assert.Equal(2, grid.GetColorIndex(2, 1));
        Assert.Equal(3, grid.GetColorIndex(1, 0));
        Assert.Equal(4, grid.GetColorIndex(1, 1));
        Assert.Equal(5, grid.GetColorIndex(0, 0));
        Assert.Equal(6, grid.GetColorIndex(0, 1));
        Assert.Equal(1, grid.GetColorIndex(2, 3));
        Assert.Equal(2, grid.GetColorIndex(2, 4));
        Assert.Equal(0, grid.GetColorIndex(2, 2));
        Assert.Equal(0, grid.GetColorIndex(2, 8));

        var after = grid.ToArray();
        Assert.True(history.Undo());
        Assert.Equal(before, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(after, grid.ToArray());
    }

    [Fact]
    public void BorderPattern_RejectsVerticalMotifThatCannotFitAlongTheSideWithoutMutation()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(2, 0, 3);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 0);

        Assert.Throws<ArgumentException>(() =>
            history.RepeatPatternOnBorder(selection, CarpetBorderSides.Left, gap: 0));

        Assert.Equal(before, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void MultiRowBorderPattern_RejectsVerticalMotifThatCannotFitAlongTheSideWithoutMutation()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(2, 0, 3);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 2, 0);

        Assert.Throws<ArgumentException>(() =>
            history.RepeatMultiRowBorderPattern(selection, CarpetBorderSides.Left, rows: 1,
                motifGap: 0, rowGap: 0));

        Assert.Equal(before, grid.ToArray());
        Assert.False(history.CanUndo);
    }



    [Fact]
    public void RepeatSelection_HorizontalOverflowIsRejectedBeforeReadingDestination()
    {
        var grid = new KnotGrid(6, 2);
        grid.SetColorIndex(0, 0, 7);
        grid.SetColorIndex(1, 0, 8);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 0);

        Assert.Throws<ArgumentException>(() =>
            history.RepeatSelection(selection, count: 2, gap: 1, horizontal: true));

        Assert.Equal(before, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void RepeatSelection_VerticalOverflowIsRejectedBeforeReadingDestination()
    {
        var grid = new KnotGrid(2, 4);
        grid.SetColorIndex(0, 0, 7);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 0, 0);

        Assert.Throws<ArgumentException>(() =>
            history.RepeatSelection(selection, count: 2, gap: 1, horizontal: false));

        Assert.Equal(before, grid.ToArray());
        Assert.False(history.CanUndo);
    }



    [Fact]
    public void MultiRowBorderPattern_LeftRowsUseRotatedMotifThicknessAndSupportUndoRedo()
    {
        var grid = new KnotGrid(10, 12);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(0, 1, 3);
        grid.SetColorIndex(1, 1, 4);
        grid.SetColorIndex(0, 2, 5);
        grid.SetColorIndex(1, 2, 6);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 2);

        var changed = history.RepeatMultiRowBorderPattern(
            selection, CarpetBorderSides.Left, rows: 2, motifGap: 1, rowGap: 1);

        Assert.True(changed > 0);
        // A 2x3 source becomes a 3x2 vertical tile. The second row therefore
        // starts three knots plus the one-knot row gap after the first row.
        Assert.Equal(1, grid.GetColorIndex(2, 0));
        Assert.Equal(3, grid.GetColorIndex(1, 0));
        Assert.Equal(5, grid.GetColorIndex(0, 0));
        Assert.Equal(2, grid.GetColorIndex(2, 1));
        Assert.Equal(4, grid.GetColorIndex(1, 1));
        Assert.Equal(6, grid.GetColorIndex(0, 1));
        Assert.Equal(1, grid.GetColorIndex(6, 0));
        Assert.Equal(3, grid.GetColorIndex(5, 0));
        Assert.Equal(5, grid.GetColorIndex(4, 0));
        Assert.Equal(2, grid.GetColorIndex(6, 1));
        Assert.Equal(4, grid.GetColorIndex(5, 1));
        Assert.Equal(6, grid.GetColorIndex(4, 1));
        Assert.Equal(0, grid.GetColorIndex(3, 0));

        var after = grid.ToArray();
        Assert.True(history.Undo());
        Assert.Equal(before, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(after, grid.ToArray());
    }

    [Fact]
    public void MultiRowBorderPattern_RightRowsUseRotatedMotifThicknessAndSupportUndoRedo()
    {
        var grid = new KnotGrid(10, 12);
        grid.SetColorIndex(7, 0, 1);
        grid.SetColorIndex(8, 0, 2);
        grid.SetColorIndex(7, 1, 3);
        grid.SetColorIndex(8, 1, 4);
        grid.SetColorIndex(7, 2, 5);
        grid.SetColorIndex(8, 2, 6);
        var before = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 7, 0, 8, 2);

        var changed = history.RepeatMultiRowBorderPattern(
            selection, CarpetBorderSides.Right, rows: 2, motifGap: 1, rowGap: 1);

        Assert.True(changed > 0);
        Assert.Equal(1, grid.GetColorIndex(9, 0));
        Assert.Equal(3, grid.GetColorIndex(8, 0));
        Assert.Equal(5, grid.GetColorIndex(7, 0));
        Assert.Equal(2, grid.GetColorIndex(9, 1));
        Assert.Equal(4, grid.GetColorIndex(8, 1));
        Assert.Equal(6, grid.GetColorIndex(7, 1));
        Assert.Equal(1, grid.GetColorIndex(5, 0));
        Assert.Equal(3, grid.GetColorIndex(4, 0));
        Assert.Equal(5, grid.GetColorIndex(3, 0));
        Assert.Equal(2, grid.GetColorIndex(5, 1));
        Assert.Equal(4, grid.GetColorIndex(4, 1));
        Assert.Equal(6, grid.GetColorIndex(3, 1));
        Assert.Equal(0, grid.GetColorIndex(6, 0));

        var after = grid.ToArray();
        Assert.True(history.Undo());
        Assert.Equal(before, grid.ToArray());
        Assert.True(history.Redo());
        Assert.Equal(after, grid.ToArray());
    }

    [Fact]
    public void MultiRowBorderPattern_OverlappingSidesAndSafetyLimitFailWithoutMutation()
    {
        var grid = new KnotGrid(10, 12);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(0, 1, 3);
        grid.SetColorIndex(1, 1, 4);
        var original = grid.ToArray();
        var history = new KnotEditHistory(grid);
        var selection = KnotSelection.FromDrag(grid, 0, 0, 1, 1);

        Assert.Throws<InvalidOperationException>(() =>
            history.RepeatMultiRowBorderPattern(
                selection, CarpetBorderSides.Top | CarpetBorderSides.Left,
                rows: 1, motifGap: 0, rowGap: 0));
        Assert.Equal(original, grid.ToArray());
        Assert.False(history.CanUndo);

        Assert.Throws<InvalidOperationException>(() =>
            history.RepeatMultiRowBorderPattern(
                selection, CarpetBorderSides.Left,
                rows: 2, motifGap: 0, rowGap: 0, maximumCells: 3));
        Assert.Equal(original, grid.ToArray());
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void UndoHistory_RetainsNewestOperationsWhenCapacityIsReached()
    {
        var grid = new KnotGrid(3, 1);
        var history = new KnotEditHistory(grid, maximumHistory: 2);

        history.Paint(0, 0, 1);
        history.Paint(1, 0, 2);
        history.Paint(2, 0, 3);

        Assert.True(history.Undo());
        Assert.Equal(0, grid.GetColorIndex(2, 0));
        Assert.True(history.Undo());
        Assert.Equal(0, grid.GetColorIndex(1, 0));
        Assert.Equal(1, grid.GetColorIndex(0, 0));
        Assert.False(history.CanUndo);

        Assert.True(history.Redo());
        Assert.Equal(2, grid.GetColorIndex(1, 0));
        Assert.True(history.Redo());
        Assert.Equal(3, grid.GetColorIndex(2, 0));
        Assert.False(history.CanRedo);
    }
}
