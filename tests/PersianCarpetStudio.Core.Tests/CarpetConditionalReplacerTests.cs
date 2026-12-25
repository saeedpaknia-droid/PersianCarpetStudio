using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetConditionalReplacerTests
{
    [Fact]
    public void Apply_ReplacesTargetOnlyWhenNeighborThresholdIsMet()
    {
        var grid = new KnotGrid(3, 3, 0);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(2, 0, 2);
        grid.SetColorIndex(0, 1, 2);
        var original = grid.ToArray();

        var result = CarpetConditionalReplacer.Apply(grid, 3,
            new CarpetConditionalReplaceOptions(1, 0, 2, MinimumMatchingNeighbors: 4));

        Assert.Equal(1, result.MatchingTargetKnotCount);
        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(0, result.Grid.GetColorIndex(1, 1));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Apply_CanExcludeDiagonalNeighbors()
    {
        var grid = new KnotGrid(3, 3, 0);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(0, 0, 2);
        grid.SetColorIndex(2, 0, 2);

        var diagonal = CarpetConditionalReplacer.Apply(grid, 3,
            new CarpetConditionalReplaceOptions(1, 0, 2, 2, IncludeDiagonals: true));
        var orthogonal = CarpetConditionalReplacer.Apply(grid, 3,
            new CarpetConditionalReplaceOptions(1, 0, 2, 2, IncludeDiagonals: false));

        Assert.Equal(1, diagonal.ChangedKnotCount);
        Assert.Equal(0, orthogonal.ChangedKnotCount);
    }

    [Fact]
    public void Apply_ValidatesPaletteAndNeighborThreshold()
    {
        var grid = new KnotGrid(2, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetConditionalReplacer.Apply(grid, 2,
            new CarpetConditionalReplaceOptions(0, 1, 0, 9)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetConditionalReplacer.Apply(grid, 2,
            new CarpetConditionalReplaceOptions(0, 2, 0)));
    }
}
