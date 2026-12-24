using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameBandDetectorTests
{
    [Fact]
    public void Suggest_FindsTwoDistinctNestedFrameBands()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 4, 3, 1);
        PaintRing(grid, 12, 3, 2);

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.Contains(suggestions, item => item.Inset == 4 && item.Thickness == 3);
        Assert.Contains(suggestions, item => item.Inset == 12 && item.Thickness == 3);
        Assert.All(suggestions, item => Assert.InRange(item.Confidence, 0.48, 1));
    }

    [Fact]
    public void Suggest_ReportsRepeatPeriodForRepeatedBorderMotif()
    {
        var grid = new KnotGrid(120, 100);
        for (var y = 8; y < 92; y++)
        for (var x = 8; x < 112; x++)
        {
            var edgeDistance = Math.Min(Math.Min(x - 8, 111 - x), Math.Min(y - 8, 91 - y));
            if (edgeDistance >= 3) continue;

            if (y is >= 8 and < 11 or >= 89)
            {
                grid.SetColorIndex(x, y, (x / 4) % 2 == 0 ? 1 : 2);
            }
            else
            {
                // Deliberately non-periodic vertical sides: the fixture should report
                // only the horizontal top and bottom repeat directions.
                var noise = (y * 17 + y * y * 13 + y / 3) % 11;
                grid.SetColorIndex(x, y, noise < 5 ? 3 : 4);
            }
        }

        var suggestion = CarpetFrameBandDetector.Suggest(grid)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .OrderByDescending(item => item.Confidence)
            .FirstOrDefault();

        Assert.NotNull(suggestion);
        Assert.InRange(suggestion!.RepeatPeriodKnots, 2, 24);
        Assert.True(suggestion.RepeatConfidence >= 0.72);
        Assert.Equal(CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom,
            suggestion.RepeatSides);
        Assert.Contains("repeating motif", suggestion.Evidence);
    }

    [Fact]
    public void Suggest_DoesNotReportRepeatWhenOnlyOneBorderSideRepeats()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 8, 3, 1);
        for (var x = 8; x < 112; x++)
        for (var y = 8; y < 11; y++)
            grid.SetColorIndex(x, y, (x / 4) % 2 == 0 ? 1 : 2);

        var suggestion = CarpetFrameBandDetector.Suggest(grid)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .OrderByDescending(item => item.Confidence)
            .FirstOrDefault();

        Assert.NotNull(suggestion);
        Assert.Equal(0, suggestion!.RepeatPeriodKnots);
        Assert.Equal(0, suggestion.RepeatSideCount);
        Assert.Equal(CarpetFrameBandRepeatSides.None, suggestion.RepeatSides);
    }

    [Fact]
    public void Suggest_LabelsNestedBandsFromOuterToInner()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 4, 3, 1);
        PaintRing(grid, 12, 3, 2);
        PaintRing(grid, 20, 2, 1);

        var suggestions = CarpetFrameBandDetector.Suggest(grid)
            .OrderBy(item => item.Inset)
            .ToArray();

        Assert.True(suggestions.Length >= 2);
        Assert.Equal(Enumerable.Range(1, suggestions.Length),
            suggestions.Select(item => item.LayerIndex));
        Assert.Equal(CarpetFrameBandRole.OuterFrame, suggestions[0].Role);
        Assert.Equal(CarpetFrameBandRole.InnerAccent, suggestions[^1].Role);
        if (suggestions.Length > 2)
            Assert.All(suggestions.Skip(1).SkipLast(1),
                item => Assert.Equal(CarpetFrameBandRole.InnerFrame, item.Role));
    }

    [Fact]
    public void Suggest_DetectsNestedBandsWithDifferentThicknesses()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 5, 2, 1);
        PaintRing(grid, 14, 4, 2);

        var suggestions = CarpetFrameBandDetector.Suggest(grid)
            .OrderBy(item => item.Inset)
            .ToArray();

        Assert.Contains(suggestions, item => item.Inset == 5 && item.Thickness == 2);
        Assert.Contains(suggestions, item => item.Inset == 14 && item.Thickness == 4);
        Assert.Equal(Enumerable.Range(1, suggestions.Length),
            suggestions.Select(item => item.LayerIndex));
    }

    [Fact]
    public void Suggest_ScoresFourSidedFramesAboveSingleEdgeBands()
    {
        var framed = new KnotGrid(120, 100);
        PaintRing(framed, 8, 3, 1);

        var oneSided = new KnotGrid(120, 100);
        for (var y = 8; y < 92; y++)
        for (var x = 8; x < 111; x++)
            if (y < 11)
                oneSided.SetColorIndex(x, y, 1);

        var frameScore = CarpetFrameBandDetector.Suggest(framed)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .Select(item => item.Confidence)
            .DefaultIfEmpty(0)
            .Max();
        var edgeScore = CarpetFrameBandDetector.Suggest(oneSided)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .Select(item => item.Confidence)
            .DefaultIfEmpty(0)
            .Max();

        Assert.True(frameScore > edgeScore,
            $"Expected four-sided frame score {frameScore:P0} to exceed one-edge score {edgeScore:P0}.");
    }

    [Fact]
    public void Suggest_RejectsUniformMap()
    {
        var grid = new KnotGrid(100, 80);
        Assert.Empty(CarpetFrameBandDetector.Suggest(grid));
    }

    [Fact]
    public void Suggest_ReturnsNoBandsForTinyMap()
    {
        var grid = new KnotGrid(12, 12);
        grid.SetColorIndex(0, 0, 1);
        Assert.Empty(CarpetFrameBandDetector.Suggest(grid));
    }

    [Fact]
    public void Suggest_DetectsAsymmetricFrameMotifsAcrossAllFourSides()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 8, 3, 1);

        // Keep a clear rectangular frame, but vary the motif and phase by side.
        // Corner zones remain the base frame color so each side has an unambiguous run.
        for (var x = 14; x < 106; x++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(x, 8 + offset, (x % 3 == 0) ? 2 : 1);
            grid.SetColorIndex(x, 89 + offset, (x % 4 < 2) ? 3 : 1);
        }

        for (var y = 14; y < 86; y++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(8 + offset, y, (y % 5 < 2) ? 2 : 1);
            grid.SetColorIndex(109 + offset, y, (y % 7 < 3) ? 3 : 1);
        }

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.Contains(suggestions, item => item.Inset == 8 && item.Thickness == 3);
    }

    [Fact]
    public void Suggest_DetectsHorizontalRepeatsWithDifferentSidePalettesAndPhases()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 8, 3, 1);

        // Top and bottom use the same six-knot rhythm but intentionally different
        // palettes and phase. The vertical sides are irregular and must not be reported.
        for (var x = 8; x < 112; x++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(x, 8 + offset, (x / 3) % 2 == 0 ? 2 : 3);
            grid.SetColorIndex(x, 89 + offset, ((x + 2) / 3) % 2 == 0 ? 4 : 5);
        }

        for (var y = 8; y < 92; y++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(8 + offset, y, (y * 17 + y * y * 13 + y / 3) % 11 < 5 ? 6 : 7);
            grid.SetColorIndex(109 + offset, y, (y * 19 + y * y * 7 + y / 4) % 13 < 6 ? 8 : 9);
        }

        var suggestion = CarpetFrameBandDetector.Suggest(grid)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .OrderByDescending(item => item.Confidence)
            .FirstOrDefault();

        Assert.NotNull(suggestion);
        Assert.Equal(6, suggestion!.RepeatPeriodKnots);
        Assert.True(suggestion.RepeatConfidence >= 0.72);
        Assert.Equal(CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom,
            suggestion.RepeatSides);
    }

    private static void PaintRing(KnotGrid grid, int inset, int thickness, int color)
    {
        for (var y = inset; y < grid.Height - inset; y++)
        for (var x = inset; x < grid.Width - inset; x++)
        {
            var edgeDistance = Math.Min(Math.Min(x - inset, grid.Width - inset - 1 - x),
                Math.Min(y - inset, grid.Height - inset - 1 - y));
            if (edgeDistance < thickness)
                grid.SetColorIndex(x, y, color);
        }
    }

    [Fact]
    public void Suggest_DetectsVerticalRepeatRhythmWithoutMarkingHorizontalSides()
    {
        var grid = new KnotGrid(120, 100);
        PaintRing(grid, 8, 3, 1);

        // Give the horizontal sides non-periodic content.
        for (var y = 8; y < 11; y++)
        for (var x = 8; x < 112; x++)
            grid.SetColorIndex(x, y, (x * 17 + x * x * 7 + y) % 13 < 6 ? 3 : 4);
        for (var y = 89; y < 92; y++)
        for (var x = 8; x < 112; x++)
            grid.SetColorIndex(x, y, (x * 11 + x * x * 5 + y) % 17 < 8 ? 5 : 6);

        // The two vertical sides have a six-knot repeat rhythm.
        for (var y = 8; y < 92; y++)
        for (var x = 8; x < 11; x++)
            grid.SetColorIndex(x, y, (y / 3) % 2 == 0 ? 1 : 2);
        for (var y = 8; y < 92; y++)
        for (var x = 109; x < 112; x++)
            grid.SetColorIndex(x, y, (y / 3) % 2 == 0 ? 1 : 2);

        var suggestion = CarpetFrameBandDetector.Suggest(grid)
            .Where(item => item.Inset == 8 && item.Thickness == 3)
            .OrderByDescending(item => item.Confidence)
            .FirstOrDefault();

        Assert.NotNull(suggestion);
        Assert.Equal(6, suggestion!.RepeatPeriodKnots);
        Assert.True(suggestion.RepeatConfidence >= 0.72);
        Assert.Equal(CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right,
            suggestion.RepeatSides);
    }


    [Fact]
    public void Suggest_HandlesSparseHighPaletteIndicesWithoutDenseHistograms()
    {
        var grid = new KnotGrid(24, 24);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var edgeDistance = Math.Min(Math.Min(x, grid.Width - 1 - x),
                Math.Min(y, grid.Height - 1 - y));
            grid.SetColorIndex(x, y, edgeDistance < 2
                ? ((x + y) % 2 == 0 ? 8_000_000 : 7_000_000)
                : 6_000_000);
        }

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.NotNull(suggestions);
    }

    [Fact]
    public void Suggest_StopsBeforeBuildingLargeHistogramsForRawPhotographs()
    {
        var grid = new KnotGrid(100, 100);
        var index = 0;
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, index++);

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.Empty(suggestions);
    }
}
