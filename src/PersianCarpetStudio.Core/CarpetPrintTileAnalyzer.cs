namespace PersianCarpetStudio.Core;

public sealed record CarpetPrintTileColorUsage(
    int PaletteIndex,
    PaletteColor Color,
    long KnotCount,
    double Percentage);

public sealed record CarpetPrintTileAnalysis(
    long TotalKnots,
    IReadOnlyList<CarpetPrintTileColorUsage> Colors);

/// <summary>Exact per-tile color usage for production print sheets.</summary>
public static class CarpetPrintTileAnalyzer
{
    public static CarpetPrintTileAnalysis Analyze(
        CarpetDocument document,
        CarpetPrintTile tile)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(tile);
        if (tile.StartX < 0 || tile.StartY < 0 ||
            tile.WidthKnots < 1 || tile.HeightKnots < 1 ||
            tile.StartX > document.Grid.Width - tile.WidthKnots ||
            tile.StartY > document.Grid.Height - tile.HeightKnots)
            throw new ArgumentOutOfRangeException(nameof(tile), "Print tile lies outside the carpet map.");

        var counts = new Dictionary<int, long>();
        for (var y = tile.StartY; y < tile.StartY + tile.HeightKnots; y++)
        for (var x = tile.StartX; x < tile.StartX + tile.WidthKnots; x++)
        {
            var index = document.Grid.GetColorIndex(x, y);
            counts[index] = counts.TryGetValue(index, out var current)
                ? checked(current + 1)
                : 1;
        }

        var total = checked((long)tile.WidthKnots * tile.HeightKnots);
        var colors = counts.OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key)
            .Select(pair => new CarpetPrintTileColorUsage(
                pair.Key,
                document.Palette[pair.Key],
                pair.Value,
                pair.Value * 100d / total))
            .ToArray();

        return new CarpetPrintTileAnalysis(total, Array.AsReadOnly(colors));
    }
}
