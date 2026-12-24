using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizePreflightReportTests
{
    [Fact]
    public void Analyze_ReportsExactLostPaletteCountWhenDisplayedIndexListIsBounded()
    {
        const int paletteSize = 5_000;
        var palette = new CarpetPalette(Enumerable.Range(0, paletteSize)
            .Select(index => new PaletteColor(
                (byte)(index & 0xFF),
                (byte)((index >> 8) & 0xFF),
                (byte)((index >> 16) & 0xFF))));

        var sourceGrid = new KnotGrid(paletteSize, 1);
        for (var index = 0; index < paletteSize; index++)
            sourceGrid.SetColorIndex(index, 0, index);

        var candidateGrid = new KnotGrid(1, 1);
        var source = new CarpetDocument(
            "Source", sourceGrid, palette, new CarpetDensity(7, 7));
        var candidate = new CarpetDocument(
            "Candidate", candidateGrid, palette, new CarpetDensity(7, 7));

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.Equal(paletteSize - 1, report.LostPaletteColorCount);
        Assert.Equal(4_096, report.LostPaletteIndices.Count);
        Assert.Equal(paletteSize - 1 - 4_096, report.OmittedLostPaletteColorCount);
        Assert.True(report.HasWarnings);
        Assert.Equal(paletteSize, report.SourceUsedColors);
        Assert.Equal(1, report.TargetUsedColors);
    }

    [Fact]
    public void Analyze_RejectsDocumentsWithDifferentPaletteSizes()
    {
        var source = new CarpetDocument(
            "Source",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));
        var candidate = new CarpetDocument(
            "Candidate",
            new KnotGrid(1, 1),
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(255, 255, 255)
            ]),
            new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            CarpetResizePreflightReport.Analyze(source, candidate));
    }
}
