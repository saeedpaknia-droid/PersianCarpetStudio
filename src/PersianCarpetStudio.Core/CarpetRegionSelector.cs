namespace PersianCarpetStudio.Core;

public enum CarpetRegionConnectivity
{
    Four = 4,
    Eight = 8
}

public sealed record CarpetRegionSelection(
    int Width,
    int Height,
    int SeedX,
    int SeedY,
    int SourcePaletteIndex,
    int KnotCount,
    int MinimumX,
    int MinimumY,
    int MaximumX,
    int MaximumY,
    IReadOnlyList<int> KnotIndices);

/// <summary>Connected-region ("magic wand") selection for indexed carpet maps.</summary>
public static class CarpetRegionSelector
{
    public static CarpetRegionSelection Select(
        KnotGrid source,
        int seedX,
        int seedY,
        CarpetRegionConnectivity connectivity = CarpetRegionConnectivity.Four,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if ((uint)seedX >= (uint)source.Width) throw new ArgumentOutOfRangeException(nameof(seedX));
        if ((uint)seedY >= (uint)source.Height) throw new ArgumentOutOfRangeException(nameof(seedY));
        if (connectivity is not (CarpetRegionConnectivity.Four or CarpetRegionConnectivity.Eight))
            throw new ArgumentOutOfRangeException(nameof(connectivity));

        var target = source.GetColorIndex(seedX, seedY);
        var visited = new bool[checked(source.Width * source.Height)];
        var queue = new Queue<int>();
        var selected = new List<int>();
        var minX = seedX;
        var minY = seedY;
        var maxX = seedX;
        var maxY = seedY;
        var start = seedY * source.Width + seedX;
        visited[start] = true;
        queue.Enqueue(start);

        ReadOnlySpan<(int X, int Y)> four =
        [
            (0, -1), (1, 0), (0, 1), (-1, 0)
        ];
        ReadOnlySpan<(int X, int Y)> eight =
        [
            (-1, -1), (0, -1), (1, -1), (1, 0),
            (1, 1), (0, 1), (-1, 1), (-1, 0)
        ];
        var directions = connectivity == CarpetRegionConnectivity.Four ? four : eight;

        while (queue.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var index = queue.Dequeue();
            selected.Add(index);
            var x = index % source.Width;
            var y = index / source.Width;
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x);
            maxY = Math.Max(maxY, y);

            foreach (var (dx, dy) in directions)
            {
                var nx = x + dx;
                var ny = y + dy;
                if ((uint)nx >= (uint)source.Width || (uint)ny >= (uint)source.Height)
                    continue;
                var next = ny * source.Width + nx;
                if (visited[next] || source.GetColorIndex(nx, ny) != target)
                    continue;
                visited[next] = true;
                queue.Enqueue(next);
            }
        }

        return new CarpetRegionSelection(source.Width, source.Height, seedX, seedY,
            target, selected.Count, minX, minY, maxX, maxY, selected.AsReadOnly());
    }

    public static KnotGrid Replace(
        KnotGrid source,
        CarpetRegionSelection selection,
        int replacementPaletteIndex)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selection);
        if (replacementPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(replacementPaletteIndex));
        if (source.Width != selection.Width || source.Height != selection.Height)
            throw new ArgumentException("ابعاد نقشه با انتخاب ذخیره‌شده یکسان نیست.", nameof(selection));
        if (selection.SourcePaletteIndex < 0)
            throw new ArgumentException("انتخاب، رنگ مبدأ معتبری ندارد.", nameof(selection));

        var output = new KnotGrid(source.Width, source.Height);
        var selected = new bool[checked(source.Width * source.Height)];
        foreach (var index in selection.KnotIndices)
        {
            if ((uint)index >= (uint)selected.Length)
                throw new ArgumentException("انتخاب شامل اندیس خارج از نقشه است.", nameof(selection));
            var x = index % source.Width;
            var y = index / source.Width;
            if (source.GetColorIndex(x, y) != selection.SourcePaletteIndex)
                throw new InvalidOperationException(
                    "نقشه پس از ایجاد انتخاب تغییر کرده است؛ دوباره ناحیه را انتخاب کنید.");
            selected[index] = true;
        }

        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var index = y * source.Width + x;
            var color = selected[index] ? replacementPaletteIndex : source.GetColorIndex(x, y);
            output.SetColorIndex(x, y, color);
        }
        return output;
    }
}
