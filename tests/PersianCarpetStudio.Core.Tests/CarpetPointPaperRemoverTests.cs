using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPointPaperRemoverTests
{
    [Fact]
    public void Remove_DetectsFullHorizontalAndVerticalPaperLinesAndReplacesOnlyPaperKnots()
    {
        var grid = new KnotGrid(5, 5, 1);
        for (var x = 0; x < 5; x++)
            grid.SetColorIndex(x, 2, 0);
        for (var y = 0; y < 5; y++)
            grid.SetColorIndex(2, y, 0);
        var original = grid.ToArray();

        var result = CarpetPointPaperRemover.Remove(grid,
            new CarpetPointPaperRemovalOptions
            {
                PaperPaletteIndex = 0,
                MinimumLineCoverageRatio = 0.8,
                MaximumSearchRadius = 2,
                Directions = CarpetPaperGridDirections.Both
            });

        Assert.Equal(new[] { 2 }, result.DetectedHorizontalRows);
        Assert.Equal(new[] { 2 }, result.DetectedVerticalColumns);
        Assert.Equal(9, result.ChangedKnotCount);
        Assert.All(result.Grid.ToArray(), color => Assert.Equal(1, color));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void DetectPaperColors_RanksFullCoverageScanColorAheadOfBackgroundColor()
    {
        var grid = new KnotGrid(5, 5, 1);
        for (var x = 0; x < 5; x++)
            grid.SetColorIndex(x, 2, 0);
        for (var y = 0; y < 5; y++)
            grid.SetColorIndex(2, y, 0);

        var candidates = CarpetPointPaperRemover.DetectPaperColors(
            grid, paletteCount: 2, minimumLineCoverageRatio: 0.8);

        Assert.Equal(0, candidates[0].PaletteIndex);
        Assert.Equal(1, candidates[0].HorizontalLineCount);
        Assert.Equal(1, candidates[0].VerticalLineCount);
        Assert.Equal(1, candidates[0].Score, 8);
    }

    [Fact]
    public void DetectPaperColors_RespectsDirectionAndRejectsInvalidPaletteCount()
    {
        var grid = new KnotGrid(4, 4, 1);
        for (var x = 0; x < 4; x++)
            grid.SetColorIndex(x, 1, 0);

        var candidates = CarpetPointPaperRemover.DetectPaperColors(
            grid, 2, 0.9, CarpetPaperGridDirections.Horizontal);

        Assert.Contains(candidates, candidate => candidate.PaletteIndex == 0 &&
            candidate.HorizontalLineCount == 1 && candidate.VerticalLineCount == 0);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPointPaperRemover.DetectPaperColors(grid, 0));
    }

    [Fact]
    public void Remove_DoesNotRemoveIsolatedPaperColoredMotifDots()
    {
        var grid = new KnotGrid(5, 5, 1);
        grid.SetColorIndex(2, 2, 0);

        var result = CarpetPointPaperRemover.Remove(grid,
            new CarpetPointPaperRemovalOptions
            {
                PaperPaletteIndex = 0,
                MinimumLineCoverageRatio = 0.8
            });

        Assert.Equal(0, result.ChangedKnotCount);
        Assert.Equal(0, result.Grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void Remove_RespectsSelectedDirection()
    {
        var grid = new KnotGrid(4, 4, 1);
        for (var y = 0; y < 4; y++)
            grid.SetColorIndex(1, y, 0);

        var result = CarpetPointPaperRemover.Remove(grid,
            new CarpetPointPaperRemovalOptions
            {
                PaperPaletteIndex = 0,
                MinimumLineCoverageRatio = 0.9,
                Directions = CarpetPaperGridDirections.Horizontal
            });

        Assert.Empty(result.DetectedVerticalColumns);
        Assert.Empty(result.DetectedHorizontalRows);
        Assert.Equal(0, result.ChangedKnotCount);
    }

    [Fact]
    public void Remove_ValidatesCoverageAndSearchRadius()
    {
        var grid = new KnotGrid(2, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPointPaperRemover.Remove(grid,
                new CarpetPointPaperRemovalOptions { MinimumLineCoverageRatio = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPointPaperRemover.Remove(grid,
                new CarpetPointPaperRemovalOptions { MaximumSearchRadius = 0 }));
    }
}
