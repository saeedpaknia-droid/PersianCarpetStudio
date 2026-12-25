using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPileLoopCombinerTests
{
    [Fact]
    public void Apply_CreatesAlternatingPileLoopPatternOnlyInsideSelectedColor()
    {
        var source = new KnotGrid(4, 2, 1);
        source.SetColorIndex(3, 1, 2);
        var original = source.ToArray();
        var definition = new CarpetPileLoopDefinition(1, 3, 4,
            CarpetPileLoopPattern.AlternatingKnots);

        var result = CarpetPileLoopCombiner.Apply(source, definition);

        Assert.Equal(new[] { 3, 4, 3, 4 }, Enumerable.Range(0, 4)
            .Select(x => result.GetColorIndex(x, 0)));
        Assert.Equal(2, result.GetColorIndex(3, 1));
        Assert.Equal(original, source.ToArray());
    }

    [Fact]
    public void Apply_SupportsAlternateRowFlipAndScale()
    {
        var source = new KnotGrid(4, 4, 1);
        var definition = new CarpetPileLoopDefinition(1, 7, 8,
            CarpetPileLoopPattern.AlternatingKnots, Scale: 2, FlipOnAlternateRow: true);

        var result = CarpetPileLoopCombiner.Apply(source, definition);

        Assert.Equal(7, result.GetColorIndex(0, 0));
        Assert.Equal(7, result.GetColorIndex(1, 0));
        Assert.Equal(7, result.GetColorIndex(0, 1));
        Assert.Equal(7, result.GetColorIndex(1, 1));
        Assert.Equal(8, result.GetColorIndex(0, 2));
        Assert.Equal(8, result.GetColorIndex(1, 2));
        Assert.Equal(8, result.GetColorIndex(2, 0));
        Assert.Equal(8, result.GetColorIndex(2, 1));
        Assert.Equal(7, result.GetColorIndex(2, 2));
    }
}
