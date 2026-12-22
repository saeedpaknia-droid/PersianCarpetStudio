using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxCarpetReconstructionServiceTests
{
    [Fact]
    public void CreateResult_RetainsOriginalPaletteAndReportsUnusedColors()
    {
        var sourcePalette = new CarpetPalette(
        [
            new PaletteColor(10, 20, 30),
            new PaletteColor(40, 50, 60, 128),
            new PaletteColor(70, 80, 90)
        ]);
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(2, 2),
            sourcePalette,
            new CarpetDensity(7, 8));
        var output = new KnotGrid(3, 1);
        output.SetColorIndex(0, 0, 2);
        output.SetColorIndex(1, 0, 0);
        output.SetColorIndex(2, 0, 2);

        var result = OnnxCarpetReconstructionService.CreateResult(
            source, output, new string('a', 64));

        Assert.Same(sourcePalette, result.Document.Palette);
        Assert.Equal(new[] { 2, 0, 2 }, result.Document.Grid.ToArray());
        Assert.Equal(3, result.Report.OutputKnotCount);
        Assert.Equal(2, result.Report.UsedPaletteColorCount);
        Assert.Equal(new[] { 1 }, result.Report.UnusedPaletteIndices);
        Assert.Equal(2, result.Report.SourceWidth);
        Assert.Equal(3, result.Report.OutputWidth);
        Assert.Equal(new string('A', 64), result.Report.ModelSha256);
    }

    [Fact]
    public void CreateResult_RejectsOutputIndexOutsideOriginalPalette()
    {
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));
        var output = new KnotGrid(1, 1);
        output.SetColorIndex(0, 0, 1);

        Assert.Throws<InvalidDataException>(() =>
            OnnxCarpetReconstructionService.CreateResult(source, output, new string('b', 64)));
    }

    [Fact]
    public void CreateResult_RejectsInvalidModelFingerprint()
    {
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            OnnxCarpetReconstructionService.CreateResult(
                source, new KnotGrid(1, 1), "not-a-sha256"));
    }
}
