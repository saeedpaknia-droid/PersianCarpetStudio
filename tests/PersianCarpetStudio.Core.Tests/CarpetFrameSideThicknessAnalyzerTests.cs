using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameSideThicknessAnalyzerTests
{
    [Fact]
    public void Analyze_DetectsDifferentThicknessOnAllFourSides()
    {
        var grid = new KnotGrid(120, 100);
        const int inset = 8;
        const int trim = 8;

        // Each side has its own thickness; corners are deliberately left untouched.
        for (var depth = 0; depth < 2; depth++)
        for (var x = inset + trim; x < grid.Width - inset - trim; x++)
            grid.SetColorIndex(x, inset + depth, 1);

        for (var depth = 0; depth < 4; depth++)
        for (var x = inset + trim; x < grid.Width - inset - trim; x++)
            grid.SetColorIndex(x, grid.Height - inset - 1 - depth, 2);

        for (var depth = 0; depth < 3; depth++)
        for (var y = inset + trim; y < grid.Height - inset - trim; y++)
            grid.SetColorIndex(inset + depth, y, 3);

        for (var depth = 0; depth < 5; depth++)
        for (var y = inset + trim; y < grid.Height - inset - trim; y++)
            grid.SetColorIndex(grid.Width - inset - 1 - depth, y, 4);

        var result = CarpetFrameSideThicknessAnalyzer.Analyze(grid, inset, maxThickness: 8);

        Assert.Equal(2, result.Top);
        Assert.Equal(4, result.Bottom);
        Assert.Equal(3, result.Left);
        Assert.Equal(5, result.Right);
    }

    [Fact]
    public void Analyze_DetectsUniformThicknessOnAllSides()
    {
        var grid = new KnotGrid(100, 100);
        const int inset = 6;
        const int thickness = 3;

        for (var y = inset; y < grid.Height - inset; y++)
        for (var x = inset; x < grid.Width - inset; x++)
        {
            var distance = Math.Min(Math.Min(x - inset, grid.Width - inset - 1 - x),
                Math.Min(y - inset, grid.Height - inset - 1 - y));
            if (distance < thickness)
                grid.SetColorIndex(x, y, 1);
        }

        var result = CarpetFrameSideThicknessAnalyzer.Analyze(grid, inset, maxThickness: 8);

        Assert.Equal(new CarpetFrameSideThickness(3, 3, 3, 3), result);
    }

    [Fact]
    public void Analyze_RejectsInvalidSamplingParameters()
    {
        var grid = new KnotGrid(40, 40);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetFrameSideThicknessAnalyzer.Analyze(grid, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetFrameSideThicknessAnalyzer.Analyze(grid, 4, maxThickness: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetFrameSideThicknessAnalyzer.Analyze(grid, 4, similarityThreshold: 1.1));
    }

    [Fact]
    public void Analyze_HandlesSparseHighPaletteIndices()
    {
        var grid = new KnotGrid(40, 40, 30_000_000);
        const int inset = 4;
        const int trim = 6;

        for (var depth = 0; depth < 2; depth++)
        for (var x = inset + trim; x < grid.Width - inset - trim; x++)
            grid.SetColorIndex(x, inset + depth, 10_000_000);

        for (var depth = 0; depth < 4; depth++)
        for (var x = inset + trim; x < grid.Width - inset - trim; x++)
            grid.SetColorIndex(x, grid.Height - inset - 1 - depth, 20_000_000);

        for (var depth = 0; depth < 3; depth++)
        for (var y = inset + trim; y < grid.Height - inset - trim; y++)
            grid.SetColorIndex(inset + depth, y, 15_000_000);

        for (var depth = 0; depth < 5; depth++)
        for (var y = inset + trim; y < grid.Height - inset - trim; y++)
            grid.SetColorIndex(grid.Width - inset - 1 - depth, y, 25_000_000);

        var result = CarpetFrameSideThicknessAnalyzer.Analyze(grid, inset, maxThickness: 6);

        Assert.Equal(new CarpetFrameSideThickness(2, 4, 3, 5), result);
    }

    [Fact]
    public void Analyze_RejectsSampledEdgesWithMoreThan512DistinctColors()
    {
        var grid = new KnotGrid(1200, 40);
        const int inset = 4;
        const int trim = 6;
        for (var x = inset + trim; x < grid.Width - inset - trim; x++)
            grid.SetColorIndex(x, inset, 1_000_000 + x);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            CarpetFrameSideThicknessAnalyzer.Analyze(grid, inset, maxThickness: 6));

        Assert.Contains("at most 512 distinct colors", exception.Message);
    }
}
