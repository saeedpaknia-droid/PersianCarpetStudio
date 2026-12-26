namespace PersianCarpetStudio.Core;

/// <summary>
/// A monochrome print mask. Selected palette indices are represented by black (0)
/// and all other knots by white (255), suitable for saving as an 8-bit TIFF.
/// </summary>
public sealed record CarpetPrintMaskResult(
    int Width,
    int Height,
    IReadOnlyList<byte> Pixels,
    IReadOnlyList<int> SelectedPaletteIndices);

public static class CarpetPrintMaskBuilder
{
    public static CarpetPrintMaskResult Build(
        CarpetDocument document,
        IEnumerable<int> selectedPaletteIndices,
        bool invert = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selectedPaletteIndices);

        var selected = selectedPaletteIndices.Distinct().Order().ToArray();
        if (selected.Length == 0)
            throw new ArgumentException("At least one palette index must be selected.", nameof(selectedPaletteIndices));
        foreach (var index in selected)
        {
            if ((uint)index >= (uint)document.Palette.Count)
                throw new ArgumentOutOfRangeException(nameof(selectedPaletteIndices), $"Palette index {index} is outside the document palette.");
        }

        var selectedSet = selected.ToHashSet();
        var pixels = new byte[checked(document.Grid.Width * document.Grid.Height)];
        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
        {
            var paletteIndex = document.Grid.GetColorIndex(x, y);
            if ((uint)paletteIndex >= (uint)document.Palette.Count)
                throw new InvalidOperationException($"Knot ({x}, {y}) references palette index {paletteIndex}, which is outside the document palette.");

            var isSelected = selectedSet.Contains(paletteIndex);
            pixels[y * document.Grid.Width + x] = (byte)((isSelected ^ invert) ? 0 : 255);
        }

        return new CarpetPrintMaskResult(
            document.Grid.Width,
            document.Grid.Height,
            Array.AsReadOnly(pixels),
            Array.AsReadOnly(selected));
    }
}

public sealed record CarpetPrintIndexPage(
    int PageNumber,
    int StartColumn,
    int StartRow,
    int Width,
    int Height,
    IReadOnlyList<int> PaletteIndices);

public static class CarpetPrintIndexPlanner
{
    public static IReadOnlyList<CarpetPrintIndexPage> Plan(
        CarpetDocument document,
        int columnsPerPage = 36,
        int rowsPerPage = 24,
        int maximumPages = 10_000)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (columnsPerPage is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(columnsPerPage));
        if (rowsPerPage is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(rowsPerPage));
        if (maximumPages is < 1 or > 100_000)
            throw new ArgumentOutOfRangeException(nameof(maximumPages));

        var columns = checked((document.Grid.Width + columnsPerPage - 1) / columnsPerPage);
        var rows = checked((document.Grid.Height + rowsPerPage - 1) / rowsPerPage);
        var pageCount = checked(columns * rows);
        if (pageCount > maximumPages)
            throw new InvalidOperationException($"Index print would create {pageCount:N0} pages; the configured limit is {maximumPages:N0}.");

        var pages = new List<CarpetPrintIndexPage>(pageCount);
        for (var pageRow = 0; pageRow < rows; pageRow++)
        for (var pageColumn = 0; pageColumn < columns; pageColumn++)
        {
            var startColumn = pageColumn * columnsPerPage;
            var startRow = pageRow * rowsPerPage;
            var width = Math.Min(columnsPerPage, document.Grid.Width - startColumn);
            var height = Math.Min(rowsPerPage, document.Grid.Height - startRow);
            var indices = new int[checked(width * height)];

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var index = document.Grid.GetColorIndex(startColumn + x, startRow + y);
                if ((uint)index >= (uint)document.Palette.Count)
                    throw new InvalidOperationException($"Knot ({startColumn + x}, {startRow + y}) references invalid palette index {index}.");
                indices[y * width + x] = index;
            }

            pages.Add(new CarpetPrintIndexPage(
                pages.Count + 1,
                startColumn,
                startRow,
                width,
                height,
                Array.AsReadOnly(indices)));
        }

        return Array.AsReadOnly(pages.ToArray());
    }
}

public sealed record CarpetPrintRleRun(
    int Row,
    int StartColumn,
    int Length,
    int PaletteIndex);

public static class CarpetPrintRleEncoder
{
    public static IReadOnlyList<CarpetPrintRleRun> Encode(
        CarpetDocument document,
        int startColumn = 0,
        int startRow = 0,
        int? width = null,
        int? height = null,
        int maximumRuns = 10_000_000) =>
        Array.AsReadOnly(Enumerate(document, startColumn, startRow, width, height, maximumRuns).ToArray());

    /// <summary>Enumerates RLE runs without retaining the complete encoded map in memory.</summary>
    public static IEnumerable<CarpetPrintRleRun> Enumerate(
        CarpetDocument document,
        int startColumn = 0,
        int startRow = 0,
        int? width = null,
        int? height = null,
        int maximumRuns = 10_000_000)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (maximumRuns is < 1 or > 10_000_000)
            throw new ArgumentOutOfRangeException(nameof(maximumRuns), "Maximum RLE runs must be between 1 and 10,000,000.");
        var actualWidth = width ?? (document.Grid.Width - startColumn);
        var actualHeight = height ?? (document.Grid.Height - startRow);
        if (startColumn < 0 || startRow < 0 || actualWidth < 1 || actualHeight < 1 ||
            startColumn > document.Grid.Width - actualWidth ||
            startRow > document.Grid.Height - actualHeight)
            throw new ArgumentOutOfRangeException(nameof(width), "The RLE region must lie inside the carpet map.");

        var runCount = 0;
        for (var y = 0; y < actualHeight; y++)
        {
            var x = 0;
            while (x < actualWidth)
            {
                var paletteIndex = document.Grid.GetColorIndex(startColumn + x, startRow + y);
                if ((uint)paletteIndex >= (uint)document.Palette.Count)
                    throw new InvalidOperationException($"Knot ({startColumn + x}, {startRow + y}) references invalid palette index {paletteIndex}.");

                var length = 1;
                while (x + length < actualWidth &&
                       document.Grid.GetColorIndex(startColumn + x + length, startRow + y) == paletteIndex)
                {
                    length++;
                }

                if (runCount >= maximumRuns)
                    throw new InvalidOperationException(
                        $"RLE output exceeds the configured limit of {maximumRuns:N0} runs; export a smaller region.");
                runCount++;
                yield return new CarpetPrintRleRun(
                    startRow + y,
                    startColumn + x,
                    length,
                    paletteIndex);
                x += length;
            }
        }
    }
}

public static class CarpetPrintNumberFormatter
{
    private static readonly char[] PersianDigits = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];

    public static string ToPersianDigits(int value) => ToPersianDigits(value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public static string ToPersianDigits(long value) => ToPersianDigits(value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public static string ToPersianDigits(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var result = new char[value.Length];
        for (var i = 0; i < value.Length; i++)
        {
            var character = value[i];
            result[i] = character is >= '0' and <= '9'
                ? PersianDigits[character - '0']
                : character;
        }
        return new string(result);
    }
}

public enum CarpetPrintPaletteStyle
{
    Classic,
    ColorList,
    Swatches
}

public sealed record CarpetPrintPaletteEntry(
    int PaletteIndex,
    PaletteColor Color,
    long KnotCount,
    double Percentage);

public sealed record CarpetPrintPaletteReport(
    long TotalKnots,
    IReadOnlyList<CarpetPrintPaletteEntry> Entries);

public static class CarpetPrintPaletteReportBuilder
{
    public static CarpetPrintPaletteReport Build(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var counts = new long[document.Palette.Count];
        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
        {
            var index = document.Grid.GetColorIndex(x, y);
            if ((uint)index >= (uint)counts.Length)
                throw new InvalidOperationException($"Knot ({x}, {y}) references invalid palette index {index}.");
            counts[index] = checked(counts[index] + 1);
        }

        var total = checked((long)document.Grid.Width * document.Grid.Height);
        var entries = Enumerable.Range(0, counts.Length)
            .Where(index => counts[index] > 0)
            .Select(index => new CarpetPrintPaletteEntry(
                index,
                document.Palette[index],
                counts[index],
                counts[index] * 100d / total))
            .OrderByDescending(entry => entry.KnotCount)
            .ThenBy(entry => entry.PaletteIndex)
            .ToArray();

        return new CarpetPrintPaletteReport(total, Array.AsReadOnly(entries));
    }
}


/// <summary>Number of knots of one palette color in one carpet row.</summary>
public sealed record CarpetRowColorCount(int Row, int PaletteIndex, long KnotCount);

/// <summary>Exact per-row color counts, suitable for a row/color weaving report.</summary>
public sealed record CarpetRowColorReport(
    int Width,
    int Height,
    long TotalKnots,
    IReadOnlyList<CarpetRowColorCount> Entries);

public static class CarpetRowColorReportBuilder
{
    public static CarpetRowColorReport Build(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var entries = Enumerate(document).ToArray();
        var total = checked((long)document.Grid.Width * document.Grid.Height);
        return new CarpetRowColorReport(
            document.Grid.Width, document.Grid.Height, total,
            Array.AsReadOnly(entries));
    }

    /// <summary>Enumerates exact row/color counts without retaining the full report.</summary>
    public static IEnumerable<CarpetRowColorCount> Enumerate(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        long total = 0;
        for (var y = 0; y < document.Grid.Height; y++)
        {
            var counts = new long[document.Palette.Count];
            for (var x = 0; x < document.Grid.Width; x++)
            {
                var index = document.Grid.GetColorIndex(x, y);
                if ((uint)index >= (uint)counts.Length)
                    throw new InvalidOperationException($"Knot ({x}, {y}) references invalid palette index {index}.");
                counts[index] = checked(counts[index] + 1);
            }

            long rowTotal = 0;
            for (var index = 0; index < counts.Length; index++)
            {
                if (counts[index] == 0) continue;
                rowTotal = checked(rowTotal + counts[index]);
                yield return new CarpetRowColorCount(y + 1, index, counts[index]);
            }
            if (rowTotal != document.Grid.Width)
                throw new InvalidOperationException($"Row {y + 1} contains {rowTotal} knots; expected {document.Grid.Width}.");
            total = checked(total + rowTotal);
        }

        if (total != checked((long)document.Grid.Width * document.Grid.Height))
            throw new InvalidOperationException("The row/color report does not cover every knot.");
    }
}
