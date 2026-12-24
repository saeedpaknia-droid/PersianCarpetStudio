namespace PersianCarpetStudio.Core;

/// <summary>Undo/redo history for knot edits and atomic region operations.</summary>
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

    /// <summary>Paints a knot and its selected horizontal/vertical mirror counterparts as one undoable edit.</summary>
    public int PaintSymmetric(int x, int y, int colorIndex, bool mirrorHorizontal, bool mirrorVertical)
    {
        if (colorIndex < 0) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        _ = _grid.GetColorIndex(x, y);
        var points = new HashSet<(int X, int Y)> { (x, y) };
        if (mirrorHorizontal) points.Add((_grid.Width - 1 - x, y));
        if (mirrorVertical) points.Add((x, _grid.Height - 1 - y));
        if (mirrorHorizontal && mirrorVertical)
            points.Add((_grid.Width - 1 - x, _grid.Height - 1 - y));

        var changes = new List<Change>();
        foreach (var point in points)
        {
            var before = _grid.GetColorIndex(point.X, point.Y);
            if (before != colorIndex) changes.Add(new Change(point.X, point.Y, before, colorIndex));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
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
            changes[i] = new Change(index % width, index / width, target, colorIndex);
        }
        Apply(changes);
        return changes.Length;

        void Add(int nx, int ny)
        {
            if ((uint)nx >= (uint)width || (uint)ny >= (uint)height) return;
            var index = ny * width + nx;
            if (visited.Add(index)) queue.Enqueue(index);
        }
    }

    /// <summary>Fills every knot in a rectangular selection as one atomic undo operation.</summary>
    public int FillSelection(KnotSelection selection, int colorIndex, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (colorIndex < 0) throw new ArgumentOutOfRangeException(nameof(colorIndex));
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);

        var changes = new List<Change>();
        for (var y = selection.Top; y <= selection.Bottom; y++)
        for (var x = selection.Left; x <= selection.Right; x++)
        {
            var previous = _grid.GetColorIndex(x, y);
            if (previous != colorIndex) changes.Add(new Change(x, y, previous, colorIndex));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }

    /// <summary>Cuts a selection to an independent grid and clears it to palette index zero.</summary>
    public KnotGrid CutSelection(KnotSelection selection, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        var copy = selection.CopyFrom(_grid);
        var changes = new List<Change>();
        for (var y = selection.Top; y <= selection.Bottom; y++)
        for (var x = selection.Left; x <= selection.Right; x++)
        {
            var previous = _grid.GetColorIndex(x, y);
            if (previous != 0) changes.Add(new Change(x, y, previous, 0));
        }
        Apply(changes.ToArray());
        return copy;
    }

    /// <summary>Pastes a copied grid at the destination as one undoable operation.</summary>
    public int PasteSelection(KnotGrid source, int destinationX, int destinationY, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (destinationX < 0) throw new ArgumentOutOfRangeException(nameof(destinationX));
        if (destinationY < 0) throw new ArgumentOutOfRangeException(nameof(destinationY));
        if (maximumCells <= 0) throw new ArgumentOutOfRangeException(nameof(maximumCells));
        if ((long)source.Width * source.Height > maximumCells)
            throw new InvalidOperationException($"Paste exceeds the safety limit of {maximumCells:N0} knots.");
        if ((long)destinationX + source.Width > _grid.Width || (long)destinationY + source.Height > _grid.Height)
            throw new ArgumentException("Pasted region does not fit inside the destination grid.");

        var changes = new List<Change>();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var previous = _grid.GetColorIndex(destinationX + x, destinationY + y);
            var next = source.GetColorIndex(x, y);
            if (previous != next) changes.Add(new Change(destinationX + x, destinationY + y, previous, next));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }

    /// <summary>Moves a rectangular selection to a new origin, clearing the source and recording one atomic edit.</summary>
    public int MoveSelection(KnotSelection selection, int destinationX, int destinationY, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        if (destinationX < 0) throw new ArgumentOutOfRangeException(nameof(destinationX));
        if (destinationY < 0) throw new ArgumentOutOfRangeException(nameof(destinationY));
        if ((long)destinationX + selection.Width > _grid.Width || (long)destinationY + selection.Height > _grid.Height)
            throw new ArgumentException("Moved region does not fit inside the destination grid.");

        var source = selection.CopyFrom(_grid);
        var finalValues = new Dictionary<int, int>();
        for (var y = selection.Top; y <= selection.Bottom; y++)
        for (var x = selection.Left; x <= selection.Right; x++)
            finalValues[y * _grid.Width + x] = 0;

        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            finalValues[(destinationY + y) * _grid.Width + destinationX + x] = source.GetColorIndex(x, y);

        var changes = new List<Change>();
        foreach (var pair in finalValues)
        {
            var x = pair.Key % _grid.Width;
            var y = pair.Key / _grid.Width;
            var before = _grid.GetColorIndex(x, y);
            if (before != pair.Value) changes.Add(new Change(x, y, before, pair.Value));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }

    /// <summary>Mirrors a rectangular selection in place as one undoable edit.</summary>
    public int MirrorSelection(KnotSelection selection, bool horizontal, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        var changes = new List<Change>();
        for (var y = 0; y < selection.Height; y++)
        for (var x = 0; x < selection.Width; x++)
        {
            var sourceX = horizontal ? selection.Width - 1 - x : x;
            var sourceY = horizontal ? y : selection.Height - 1 - y;
            var before = _grid.GetColorIndex(selection.Left + x, selection.Top + y);
            var after = _grid.GetColorIndex(selection.Left + sourceX, selection.Top + sourceY);
            if (before != after)
                changes.Add(new Change(selection.Left + x, selection.Top + y, before, after));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }

    /// <summary>Rotates a selection clockwise by 90, 180, or 270 degrees, anchored at its top-left corner.</summary>
    public int RotateSelection(KnotSelection selection, int clockwiseDegrees, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        if (clockwiseDegrees is not (90 or 180 or 270))
            throw new ArgumentOutOfRangeException(nameof(clockwiseDegrees), "Rotation must be 90, 180, or 270 degrees clockwise.");

        var source = selection.CopyFrom(_grid);
        var rotatedWidth = clockwiseDegrees == 180 ? source.Width : source.Height;
        var rotatedHeight = clockwiseDegrees == 180 ? source.Height : source.Width;
        if ((long)selection.Left + rotatedWidth > _grid.Width ||
            (long)selection.Top + rotatedHeight > _grid.Height)
            throw new ArgumentException("The rotated selection does not fit inside the map from its current top-left corner.");

        var finalValues = new Dictionary<int, int>();
        for (var y = 0; y < selection.Height; y++)
        for (var x = 0; x < selection.Width; x++)
            finalValues[(selection.Top + y) * _grid.Width + selection.Left + x] = 0;

        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var (destinationX, destinationY) = clockwiseDegrees switch
            {
                90 => (source.Height - 1 - y, x),
                180 => (source.Width - 1 - x, source.Height - 1 - y),
                270 => (y, source.Width - 1 - x),
                _ => throw new InvalidOperationException()
            };
            var index = (selection.Top + destinationY) * _grid.Width + selection.Left + destinationX;
            finalValues[index] = source.GetColorIndex(x, y);
        }

        var changes = new List<Change>();
        foreach (var pair in finalValues)
        {
            var x = pair.Key % _grid.Width;
            var y = pair.Key / _grid.Width;
            var before = _grid.GetColorIndex(x, y);
            if (before != pair.Value) changes.Add(new Change(x, y, before, pair.Value));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }

    /// <summary>Repeats a selection after its original block along one axis. Count is the number of additional copies; gap is the number of untouched knots between copies.</summary>
    public int RepeatSelection(KnotSelection selection, int count, int gap, bool horizontal, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        if (count < 1 || count > 1000) throw new ArgumentOutOfRangeException(nameof(count), "Repeat count must be between 1 and 1,000.");
        if (gap < 0 || gap > 100_000) throw new ArgumentOutOfRangeException(nameof(gap), "Gap must be between 0 and 100,000 knots.");

        var source = selection.CopyFrom(_grid);
        var totalCells = checked((long)source.Width * source.Height * count);
        if (totalCells > maximumCells)
            throw new InvalidOperationException($"Repeated pattern exceeds the safety limit of {maximumCells:N0} knots.");

        var stride = checked((long)(horizontal ? source.Width : source.Height) + gap);
        // Copies are placed after the original block. The exclusive end must
        // include the original block, every full stride, and the final motif.
        var endX = horizontal
            ? (long)selection.Left + source.Width + (long)count * stride
            : (long)selection.Left + source.Width;
        var endY = horizontal
            ? (long)selection.Top + source.Height
            : (long)selection.Top + source.Height + (long)count * stride;
        if (endX > _grid.Width || endY > _grid.Height)
            throw new ArgumentException("Repeated pattern does not fit inside the map; no knots were changed.");

        var changes = new List<Change>();
        for (var copy = 1; copy <= count; copy++)
        {
            var offset = checked((int)(copy * stride));
            for (var y = 0; y < source.Height; y++)
            for (var x = 0; x < source.Width; x++)
            {
                var destinationX = horizontal ? selection.Left + offset + x : selection.Left + x;
                var destinationY = horizontal ? selection.Top + y : selection.Top + offset + y;
                var before = _grid.GetColorIndex(destinationX, destinationY);
                var after = source.GetColorIndex(x, y);
                if (before != after) changes.Add(new Change(destinationX, destinationY, before, after));
            }
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;
    }



    /// <summary>Tiles a selected motif in multiple concentric rows along the chosen carpet edges.</summary>
    public int RepeatMultiRowBorderPattern(KnotSelection selection, CarpetBorderSides sides, int rows, int motifGap, int rowGap, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        if (sides == CarpetBorderSides.None || (sides & ~CarpetBorderSides.All) != 0)
            throw new ArgumentOutOfRangeException(nameof(sides));
        if (rows < 1 || rows > 100) throw new ArgumentOutOfRangeException(nameof(rows), "Rows must be between 1 and 100.");
        if (motifGap < 0 || motifGap > 100_000) throw new ArgumentOutOfRangeException(nameof(motifGap));
        if (rowGap < 0 || rowGap > 100_000) throw new ArgumentOutOfRangeException(nameof(rowGap));

        var source = selection.CopyFrom(_grid);
        var cells = new Dictionary<int, int>();
        if ((sides & CarpetBorderSides.Top) != 0)
            for (var row = 0; row < rows; row++)
                TileHorizontal(row * (source.Height + rowGap));
        if ((sides & CarpetBorderSides.Bottom) != 0)
            for (var row = 0; row < rows; row++)
                TileHorizontal(_grid.Height - source.Height - row * (source.Height + rowGap));
        if ((sides & CarpetBorderSides.Left) != 0)
            for (var row = 0; row < rows; row++)
                TileVertical(row * (source.Height + rowGap));
        if ((sides & CarpetBorderSides.Right) != 0)
            for (var row = 0; row < rows; row++)
                TileVertical(_grid.Width - source.Height - row * (source.Height + rowGap));

        if (cells.Count > maximumCells)
            throw new InvalidOperationException($"Multi-row border exceeds the safety limit of {maximumCells:N0} knots.");
        var changes = new List<Change>(cells.Count);
        foreach (var pair in cells)
        {
            var x = pair.Key % _grid.Width;
            var y = pair.Key / _grid.Width;
            var before = _grid.GetColorIndex(x, y);
            if (before != pair.Value) changes.Add(new Change(x, y, before, pair.Value));
        }
        var result = changes.ToArray();
        Apply(result);
        return result.Length;

        void TileHorizontal(int y)
        {
            if (source.Width > _grid.Width || y < 0 || (long)y + source.Height > _grid.Height)
                throw new ArgumentException("The requested top/bottom border rows do not fit inside the carpet; no knots were changed.");
            var count = (_grid.Width + motifGap) / (source.Width + motifGap);
            var used = count * source.Width + (count - 1) * motifGap;
            var start = (_grid.Width - used) / 2;
            for (var copy = 0; copy < count; copy++)
            for (var sy = 0; sy < source.Height; sy++)
            for (var sx = 0; sx < source.Width; sx++)
                Add(start + copy * (source.Width + motifGap) + sx, y + sy, source.GetColorIndex(sx, sy));
        }

        void TileVertical(int x)
        {
            if (source.Width > _grid.Height || x < 0 || (long)x + source.Height > _grid.Width)
                throw new ArgumentException("The requested left/right border rows do not fit inside the carpet; no knots were changed.");
            var count = (_grid.Height + motifGap) / (source.Width + motifGap);
            var used = count * source.Width + (count - 1) * motifGap;
            var start = (_grid.Height - used) / 2;
            for (var copy = 0; copy < count; copy++)
            for (var sy = 0; sy < source.Height; sy++)
            for (var sx = 0; sx < source.Width; sx++)
                Add(x + source.Height - 1 - sy, start + copy * (source.Width + motifGap) + sx, source.GetColorIndex(sx, sy));
        }

        void Add(int x, int y, int color)
        {
            if ((uint)x >= (uint)_grid.Width || (uint)y >= (uint)_grid.Height)
                throw new ArgumentException("A border row falls outside the carpet; no knots were changed.");
            var index = checked(y * _grid.Width + x);
            if (cells.TryGetValue(index, out var existing))
            {
                if (existing != color)
                    throw new InvalidOperationException("Border rows conflict at a corner or overlap; no knots were changed.");
                return;
            }
            cells.Add(index, color);
            if (cells.Count > maximumCells)
                throw new InvalidOperationException($"Multi-row border exceeds the safety limit of {maximumCells:N0} knots.");
        }
    }

    public int RepeatPatternOnBorder(KnotSelection selection, CarpetBorderSides sides, int gap, int maximumCells = 1_000_000)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ValidateSelectionLimit(selection, maximumCells);
        selection.ValidateGrid(_grid);
        if (sides == CarpetBorderSides.None || (sides & ~CarpetBorderSides.All) != 0) throw new ArgumentOutOfRangeException(nameof(sides));
        if (gap < 0 || gap > 100_000) throw new ArgumentOutOfRangeException(nameof(gap));
        var source = selection.CopyFrom(_grid);
        var cells = new Dictionary<int, int>();
        if ((sides & CarpetBorderSides.Top) != 0) Horizontal(0);
        if ((sides & CarpetBorderSides.Bottom) != 0) Horizontal(_grid.Height - source.Height);
        if ((sides & CarpetBorderSides.Left) != 0) Vertical(0);
        if ((sides & CarpetBorderSides.Right) != 0) Vertical(_grid.Width - source.Height);
        var changes = new List<Change>();
        foreach (var pair in cells)
        {
            var x = pair.Key % _grid.Width; var y = pair.Key / _grid.Width;
            var before = _grid.GetColorIndex(x, y);
            if (before != pair.Value) changes.Add(new Change(x, y, before, pair.Value));
        }
        var result = changes.ToArray(); Apply(result); return result.Length;
        void Horizontal(int y)
        {
            if (source.Width > _grid.Width) throw new ArgumentException("Pattern is wider than the carpet.");
            var count = (_grid.Width + gap) / (source.Width + gap);
            var used = count * source.Width + (count - 1) * gap; var start = (_grid.Width - used) / 2;
            for (var c=0;c<count;c++) for (var sy=0;sy<source.Height;sy++) for (var sx=0;sx<source.Width;sx++)
                Add(start+c*(source.Width+gap)+sx,y+sy,source.GetColorIndex(sx,sy));
        }
        void Vertical(int x)
        {
            // A 90-degree rotation swaps the motif's dimensions: its original
            // width becomes the repeat length, while its height becomes thickness.
            if (source.Width > _grid.Height || x < 0 || (long)x + source.Height > _grid.Width)
                throw new ArgumentException("Rotated pattern does not fit along the vertical border.");
            var count = (_grid.Height + gap) / (source.Width + gap);
            var used = count * source.Width + (count - 1) * gap;
            var start = (_grid.Height - used) / 2;
            for (var c = 0; c < count; c++)
            for (var sy = 0; sy < source.Height; sy++)
            for (var sx = 0; sx < source.Width; sx++)
                Add(x + source.Height - 1 - sy, start + c * (source.Width + gap) + sx,
                    source.GetColorIndex(sx, sy));
        }
        void Add(int x,int y,int color)
        {
            if ((uint)x >= (uint)_grid.Width || (uint)y >= (uint)_grid.Height) throw new ArgumentException("Border motif falls outside the carpet.");
            var index=y*_grid.Width+x;
            if (cells.TryGetValue(index,out var old)) { if(old!=color) throw new InvalidOperationException("Motifs conflict at a corner; no knots were changed."); return; }
            cells.Add(index,color);
            if (cells.Count > maximumCells)
                throw new InvalidOperationException($"Border repeat exceeds the safety limit of {maximumCells:N0} knots.");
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

    private static void ValidateSelectionLimit(KnotSelection selection, int maximumCells)
    {
        if (maximumCells <= 0) throw new ArgumentOutOfRangeException(nameof(maximumCells));
        if (selection.KnotCount > maximumCells)
            throw new InvalidOperationException($"Selection exceeds the safety limit of {maximumCells:N0} knots.");
    }

    private void Apply(Change[] changes)
    {
        if (changes.Length == 0) return;
        foreach (var c in changes) _grid.SetColorIndex(c.X, c.Y, c.After);
        PushUndo(changes);
        _redo.Clear();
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
[Flags]
public enum CarpetBorderSides { None=0, Top=1, Bottom=2, Left=4, Right=8, All=Top|Bottom|Left|Right }
