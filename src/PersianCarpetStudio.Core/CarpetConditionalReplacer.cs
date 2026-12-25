namespace PersianCarpetStudio.Core;

public sealed record CarpetConditionalReplaceOptions(
    int TargetPaletteIndex,
    int ReplacementPaletteIndex,
    int NeighborPaletteIndex,
    int MinimumMatchingNeighbors = 1,
    bool IncludeDiagonals = true);

public sealed record CarpetConditionalReplaceResult(
    KnotGrid Grid,
    int MatchingTargetKnotCount,
    int ChangedKnotCount);

/// <summary>Replaces target knots only when enough neighboring knots match a chosen color.</summary>
public static class CarpetConditionalReplacer
{
    private static readonly (int X, int Y)[] Orthogonal =
        [(0, -1), (1, 0), (0, 1), (-1, 0)];
    private static readonly (int X, int Y)[] Diagonal =
        [(-1, -1), (1, -1), (1, 1), (-1, 1)];

    public static CarpetConditionalReplaceResult Apply(
        KnotGrid source,
        int paletteCount,
        CarpetConditionalReplaceOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        ValidateIndex(options.TargetPaletteIndex, paletteCount, nameof(options.TargetPaletteIndex));
        ValidateIndex(options.ReplacementPaletteIndex, paletteCount, nameof(options.ReplacementPaletteIndex));
        ValidateIndex(options.NeighborPaletteIndex, paletteCount, nameof(options.NeighborPaletteIndex));
        var neighborLimit = options.IncludeDiagonals ? 8 : 4;
        if (options.MinimumMatchingNeighbors < 1 || options.MinimumMatchingNeighbors > neighborLimit)
            throw new ArgumentOutOfRangeException(nameof(options.MinimumMatchingNeighbors));

        var snapshot = source.ToArray();
        if (snapshot.Any(index => index >= paletteCount))
            throw new ArgumentException("The source grid contains a palette index outside the supplied palette.", nameof(source));
        var result = new KnotGrid(source.Width, source.Height);
        var matching = 0;
        var changed = 0;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var current = snapshot[y * source.Width + x];
            if (current != options.TargetPaletteIndex)
            {
                result.SetColorIndex(x, y, current);
                continue;
            }

            matching++;
            var count = Count(Orthogonal);
            if (options.IncludeDiagonals) count += Count(Diagonal);
            var replacement = count >= options.MinimumMatchingNeighbors
                ? options.ReplacementPaletteIndex
                : current;
            result.SetColorIndex(x, y, replacement);
            if (replacement != current) changed++;

            int Count((int X, int Y)[] offsets)
            {
                var total = 0;
                foreach (var (dx, dy) in offsets)
                {
                    var nx = x + dx;
                    var ny = y + dy;
                    if ((uint)nx < (uint)source.Width && (uint)ny < (uint)source.Height &&
                        snapshot[ny * source.Width + nx] == options.NeighborPaletteIndex)
                        total++;
                }
                return total;
            }
        }

        return new CarpetConditionalReplaceResult(result, matching, changed);
    }

    private static void ValidateIndex(int index, int paletteCount, string parameterName)
    {
        if ((uint)index >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(parameterName);
    }
}
