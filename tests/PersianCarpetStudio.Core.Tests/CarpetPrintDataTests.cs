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
