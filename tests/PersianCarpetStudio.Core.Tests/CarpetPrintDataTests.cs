using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPrintDataTests
{
    [Fact]
    public void MaskBuilder_ProducesBlackForSelectedIndicesAndWhiteForOthers()
    {
        var document = CreateDocument();

        var mask = CarpetPrintMaskBuilder.Build(document, [1]);

        Assert.Equal(4, mask.Width);
        Assert.Equal(3, mask.Height);
        Assert.Equal(new byte[]
        {
            255, 0, 0, 255,
            255, 0, 255, 255,
            255, 255, 255, 255
        }, mask.Pixels);
        Assert.Equal([1], mask.SelectedPaletteIndices);
    }

    [Fact]
    public void MaskBuilder_InvertAndMultipleIndicesAreSupported()
    {
        var document = CreateDocument();

        var mask = CarpetPrintMaskBuilder.Build(document, [1, 2], invert: true);

        Assert.Equal(new byte[]
        {
            0, 255, 255, 0,
            0, 255, 255, 0,
            0, 0, 0, 0
        }, mask.Pixels);
        Assert.Equal([1, 2], mask.SelectedPaletteIndices);
    }

    [Fact]
    public void MaskBuilder_RejectsEmptyOrInvalidPaletteSelection()
    {
        var document = CreateDocument();

        Assert.Throws<ArgumentException>(() => CarpetPrintMaskBuilder.Build(document, []));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintMaskBuilder.Build(document, [3]));
    }

    [Fact]
    public void IndexPlanner_SplitsMapIntoStablePagesAndPreservesIndices()
    {
        var document = CreateDocument();

        var pages = CarpetPrintIndexPlanner.Plan(document, columnsPerPage: 3, rowsPerPage: 2);

        Assert.Equal(4, pages.Count);
        Assert.Equal((0, 0, 3, 2), (pages[0].StartColumn, pages[0].StartRow, pages[0].Width, pages[0].Height));
        Assert.Equal(new[] { 0, 1, 1, 0, 1, 2 }, pages[0].PaletteIndices);
        Assert.Equal((3, 2, 1, 1), (pages[3].StartColumn, pages[3].StartRow, pages[3].Width, pages[3].Height));
    }

    [Fact]
    public void IndexPlanner_RejectsPlansAbovePageLimit()
    {
        var document = CreateDocument();

        Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintIndexPlanner.Plan(document, columnsPerPage: 1, rowsPerPage: 1, maximumPages: 10));
    }

    [Fact]
    public void RleEncoder_EncodesConsecutiveHorizontalRunsAndPreservesOrigins()
    {
        var document = CreateDocument();

        var runs = CarpetPrintRleEncoder.Encode(document, startColumn: 1, startRow: 0, width: 3, height: 2);

        Assert.Equal(
        [
            new CarpetPrintRleRun(0, 1, 2, 1),
            new CarpetPrintRleRun(0, 3, 1, 0),
            new CarpetPrintRleRun(1, 1, 1, 1),
            new CarpetPrintRleRun(1, 2, 1, 2),
            new CarpetPrintRleRun(1, 3, 1, 0)
        ], runs);
    }

    [Fact]
    public void RleEncoder_StopsBeforeExceedingConfiguredRunLimit()
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255)
        ]);
        var grid = new KnotGrid(4, 2);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, (x + y) % 2);
        var document = new CarpetDocument("Alternating", grid, palette, new CarpetDensity(35, 35));

        var exception = Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintRleEncoder.Encode(document, maximumRuns: 4));

        Assert.Contains("limit of 4 runs", exception.Message);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrintRleEncoder.Encode(document, maximumRuns: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrintRleEncoder.Encode(document, maximumRuns: 10_000_001));
    }

    [Fact]
    public void RleEncoder_RejectsInvalidRegions()
    {
        var document = CreateDocument();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrintRleEncoder.Encode(document, startColumn: 3, width: 2));
    }

    [Fact]
    public void PersianDigitFormatter_ConvertsDigitsAndPreservesOtherCharacters()
    {
        Assert.Equal("ردیف ۱۲۳ - ۴۵", CarpetPrintNumberFormatter.ToPersianDigits("ردیف 123 - 45"));
        Assert.Equal("۰", CarpetPrintNumberFormatter.ToPersianDigits(0));
        Assert.Equal("−۹", CarpetPrintNumberFormatter.ToPersianDigits("−9"));
    }

    [Fact]
    public void PaletteReportBuilder_ReturnsUsedColorsOrderedByUsage()
    {
        var document = CreateDocument();

        var report = CarpetPrintPaletteReportBuilder.Build(document);

        Assert.Equal(12, report.TotalKnots);
        Assert.Equal(3, report.Entries.Count);
        Assert.Equal(0, report.Entries[0].PaletteIndex);
        Assert.Equal(8, report.Entries[0].KnotCount);
        Assert.Equal(1, report.Entries[1].PaletteIndex);
        Assert.Equal(3, report.Entries[1].KnotCount);
        Assert.Equal(25, report.Entries[1].Percentage, 6);
        Assert.Equal(2, report.Entries[2].PaletteIndex);
        Assert.Equal(1, report.Entries[2].KnotCount);
    }


    [Fact]
    public void RowColorReport_CountsEachColorExactlyForEveryRow()
    {
        var document = CreateDocument();

        var report = CarpetRowColorReportBuilder.Build(document);

        Assert.Equal(4, report.Width);
        Assert.Equal(3, report.Height);
        Assert.Equal(12, report.TotalKnots);
        Assert.Equal(new[]
        {
            new CarpetRowColorCount(1, 0, 2),
            new CarpetRowColorCount(1, 1, 2),
            new CarpetRowColorCount(2, 0, 2),
            new CarpetRowColorCount(2, 1, 1),
            new CarpetRowColorCount(2, 2, 1),
            new CarpetRowColorCount(3, 0, 4)
        }, report.Entries);
        foreach (var row in Enumerable.Range(1, report.Height))
            Assert.Equal(report.Width, report.Entries.Where(entry => entry.Row == row).Sum(entry => entry.KnotCount));
    }

    [Fact]
    public void RowColorReport_StreamingEnumerationMatchesBufferedReport()
    {
        var document = CreateVariedDocument(31, 17, 7, 3117);

        var buffered = CarpetRowColorReportBuilder.Build(document);
        var streamed = CarpetRowColorReportBuilder.Enumerate(document).ToArray();

        Assert.Equal(buffered.Entries, streamed);
        Assert.Equal((long)document.Grid.Width * document.Grid.Height, buffered.TotalKnots);
    }

    [Fact]
    public void RowColorReport_PreservesExactCountsAcrossDeterministicVariedMaps()
    {
        const int width = 31;
        const int height = 19;
        const int paletteSize = 7;
        var palette = new CarpetPalette(Enumerable.Range(0, paletteSize)
            .Select(index => new PaletteColor((byte)(index * 30), (byte)(255 - index * 30), (byte)(index * 17)))
            .ToArray());
        var grid = new KnotGrid(width, height);
        var random = new Random(82020);
        var expected = new long[height, paletteSize];

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var index = random.Next(paletteSize);
            grid.SetColorIndex(x, y, index);
            expected[y, index]++;
        }

        var report = CarpetRowColorReportBuilder.Build(
            new CarpetDocument("Varied", grid, palette, new CarpetDensity(35, 35)));

        Assert.Equal((long)width * height, report.TotalKnots);
        Assert.Equal(height, report.Entries.Select(entry => entry.Row).Distinct().Count());
        for (var y = 0; y < height; y++)
        {
            var rowEntries = report.Entries.Where(entry => entry.Row == y + 1).ToArray();
            Assert.Equal(width, rowEntries.Sum(entry => entry.KnotCount));
            for (var index = 0; index < paletteSize; index++)
            {
                var entry = rowEntries.SingleOrDefault(item => item.PaletteIndex == index);
                Assert.Equal(expected[y, index], entry?.KnotCount ?? 0);
            }
        }
    }

    [Fact]
    public void IndexPlanner_CoversEveryKnotExactlyOnceAcrossAllPages()
    {
        const int width = 43;
        const int height = 29;
        const int paletteSize = 9;
        var document = CreateVariedDocument(width, height, paletteSize, 43029);

        var pages = CarpetPrintIndexPlanner.Plan(document, columnsPerPage: 11, rowsPerPage: 8);

        Assert.Equal(checked((int)Math.Ceiling(width / 11d) * (int)Math.Ceiling(height / 8d)), pages.Count);
        var coverage = new int[height, width];
        foreach (var page in pages)
        {
            Assert.True(page.StartColumn >= 0 && page.StartRow >= 0);
            Assert.True(page.Width is >= 1 and <= 11);
            Assert.True(page.Height is >= 1 and <= 8);
            Assert.Equal(page.Width * page.Height, page.PaletteIndices.Count);
            for (var y = 0; y < page.Height; y++)
            for (var x = 0; x < page.Width; x++)
            {
                var mapX = page.StartColumn + x;
                var mapY = page.StartRow + y;
                coverage[mapY, mapX]++;
                Assert.Equal(document.Grid.GetColorIndex(mapX, mapY), page.PaletteIndices[y * page.Width + x]);
            }
        }

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            Assert.Equal(1, coverage[y, x]);
    }

    [Fact]
    public void RleEncoder_StreamingEnumerationMatchesBufferedEncoding()
    {
        var document = CreateVariedDocument(29, 13, 6, 2913);

        var buffered = CarpetPrintRleEncoder.Encode(document);
        var streamed = CarpetPrintRleEncoder.Enumerate(document).ToArray();

        Assert.Equal(buffered, streamed);
    }

    [Fact]
    public void RleEncoder_RoundTripsVariedMapAndProducesMaximalRuns()
    {
        const int width = 47;
        const int height = 23;
        const int paletteSize = 8;
        var document = CreateVariedDocument(width, height, paletteSize, 47023);

        var runs = CarpetPrintRleEncoder.Encode(document);
        var reconstructed = new int[height, width];
        var runsByRow = runs.GroupBy(run => run.Row).ToDictionary(group => group.Key, group => group.ToArray());

        Assert.Equal(height, runsByRow.Count);
        for (var y = 0; y < height; y++)
        {
            var rowRuns = runsByRow[y];
            var expectedStart = 0;
            foreach (var run in rowRuns)
            {
                Assert.Equal(expectedStart, run.StartColumn);
                Assert.InRange(run.Length, 1, width - expectedStart);
                Assert.InRange(run.PaletteIndex, 0, paletteSize - 1);
                for (var x = run.StartColumn; x < run.StartColumn + run.Length; x++)
                    reconstructed[y, x] = run.PaletteIndex;
                if (expectedStart > 0)
                    Assert.NotEqual(rowRuns[Array.IndexOf(rowRuns, run) - 1].PaletteIndex, run.PaletteIndex);
                expectedStart += run.Length;
            }

            Assert.Equal(width, expectedStart);
            for (var x = 0; x < width; x++)
                Assert.Equal(document.Grid.GetColorIndex(x, y), reconstructed[y, x]);
        }
    }

    [Fact]
    public void ReportCsvBuilder_StreamingWriterMatchesBufferedBuild()
    {
        var document = CreateVariedDocument(19, 11, 5, 1911);
        var expected = CarpetPrintReportCsvBuilder.Build(document, "Designer");
        using var writer = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);

        CarpetPrintReportCsvBuilder.Write(writer, document, "Designer");

        Assert.Equal(expected, writer.ToString());
    }

    [Fact]
    public void ReportCsvBuilder_ExportsInvariantSummaryAndEscapesTextFields()
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(10, 20, 30),
            new PaletteColor(200, 210, 220)
        ]);
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 1, 1);
        var document = new CarpetDocument("Test, \"Design\"", grid, palette, new CarpetDensity(35, 38));

        var csv = CarpetPrintReportCsvBuilder.Build(document, "Designer, One");

        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.All(lines, line => Assert.Equal(19, CountCsvFields(line)));
        Assert.StartsWith("record_type,carpet_name,designer,", lines[0]);
        Assert.Contains("\"Test, \"\"Design\"\"", lines[1]);
        Assert.Contains("\"Designer, One\"", lines[1]);
        Assert.StartsWith("summary,", lines[1]);
        Assert.StartsWith("color,", lines[2]);
        Assert.StartsWith("color,", lines[3]);
        Assert.DoesNotContain("NaN", csv, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Infinity", csv, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("=1+1", "Designer")]
    [InlineData("+1+1", "Designer")]
    [InlineData("-1+1", "Designer")]
    [InlineData("@SUM(1)", "Designer")]
    [InlineData("\u200B=1+1", "\t@SUM(1)")]
    public void ReportCsvBuilder_NeutralizesSpreadsheetFormulaPrefixes(string carpetName, string designer)
    {
        var palette = new CarpetPalette([new PaletteColor(10, 20, 30)]);
        var grid = new KnotGrid(1, 1);
        var document = new CarpetDocument(carpetName, grid, palette, new CarpetDensity(35, 35));

        var csv = CarpetPrintReportCsvBuilder.Build(document, designer);

        var safeDesigner = designer.StartsWith('\t') ? "'" + designer : designer;
        Assert.Contains("summary,'" + carpetName + "," + safeDesigner + ",", csv);
        Assert.Contains("color,'" + carpetName + "," + safeDesigner + ",", csv);
    }

    [Fact]
    public void PrintDataBuilders_RejectPaletteIndicesCorruptedAfterDocumentCreation()
    {
        var document = CreateDocument();
        document.Grid.SetColorIndex(2, 1, 99);

        Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintMaskBuilder.Build(document, [1]));
        Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintIndexPlanner.Plan(document));
        Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintRleEncoder.Encode(document));
        Assert.Throws<InvalidOperationException>(() =>
            CarpetPrintPaletteReportBuilder.Build(document));
        Assert.Throws<InvalidOperationException>(() =>
            CarpetRowColorReportBuilder.Build(document));
    }

    private static int CountCsvFields(string line)
    {
        var count = 1;
        var quoted = false;
        for (var index = 0; index < line.Length; index++)
        {
            if (line[index] == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    index++;
                    continue;
                }
                quoted = !quoted;
            }
            else if (line[index] == ',' && !quoted)
            {
                count++;
            }
        }
        Assert.False(quoted);
        return count;
    }

    private static CarpetDocument CreateVariedDocument(int width, int height, int paletteSize, int seed)
    {
        var palette = new CarpetPalette(Enumerable.Range(0, paletteSize)
            .Select(index => new PaletteColor((byte)(index * 20), (byte)(255 - index * 20), (byte)(index * 13)))
            .ToArray());
        var grid = new KnotGrid(width, height);
        var random = new Random(seed);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            grid.SetColorIndex(x, y, random.Next(paletteSize));
        return new CarpetDocument("Varied", grid, palette, new CarpetDensity(35, 35));
    }

    private static CarpetDocument CreateDocument()
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 255, 0)
        ]);
        var grid = new KnotGrid(4, 3);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(2, 1, 2);
        return new CarpetDocument("Test", grid, palette, new CarpetDensity(35, 35));
    }
}
