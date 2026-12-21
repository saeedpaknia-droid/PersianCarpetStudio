namespace PersianCarpetStudio.Core;

/// <summary>Undo/redo history for knot edits and atomic contiguous flood fills.</summary>
public sealed class KnotEditHistory
{
    private readonly KnotGrid _grid;
    private readonly Stack<Change[]> _undo = new();
    private readonly Stack<Change[]> _redo = new();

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
        PushUndo([new Change(x, y, previous, colorIndex)]);
        _redo.Clear();
        return true;
    }

    /// <summary>Replaces the 4-connected region; a complete fill is one undo operation.</summary>
    public int FloodFill(int x, int y, int colorIndex, int maximumCells = 1_000_000)
    {
        if (colorIndex < 0) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        if (maximumCells <= 0) throw new ArgumentOutOfRangeException(nameof(maximumCells));
        var target = _grid.GetColorIndex(x, y);
        if (target == colorIndex) return 0;
        var width = _grid.Width;
        var height = _grid.Height;
        var start = checked(y * width + x);
        var queue = new Queue<int>();
        var visited = new HashSet<int>();
        var cells = new List<int>();
        queue.Enqueue(start);
        visited.Add(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var cx = current % width;
            var cy = current / width;
            if (_grid.GetColorIndex(cx, cy) != target) continue;
            cells.Add(current);
            if (cells.Count > maximumCells)
                throw new InvalidOperationException($"Flood fill exceeds the safety limit of {maximumCells:N0} knots.");
            Add(cx - 1, cy); Add(cx + 1, cy); Add(cx, cy - 1); Add(cx, cy + 1);
        }

        var changes = new Change[cells.Count];
        for (var i = 0; i < cells.Count; i++)
        {
            var index = cells[i];
            var cx = index % width;
            var cy = index / width;
            changes[i] = new Change(cx, cy, target, colorIndex);
            _grid.SetColorIndex(cx, cy, colorIndex);
        }
        if (changes.Length > 0) { PushUndo(changes); _redo.Clear(); }
        return changes.Length;

        void Add(int nx, int ny)
        {
            if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) return;
            var index = ny * width + nx;
            if (visited.Add(index)) queue.Enqueue(index);
        }
    }

    public bool Undo()
    {
        if (!_undo.TryPop(out var changes)) return false;
        for (var i = changes.Length - 1; i >= 0; i--)
        {
            var c = changes[i];
            _grid.SetColorIndex(c.X, c.Y, c.Before);
        }
        _redo.Push(changes);
        return true;
    }

    public bool Redo()
    {
        if (!_redo.TryPop(out var changes)) return false;
        foreach (var c in changes) _grid.SetColorIndex(c.X, c.Y, c.After);
        _undo.Push(changes);
        return true;
    }

    private void PushUndo(Change[] changes)
    {
        _undo.Push(changes);
        if (_undo.Count <= MaximumHistory) return;
        var retained = _undo.Take(MaximumHistory).Reverse().ToArray();
        _undo.Clear();
        foreach (var item in retained) _undo.Push(item);
    }

    private readonly record struct Change(int X, int Y, int Before, int After);
}
