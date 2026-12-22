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

        // The four sides deliberately use different motif directions and phases.
        // Their color distributions remain comparable, so detection must rely on
        // the frame geometry rather than identical side-by-side motif sequences.
        for (var x = 8; x < 112; x++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(x, 8 + offset, ((x / 2) % 2) + 1);
            grid.SetColorIndex(x, 91 - offset, (((x + 1) / 2) % 2) + 1);
        }

        for (var y = 8; y < 92; y++)
        for (var offset = 0; offset < 3; offset++)
        {
            grid.SetColorIndex(8 + offset, y, ((y / 3) % 2) + 1);
            grid.SetColorIndex(111 - offset, y, (((y + 1) / 3) % 2) + 1);
        }

        // A contrasting inner field provides a clear frame-to-field boundary.
        for (var y = 11; y < 89; y++)
        for (var x = 11; x < 109; x++)
            if (Math.Min(Math.Min(x - 11, 108 - x), Math.Min(y - 11, 88 - y)) >= 0)
                grid.SetColorIndex(x, y, 3);

        var suggestions = CarpetFrameBandDetector.Suggest(grid);

        Assert.Contains(suggestions, item => item.Inset == 8 && item.Thickness == 3);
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

}
