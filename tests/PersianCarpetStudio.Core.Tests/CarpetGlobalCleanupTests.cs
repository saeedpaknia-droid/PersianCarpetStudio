using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetGlobalCleanupTests
{
    [Fact]
    public void Apply_RunsSelectedStagesInOrderWithoutMutatingSource()
    {
        var grid = new KnotGrid(3, 3, 1);
        grid.SetColorIndex(1, 1, 0);
        var original = grid.ToArray();

        var result = CarpetGlobalCleanup.Apply(grid, 3, new CarpetGlobalCleanupOptions
        {
            RemoveSmallComponents = true,
            MaximumComponentKnots = 1,
            ComponentPaletteIndex = 0,
            ApplyNeighborFilter = false,
            PatternRules =
            [
                new CarpetPatternFilterRule(1, 1, new int?[] { 1 }, 2)
            ]
        });

        Assert.Equal(2, result.Grid.GetColorIndex(1, 1));
        Assert.All(Enumerable.Range(0, 3), y =>
            Assert.All(Enumerable.Range(0, 3), x => Assert.Equal(2, result.Grid.GetColorIndex(x, y))));
        Assert.Equal(original, grid.ToArray());
        Assert.Equal(2, result.Stages.Count);
        Assert.Equal("Small components", result.Stages[0].Stage);
        Assert.Equal(1, result.Stages[0].ChangedKnotCount);
        Assert.Equal("Pattern filter", result.Stages[1].Stage);
        Assert.Equal(9, result.Stages[1].ChangedKnotCount);
        Assert.Equal(10, result.TotalStageChanges);
    }

    [Fact]
    public void Apply_RequiresAtLeastOneStage()
    {
        var grid = new KnotGrid(2, 2, 0);
        Assert.Throws<ArgumentException>(() => CarpetGlobalCleanup.Apply(
            grid, 1, new CarpetGlobalCleanupOptions
            {
                RemoveSmallComponents = false,
                ApplyNeighborFilter = false
            }));
    }

    [Fact]
    public void Apply_RejectsCleanupTargetOutsideActivePalette()
    {
        var grid = new KnotGrid(2, 2, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetGlobalCleanup.Apply(
            grid, 1, new CarpetGlobalCleanupOptions
            {
                RemoveSmallComponents = true,
                ComponentPaletteIndex = 1
            }));
    }

    [Fact]
    public void Apply_ValidatesPaletteIndicesBeforeRunningStages()
    {
        var grid = new KnotGrid(2, 2, 1);
        Assert.Throws<ArgumentException>(() => CarpetGlobalCleanup.Apply(
            grid, 1, new CarpetGlobalCleanupOptions()));
    }
}
