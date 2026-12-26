using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetRowColorReportBuilderTests
{
    [Fact]
    public void Build_CountsEachPaletteColorPerOneBasedRow()
    {
        var document = CreateDocument(
            [0, 0, 1, 1, 1, 2],
            [2, 2, 2, 0, 0, 1]);

        var report = CarpetRowColorReportBuilder.Build(document);

        Assert.Equal(6, report.Width);
        Assert.Equal(2, report.Height);
        Assert.Equal(12, report.TotalKnots);
        Assert.Equal(
        [
            new CarpetRowColorCount(1, 0, 2),
            new CarpetRowColorCount(1, 1, 3),
            new CarpetRowColorCount(1, 2, 1),
            new CarpetRowColorCount(2, 0, 2),
            new CarpetRowColorCount(2, 1, 1),
            new CarpetRowColorCount(2, 2, 3)
        ], report.Entries);
    }

    [Fact]
    public void Build_OmitsColorsNotPresentInARow()
    {
        var document = CreateDocument([1, 1, 1], [0, 0, 0]);

        var report = CarpetRowColorReportBuilder.Build(document);

        Assert.Equal(2, report.Entries.Count);
        Assert.DoesNotContain(report.Entries, entry => entry.Row == 1 && entry.PaletteIndex == 0);
        Assert.DoesNotContain(report.Entries, entry => entry.Row == 2 && entry.PaletteIndex == 1);
    }

    [Fact]
    public void Build_RejectsNullDocument()
    {
        Assert.Throws<ArgumentNullException>(() => CarpetRowColorReportBuilder.Build(null!));
    }

    private static CarpetDocument CreateDocument(params int[][] rows)
    {
        var width = rows[0].Length;
        Assert.All(rows, row => Assert.Equal(width, row.Length));
        var grid = new KnotGrid(width, rows.Length);
        for (var y = 0; y < rows.Length; y++)
        for (var x = 0; x < width; x++)
            grid.SetColorIndex(x, y, rows[y][x]);

        var palette = new CarpetPalette(
        [
            new PaletteColor(180, 20, 20),
            new PaletteColor(20, 40, 180),
            new PaletteColor(20, 160, 40)
        ]);
        return new CarpetDocument("Row color report test", grid, palette, new CarpetDensity(35, 35));
    }
}
