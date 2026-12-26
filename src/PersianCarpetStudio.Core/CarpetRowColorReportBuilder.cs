namespace PersianCarpetStudio.Core;

/// <summary>A non-zero palette-color count for one 1-based carpet row.</summary>
public sealed record CarpetRowColorCount(int Row, int PaletteIndex, int KnotCount);

/// <summary>Exact per-row counts of each palette color.</summary>
public sealed record CarpetRowColorReport(
    int Width,
    int Height,
    long TotalKnots,
    IReadOnlyList<CarpetRowColorCount> Entries);

/// <summary>Builds a row-by-row color count report directly from the knot grid.</summary>
public static class CarpetRowColorReportBuilder
{
    public static CarpetRowColorReport Build(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var entries = new List<CarpetRowColorCount>();
        long totalKnots = 0;
        var counts = new int[document.Palette.Count];

        for (var y = 0; y < document.Grid.Height; y++)
        {
            Array.Clear(counts);
            for (var x = 0; x < document.Grid.Width; x++)
            {
                var paletteIndex = document.Grid.GetColorIndex(x, y);
                if ((uint)paletteIndex >= (uint)counts.Length)
                    throw new InvalidOperationException(
                        $"Knot ({x}, {y}) references palette index {paletteIndex}, outside the palette.");
                counts[paletteIndex] = checked(counts[paletteIndex] + 1);
            }

            var rowTotal = 0;
            for (var paletteIndex = 0; paletteIndex < counts.Length; paletteIndex++)
            {
                var count = counts[paletteIndex];
                rowTotal = checked(rowTotal + count);
                if (count > 0)
                    entries.Add(new CarpetRowColorCount(y + 1, paletteIndex, count));
            }

            if (rowTotal != document.Grid.Width)
                throw new InvalidOperationException(
                    $"Row {y + 1} contains {rowTotal} knots; expected {document.Grid.Width}.");
            totalKnots = checked(totalKnots + rowTotal);
        }

        return new CarpetRowColorReport(
            document.Grid.Width,
            document.Grid.Height,
            totalKnots,
            Array.AsReadOnly(entries.ToArray()));
    }
}
