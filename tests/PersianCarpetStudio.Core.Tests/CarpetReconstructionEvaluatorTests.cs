using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetReconstructionEvaluatorTests
{
    private static CarpetPalette Palette() => new(
    [
        new PaletteColor(0, 0, 0),
        new PaletteColor(255, 255, 255),
        new PaletteColor(200, 100, 50)
    ]);

    private static CarpetDocument Document(string name, int[] cells)
    {
        var grid = new KnotGrid(2, 2);
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 2; x++)
            grid.SetColorIndex(x, y, cells[y * 2 + x]);
        return new CarpetDocument(name, grid, Palette(), new CarpetDensity(7, 7));
    }

    [Fact]
    public void Evaluate_ComputesExactAccuracyAndPerColorIou()
    {
        var expected = Document("Expected", [0, 1, 1, 2]);
        var actual = Document("Actual", [0, 2, 1, 2]);

        var report = CarpetReconstructionEvaluator.Evaluate(expected, actual);

        Assert.Equal(4, report.KnotCount);
        Assert.Equal(3, report.ExactMatches);
        Assert.Equal(0.75, report.ExactAccuracy);
        Assert.Equal(3, report.PerColor.Count);
        Assert.Equal(1.0, report.PerColor.Single(item => item.PaletteIndex == 0).IntersectionOverUnion);
        Assert.Equal(0.5, report.PerColor.Single(item => item.PaletteIndex == 1).IntersectionOverUnion);
        Assert.Equal(0.5, report.PerColor.Single(item => item.PaletteIndex == 2).IntersectionOverUnion);
        Assert.Equal(2.0 / 3.0, report.MeanIntersectionOverUnion, 5);
    }

    [Fact]
    public void Evaluate_RejectsDifferentGridDimensions()
    {
        var expected = Document("Expected", [0, 1, 1, 2]);
        var otherGrid = new KnotGrid(1, 1);
        var actual = new CarpetDocument("Actual", otherGrid, Palette(), new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            CarpetReconstructionEvaluator.Evaluate(expected, actual));
    }

    [Fact]
    public void Evaluate_RejectsDifferentOrderedPalettes()
    {
        var expected = Document("Expected", [0, 1, 1, 2]);
        var reversed = new CarpetPalette(
        [
            new PaletteColor(255, 255, 255),
            new PaletteColor(0, 0, 0),
            new PaletteColor(200, 100, 50)
        ]);
        var actual = new CarpetDocument("Actual", new KnotGrid(2, 2), reversed, new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            CarpetReconstructionEvaluator.Evaluate(expected, actual));
    }
}
