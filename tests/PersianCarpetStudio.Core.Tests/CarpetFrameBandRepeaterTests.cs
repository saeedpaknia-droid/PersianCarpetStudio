using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameBandRepeaterTests
{
    [Fact]
    public void Apply_RepeatsOnlySelectedTopAndBottomSides_AndPreservesCornersAndVerticalSides()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 2; y < 22; y++)
        for (var x = 2; x < 30; x++)
        {
            if (y < 4 || y >= 20)
                source.SetColorIndex(x, y, (x % 4) < 2 ? 1 : 2);
            else if (x < 4 || x >= 28)
                source.SetColorIndex(x, y, (y * 7 + y * y) % 2 + 1);
        }

        var baseGrid = CarpetResizer.ResizeNearestNeighbor(
            new CarpetDocument("frame-test", source,
                new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 0, 0), new PaletteColor(0, 255, 0)]),
                new CarpetDensity(30, 30)), 48, 36).Grid;
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "test",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var choices = new[]
        {
            new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
                CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1),
            new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Bottom,
                CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1)
        };

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], choices);

        Assert.Equal(baseGrid.GetColorIndex(2, 2), result.GetColorIndex(2, 2));
        Assert.Equal(baseGrid.GetColorIndex(45, 2), result.GetColorIndex(45, 2));
        Assert.Equal(baseGrid.GetColorIndex(2, 17), result.GetColorIndex(2, 17));
        Assert.Equal(baseGrid.GetColorIndex(45, 17), result.GetColorIndex(45, 17));
        Assert.NotEqual(baseGrid.ToArray(), result.ToArray());
        Assert.Equal(0, source.GetColorIndex(0, 0));
    }

    [Fact]
    public void Apply_LeavesGridUnchangedWhenNoSideIsSelected()
    {
        var source = new KnotGrid(24, 24, 1);
        var baseGrid = new KnotGrid(48, 48, 1);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "test",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2, RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], []);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
        Assert.NotSame(baseGrid, result);
    }

    [Fact]
    public void Apply_DoesNotRepeatSideWithoutDetectorSupport()
    {
        var source = new KnotGrid(24, 24);
        var baseGrid = new KnotGrid(48, 48);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "test",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2, RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var unsupported = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Left,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "not supported", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [unsupported]);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }
}
