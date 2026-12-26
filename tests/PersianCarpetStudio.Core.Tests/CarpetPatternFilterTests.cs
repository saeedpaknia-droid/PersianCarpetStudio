using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPatternFilterTests
{
    [Fact]
    public void Apply_ReplacesCenterWhenWildcardTemplateMatches()
    {
        var grid = new KnotGrid(5, 5, 1);
        grid.SetColorIndex(2, 2, 0);
        var pattern = new int?[]
        {
            null, 1, null,
            1, 0, 1,
            null, 1, null
        };

        var result = CarpetPatternFilter.Apply(grid, 3,
        [
            new CarpetPatternFilterRule(3, 3, pattern, 2)
        ]);

        Assert.Equal(1, result.ChangedKnotCount);
        Assert.Equal(1, result.RuleMatchCounts[0]);
        Assert.Equal(2, result.Grid.GetColorIndex(2, 2));
        Assert.Equal(0, grid.GetColorIndex(2, 2));
    }

    [Fact]
    public void Apply_UsesOriginalSnapshotAndFirstMatchingRule()
    {
        var grid = new KnotGrid(5, 1, 0);
        var rules = new[]
        {
            new CarpetPatternFilterRule(1, 1, new int?[] { 0 }, 1),
            new CarpetPatternFilterRule(1, 1, new int?[] { 0 }, 2)
        };

        var result = CarpetPatternFilter.Apply(grid, 3, rules);

        Assert.Equal(5, result.ChangedKnotCount);
        Assert.Equal(new[] { 5, 0 }, result.RuleMatchCounts);
        Assert.All(Enumerable.Range(0, 5), x => Assert.Equal(1, result.Grid.GetColorIndex(x, 0)));
        Assert.All(Enumerable.Range(0, 5), x => Assert.Equal(0, grid.GetColorIndex(x, 0)));
    }

    [Fact]
    public void Apply_RequiresFullWindowUnlessPartialWindowsAreEnabled()
    {
        var grid = new KnotGrid(2, 1, 0);
        var rule = new CarpetPatternFilterRule(3, 1,
            new int?[] { null, 0, null }, 1);

        var strict = CarpetPatternFilter.Apply(grid, 2, [rule]);
        var partial = CarpetPatternFilter.Apply(grid, 2, [rule], allowPartialWindows: true);

        Assert.Equal(0, strict.ChangedKnotCount);
        Assert.Equal(2, partial.ChangedKnotCount);
    }

    [Fact]
    public void Apply_RejectsPatternWorkThatExceedsSafetyBudget()
    {
        var grid = new KnotGrid(1000, 1000, 0);
        var pattern = Enumerable.Repeat<int?>(0, 15 * 15).ToArray();

        Assert.Throws<InvalidOperationException>(() => CarpetPatternFilter.Apply(grid, 2,
        [
            new CarpetPatternFilterRule(15, 15, pattern, 1)
        ]));
    }

    [Fact]
    public void Apply_RejectsEvenDimensionsAndWildcardCenter()
    {
        var grid = new KnotGrid(3, 3, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPatternFilter.Apply(grid, 2,
        [
            new CarpetPatternFilterRule(2, 1, new int?[] { 0, 0 }, 1)
        ]));
        Assert.Throws<ArgumentException>(() => CarpetPatternFilter.Apply(grid, 2,
        [
            new CarpetPatternFilterRule(3, 1, new int?[] { null, null, null }, 1)
        ]));
    }
}
