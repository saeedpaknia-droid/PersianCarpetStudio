using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFloatAnalyzerTests
{
    [Fact]
    public void Analyze_FindsOnlyRunsLongerThanTheConfiguredHorizontalLimit()
    {
        var grid = new KnotGrid(8, 2);
        for (var x = 1; x <= 5; x++)
            grid.SetColorIndex(x, 0, 1);
        for (var x = 2; x <= 4; x++)
            grid.SetColorIndex(x, 1, 1);

        var result = CarpetFloatAnalyzer.Analyze(grid, 1, 3, CarpetFloatDirections.Horizontal);

        var run = Assert.Single(result);
        Assert.Equal(0, run.FixedCoordinate);
        Assert.Equal(1, run.StartCoordinate);
        Assert.Equal(5, run.Length);
        Assert.Equal(CarpetFloatDirections.Horizontal, run.Direction);
    }

    [Fact]
    public void ReplaceWithColor_ChangesOnlyReportedKnotsAndPreservesSource()
    {
        var grid = new KnotGrid(5, 1);
        for (var x = 1; x <= 3; x++)
            grid.SetColorIndex(x, 0, 1);
        var original = grid.ToArray();
        var run = new CarpetFloatRun(1, CarpetFloatDirections.Horizontal, 0, 1, 3);

        var result = CarpetFloatAnalyzer.ReplaceWithColor(grid, [run], 2);

        Assert.Equal(3, result.ReplacedKnotCount);
        Assert.Equal(new[] { 0, 2, 2, 2, 0 }, Enumerable.Range(0, 5)
            .Select(x => result.Grid.GetColorIndex(x, 0)));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Repair_NeighborMajorityUsesUnchangedSurroundingSnapshot()
    {
        var grid = new KnotGrid(5, 3);
        for (var x = 0; x < 5; x++)
        {
            grid.SetColorIndex(x, 0, 2);
            grid.SetColorIndex(x, 2, 2);
        }
        for (var x = 1; x <= 3; x++)
            grid.SetColorIndex(x, 1, 1);
        var original = grid.ToArray();

        var result = CarpetFloatAnalyzer.Repair(grid,
            [new CarpetFloatRun(1, CarpetFloatDirections.Horizontal, 1, 1, 3)],
            new CarpetFloatRepairOptions
            {
                Strategy = CarpetFloatRepairStrategy.NeighborMajority,
                IncludeDiagonalNeighbors = false
            });

        Assert.Equal(3, result.ReplacedKnotCount);
        Assert.Equal(new[] { 2, 2, 2 }, Enumerable.Range(1, 3)
            .Select(x => result.Grid.GetColorIndex(x, 1)));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Repair_NearestPerpendicularBoundaryUsesClosestColorAndDeterministicTieBreak()
    {
        var grid = new KnotGrid(5, 4);
        for (var x = 0; x < 5; x++)
        {
            grid.SetColorIndex(x, 1, 2);
            grid.SetColorIndex(x, 3, 3);
        }
        for (var x = 1; x <= 3; x++)
            grid.SetColorIndex(x, 2, 1);

        var result = CarpetFloatAnalyzer.Repair(grid,
            [new CarpetFloatRun(1, CarpetFloatDirections.Horizontal, 2, 1, 3)],
            new CarpetFloatRepairOptions
            {
                Strategy = CarpetFloatRepairStrategy.NearestPerpendicularBoundary
            });

        Assert.Equal(3, result.ReplacedKnotCount);
        Assert.Equal(new[] { 2, 2, 2 }, Enumerable.Range(1, 3)
            .Select(x => result.Grid.GetColorIndex(x, 2)));
    }

    [Fact]
    public void Repair_ExplicitColorRequiresReplacementIndex()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(1, 0, 1);

        Assert.Throws<ArgumentException>(() => CarpetFloatAnalyzer.Repair(grid,
            [new CarpetFloatRun(1, CarpetFloatDirections.Horizontal, 0, 1, 1)],
            new CarpetFloatRepairOptions()));
    }

    [Fact]
    public void Analyze_CanDetectVerticalRuns()
    {
        var grid = new KnotGrid(2, 5);
        for (var y = 0; y < 5; y++)
            grid.SetColorIndex(1, y, 4);

        var run = Assert.Single(CarpetFloatAnalyzer.Analyze(
            grid, 4, 4, CarpetFloatDirections.Vertical));
        Assert.Equal(1, run.FixedCoordinate);
        Assert.Equal(0, run.StartCoordinate);
        Assert.Equal(5, run.Length);
    }
}
