namespace PersianCarpetStudio.Core;

/// <summary>Undo/redo history for individual knot color changes.</summary>
public sealed class KnotEditHistory
{
    private readonly KnotGrid _grid;
    private readonly Stack<Change> _undo = new();
    private readonly Stack<Change> _redo = new();

    public KnotEditHistory(KnotGrid grid, int maximumHistory = 100_000)
    {
        _grid = grid ?? throw new ArgumentNullException(nameof(grid));
        if (maximumHistory <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHistory));
        MaximumHistory = maximumHistory;
    }

    public int MaximumHistory { get; }
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public bool Paint(int x, int y, int colorIndex)
    {
        if (colorIndex < 0) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        var previous = _grid.GetColorIndex(x, y);
        if (previous == colorIndex) return false;
        _grid.SetColorIndex(x, y, colorIndex);
        _undo.Push(new Change(x, y, previous, colorIndex));
        if (_undo.Count > MaximumHistory)
        {
            var retained = _undo.Take(MaximumHistory).Reverse().ToArray();
            _undo.Clear();
            foreach (var item in retained) _undo.Push(item);
        }
        _redo.Clear();
        return true;
    }

    public bool Undo()
    {
        if (!_undo.TryPop(out var change)) return false;
        _grid.SetColorIndex(change.X, change.Y, change.Before);
        _redo.Push(change);
        return true;
    }

    public bool Redo()
    {
        if (!_redo.TryPop(out var change)) return false;
        _grid.SetColorIndex(change.X, change.Y, change.After);
        _undo.Push(change);
        return true;
    }

    private readonly record struct Change(int X, int Y, int Before, int After);
}
