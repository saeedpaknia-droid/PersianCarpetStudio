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

        var originalSource = source.ToArray();
        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], choices);

        Assert.Equal(baseGrid.GetColorIndex(3, 3), result.GetColorIndex(3, 3));
        Assert.Equal(baseGrid.GetColorIndex(44, 3), result.GetColorIndex(44, 3));
        Assert.Equal(baseGrid.GetColorIndex(3, 32), result.GetColorIndex(3, 32));
        Assert.Equal(baseGrid.GetColorIndex(44, 32), result.GetColorIndex(44, 32));
        Assert.Equal(baseGrid.GetColorIndex(4, 15), result.GetColorIndex(4, 15));
        Assert.Equal(baseGrid.GetColorIndex(43, 15), result.GetColorIndex(43, 15));
        Assert.Contains(Enumerable.Range(6, 36), x =>
            Enumerable.Range(4, 2).Any(y =>
                baseGrid.GetColorIndex(x, y) != result.GetColorIndex(x, y)));
        Assert.Contains(Enumerable.Range(6, 36), x =>
            Enumerable.Range(30, 2).Any(y =>
                baseGrid.GetColorIndex(x, y) != result.GetColorIndex(x, y)));
        Assert.False(baseGrid.ToArray().SequenceEqual(result.ToArray()));
        Assert.Equal(originalSource, source.ToArray());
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
    [Fact]
    public void Apply_RejectsLowConfidenceAndMismatchedLayerSelections()
    {
        var source = new KnotGrid(32, 24, 1);
        var baseGrid = new KnotGrid(48, 36, 1);
        var lowConfidence = new CarpetFrameBandSuggestion(2, 2, 0.9, "test",
            LayerIndex: 2, RepeatPeriodKnots: 4, RepeatConfidence: 0.71,
            RepeatSideCount: 2, RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var wrongLayer = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [lowConfidence], [wrongLayer]);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }

    [Fact]
    public void Apply_RejectsPeriodLongerThanAvailableSourceSide()
    {
        var source = new KnotGrid(12, 12, 1);
        var baseGrid = new KnotGrid(24, 24, 1);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "test",
            LayerIndex: 1, RepeatPeriodKnots: 30, RepeatConfidence: 0.9,
            RepeatSideCount: 2, RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
            CarpetFrameSideResizeMode.RepeatPattern, 30, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [selection]);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }


    [Fact]
    public void Apply_RepeatsAllFourSidesUsingTheirOwnSourceAxes()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y) % 7 + 1);

        var baseGrid = new KnotGrid(48, 36, 20);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "four-side test",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 4,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom |
                         CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right);
        var selections = new[]
        {
            CarpetFrameBandRepeatSides.Top, CarpetFrameBandRepeatSides.Bottom,
            CarpetFrameBandRepeatSides.Left, CarpetFrameBandRepeatSides.Right
        }.Select(side => new CarpetFrameSideResizeRecommendation(side,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        // Top and bottom use horizontal source sequences; left and right use vertical ones.
        Assert.Equal(source.GetColorIndex(4, 2), result.GetColorIndex(6, 3));
        Assert.Equal(source.GetColorIndex(4, 20), result.GetColorIndex(6, 30));
        Assert.Equal(source.GetColorIndex(2, 4), result.GetColorIndex(3, 6));
        Assert.Equal(source.GetColorIndex(28, 4), result.GetColorIndex(42, 6));
        Assert.False(baseGrid.ToArray().SequenceEqual(result.ToArray()));
    }


    [Fact]
    public void Apply_SkipsFrameLayersThatCollapseAtTinyTargetSize()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y) % 3 + 1);
        var baseGrid = new KnotGrid(4, 4, 9);
        var bands = new[]
        {
            new CarpetFrameBandSuggestion(4, 1, 0.9, "outer", LayerIndex: 1,
                RepeatPeriodKnots: 4, RepeatConfidence: 0.9, RepeatSideCount: 2,
                RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom)
        };
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, bands, [selection]);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }

    [Fact]
    public void Apply_SkipsBothLayersWhenScaledFrameBandsOverlap()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y) % 5 + 1);
        var baseGrid = new KnotGrid(12, 12, 9);
        var bands = new[]
        {
            new CarpetFrameBandSuggestion(2, 3, 0.9, "outer", LayerIndex: 1,
                RepeatPeriodKnots: 4, RepeatConfidence: 0.9, RepeatSideCount: 2,
                RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom),
            new CarpetFrameBandSuggestion(4, 3, 0.9, "inner", LayerIndex: 2,
                RepeatPeriodKnots: 4, RepeatConfidence: 0.9, RepeatSideCount: 2,
                RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom)
        };
        var selections = bands.Select(band => new CarpetFrameSideResizeRecommendation(
            CarpetFrameBandRepeatSides.Top, CarpetFrameSideResizeMode.RepeatPattern, 4, "test", band.LayerIndex)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, bands, selections);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }

    [Fact]
    public void Apply_RepeatsSeparatedNestedFrameBandsIndependently()
    {
        var source = new KnotGrid(64, 64);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x % 4) + 1);

        var baseGrid = new KnotGrid(128, 128, 9);
        var bands = new[]
        {
            new CarpetFrameBandSuggestion(4, 2, 0.9, "outer", LayerIndex: 1,
                RepeatPeriodKnots: 4, RepeatConfidence: 0.9, RepeatSideCount: 2,
                RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom),
            new CarpetFrameBandSuggestion(12, 3, 0.9, "inner", LayerIndex: 2,
                RepeatPeriodKnots: 4, RepeatConfidence: 0.9, RepeatSideCount: 2,
                RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom)
        };
        var selections = bands.Select(band => new CarpetFrameSideResizeRecommendation(
            CarpetFrameBandRepeatSides.Top, CarpetFrameSideResizeMode.RepeatPattern, 4,
            "nested repeat", band.LayerIndex)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, bands, selections);

        Assert.Contains(Enumerable.Range(12, 104), x =>
            Enumerable.Range(8, 4).Any(y => baseGrid.GetColorIndex(x, y) != result.GetColorIndex(x, y)));
        Assert.Contains(Enumerable.Range(30, 68), x =>
            Enumerable.Range(24, 6).Any(y => baseGrid.GetColorIndex(x, y) != result.GetColorIndex(x, y)));
    }

    [Fact]
    public void Apply_DoesNotRepeatFrameMotifWhenTargetSidesShrink()
    {
        var source = new KnotGrid(80, 60);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x * 3 + y * 5) % 11 + 1);

        var baseGrid = new KnotGrid(40, 40, 9);
        var band = new CarpetFrameBandSuggestion(4, 3, 0.9, "shrink test",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 4,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Left);
        var selections = new[]
        {
            new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
                CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1),
            new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Left,
                CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1)
        };

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        Assert.Equal(baseGrid.ToArray(), result.ToArray());
    }


    [Fact]
    public void Apply_PreservesAllFourCornerPatchesWhenAllSidesRepeat()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x * 3 + y * 5) % 11 + 1);

        var baseGrid = new KnotGrid(48, 36, 20);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "corner preservation",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 4,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom |
                         CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right);
        var selections = new[]
        {
            CarpetFrameBandRepeatSides.Top, CarpetFrameBandRepeatSides.Bottom,
            CarpetFrameBandRepeatSides.Left, CarpetFrameBandRepeatSides.Right
        }.Select(side => new CarpetFrameSideResizeRecommendation(side,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        // Each 3x3 corner patch belongs to the ordinary resize and is never overwritten
        // by either adjacent side-repeat operation.
        AssertCornerUnchanged(baseGrid, result, 3, 3, 3);
        AssertCornerUnchanged(baseGrid, result, 42, 3, 3);
        AssertCornerUnchanged(baseGrid, result, 3, 30, 3);
        AssertCornerUnchanged(baseGrid, result, 42, 30, 3);
        Assert.NotEqual(baseGrid.GetColorIndex(12, 4), result.GetColorIndex(12, 4));
        Assert.NotEqual(baseGrid.GetColorIndex(4, 12), result.GetColorIndex(4, 12));
    }

    [Fact]
    public void Apply_PreservesSharedCornerWhenOnlyAdjacentSidesRepeat()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y * 2) % 9 + 1);

        var baseGrid = new KnotGrid(48, 36, 20);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "adjacent corner",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Left);
        var selections = new[]
        {
            CarpetFrameBandRepeatSides.Top, CarpetFrameBandRepeatSides.Left
        }.Select(side => new CarpetFrameSideResizeRecommendation(side,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        AssertCornerUnchanged(baseGrid, result, 3, 3, 3);
        Assert.NotEqual(baseGrid.GetColorIndex(12, 4), result.GetColorIndex(12, 4));
        Assert.NotEqual(baseGrid.GetColorIndex(4, 12), result.GetColorIndex(4, 12));
        Assert.Equal(baseGrid.GetColorIndex(43, 4), result.GetColorIndex(43, 4));
        Assert.Equal(baseGrid.GetColorIndex(4, 31), result.GetColorIndex(4, 31));
    }

    [Fact]
    public void Apply_AlignsRepeatedTopMotifPhaseToBothAdjacentCornerPatches()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 2; y < 4; y++)
        for (var x = 4; x < 28; x++)
            source.SetColorIndex(x, y, x % 4 + 1);

        var baseGrid = new KnotGrid(48, 36, 9);
        // The resized corner pixels indicate that phase 2 is the best join:
        // the first repeated knot uses source x=6 and the final one uses source x=5.
        // This fixture makes both joins agree with the same cyclic phase.
        for (var y = 3; y < 6; y++)
        {
            baseGrid.SetColorIndex(5, y, source.GetColorIndex(6, 2));
            baseGrid.SetColorIndex(42, y, source.GetColorIndex(5, 2));
        }

        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "phase seam",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Top,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [selection]);

        Assert.Equal(baseGrid.GetColorIndex(5, 4), result.GetColorIndex(6, 4));
        Assert.Equal(baseGrid.GetColorIndex(42, 4), result.GetColorIndex(41, 4));
        Assert.Equal(baseGrid.GetColorIndex(5, 4), result.GetColorIndex(5, 4));
        Assert.Equal(baseGrid.GetColorIndex(42, 4), result.GetColorIndex(42, 4));
    }

    [Fact]
    public void Apply_AlignsRepeatedLeftMotifPhaseToBothAdjacentCornerPatches()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 4; y < 20; y++)
        for (var x = 2; x < 4; x++)
            source.SetColorIndex(x, y, y % 4 + 1);

        var baseGrid = new KnotGrid(48, 36, 9);
        // Phase 2 joins the first repeated row to source row 6 and the last
        // repeated row to source row 5; both adjacent corner edges agree.
        for (var x = 3; x < 6; x++)
        {
            baseGrid.SetColorIndex(x, 5, source.GetColorIndex(x == 5 ? 3 : 2, 6));
            baseGrid.SetColorIndex(x, 30, source.GetColorIndex(x == 5 ? 3 : 2, 5));
        }

        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "left phase seam",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right);
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Left,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [selection]);

        Assert.Equal(baseGrid.GetColorIndex(4, 5), result.GetColorIndex(4, 6));
        Assert.Equal(baseGrid.GetColorIndex(4, 30), result.GetColorIndex(4, 29));
        Assert.Equal(baseGrid.GetColorIndex(4, 5), result.GetColorIndex(4, 5));
        Assert.Equal(baseGrid.GetColorIndex(4, 30), result.GetColorIndex(4, 30));
    }

    [Fact]
    public void Apply_AlignsRepeatedRightMotifPhaseToBothAdjacentCornerPatches()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 4; y < 20; y++)
        for (var x = 28; x < 30; x++)
            source.SetColorIndex(x, y, y % 4 + 1);

        var baseGrid = new KnotGrid(48, 36, 9);
        // Phase 2 joins the first repeated row to source row 6 and the last
        // repeated row to source row 5; both adjacent corner edges agree.
        for (var x = 42; x < 45; x++)
        {
            baseGrid.SetColorIndex(x, 5, source.GetColorIndex(x == 44 ? 29 : 28, 6));
            baseGrid.SetColorIndex(x, 30, source.GetColorIndex(x == 44 ? 29 : 28, 5));
        }

        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "right phase seam",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right);
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Right,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [selection]);

        Assert.Equal(baseGrid.GetColorIndex(42, 5), result.GetColorIndex(42, 6));
        Assert.Equal(baseGrid.GetColorIndex(42, 30), result.GetColorIndex(42, 29));
        Assert.Equal(baseGrid.GetColorIndex(42, 5), result.GetColorIndex(42, 5));
        Assert.Equal(baseGrid.GetColorIndex(42, 30), result.GetColorIndex(42, 30));
    }


    [Fact]
    public void Apply_AlignsRepeatedBottomMotifPhaseToBothAdjacentCornerPatches()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 20; y < 22; y++)
        for (var x = 4; x < 28; x++)
            source.SetColorIndex(x, y, x % 4 + 1);

        var baseGrid = new KnotGrid(48, 36, 9);
        // The bottom repeat band occupies target rows 30..32. Phase 2
        // selects source x=6 at the left seam and source x=5 at the right seam.
        for (var y = 30; y < 33; y++)
        {
            var sourceY = 20 + (y - 30) * 2 / 3;
            baseGrid.SetColorIndex(5, y, source.GetColorIndex(6, sourceY));
            baseGrid.SetColorIndex(42, y, source.GetColorIndex(5, sourceY));
        }

        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "bottom phase seam",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var selection = new CarpetFrameSideResizeRecommendation(CarpetFrameBandRepeatSides.Bottom,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "test", 1);

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], [selection]);

        Assert.Equal(baseGrid.GetColorIndex(5, 30), result.GetColorIndex(6, 30));
        Assert.Equal(baseGrid.GetColorIndex(42, 30), result.GetColorIndex(41, 30));
        Assert.Equal(baseGrid.GetColorIndex(5, 32), result.GetColorIndex(6, 32));
        Assert.Equal(baseGrid.GetColorIndex(42, 32), result.GetColorIndex(41, 32));
        Assert.Equal(baseGrid.GetColorIndex(5, 30), result.GetColorIndex(5, 30));
        Assert.Equal(baseGrid.GetColorIndex(42, 32), result.GetColorIndex(42, 32));
    }

    private static void AssertCornerUnchanged(KnotGrid expected, KnotGrid actual,
        int x0, int y0, int size)
    {
        for (var y = y0; y < y0 + size; y++)
        for (var x = x0; x < x0 + size; x++)
            Assert.Equal(expected.GetColorIndex(x, y), actual.GetColorIndex(x, y));
    }



    [Fact]
    public void Apply_RepeatsHorizontalBandsOnWideShallowTargetsWithoutTouchingVerticalSides()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y * 2) % 7 + 1);

        var baseGrid = new KnotGrid(96, 24, 20);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "wide shallow",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);
        var selections = new[]
        {
            CarpetFrameBandRepeatSides.Top, CarpetFrameBandRepeatSides.Bottom
        }.Select(side => new CarpetFrameSideResizeRecommendation(side,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "wide shallow", 1)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        Assert.Contains(Enumerable.Range(12, 72), x =>
            Enumerable.Range(2, 2).Any(y => result.GetColorIndex(x, y) != baseGrid.GetColorIndex(x, y)));
        Assert.Contains(Enumerable.Range(12, 72), x =>
            Enumerable.Range(20, 2).Any(y => result.GetColorIndex(x, y) != baseGrid.GetColorIndex(x, y)));
        for (var y = 6; y < 18; y++)
        {
            Assert.Equal(baseGrid.GetColorIndex(2, y), result.GetColorIndex(2, y));
            Assert.Equal(baseGrid.GetColorIndex(93, y), result.GetColorIndex(93, y));
        }
        AssertCornerUnchanged(baseGrid, result, 6, 0, 6);
        AssertCornerUnchanged(baseGrid, result, 84, 0, 6);
    }

    [Fact]
    public void Apply_RepeatsVerticalBandsOnTallNarrowTargetsWithoutTouchingHorizontalSides()
    {
        var source = new KnotGrid(32, 24);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x * 2 + y) % 7 + 1);

        var baseGrid = new KnotGrid(32, 72, 20);
        var band = new CarpetFrameBandSuggestion(2, 2, 0.9, "tall narrow",
            LayerIndex: 1, RepeatPeriodKnots: 4, RepeatConfidence: 0.9,
            RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Left | CarpetFrameBandRepeatSides.Right);
        var selections = new[]
        {
            CarpetFrameBandRepeatSides.Left, CarpetFrameBandRepeatSides.Right
        }.Select(side => new CarpetFrameSideResizeRecommendation(side,
            CarpetFrameSideResizeMode.RepeatPattern, 4, "tall narrow", 1)).ToArray();

        var result = CarpetFrameBandRepeater.Apply(source, baseGrid, [band], selections);

        Assert.Contains(Enumerable.Range(12, 48), y =>
            Enumerable.Range(2, 2).Any(x => result.GetColorIndex(x, y) != baseGrid.GetColorIndex(x, y)));
        Assert.Contains(Enumerable.Range(12, 42), y =>
            Enumerable.Range(28, 2).Any(x => result.GetColorIndex(x, y) != baseGrid.GetColorIndex(x, y)));
        for (var x = 6; x < 26; x++)
        {
            Assert.Equal(baseGrid.GetColorIndex(x, 2), result.GetColorIndex(x, 2));
            Assert.Equal(baseGrid.GetColorIndex(x, 69), result.GetColorIndex(x, 69));
        }
        AssertCornerUnchanged(baseGrid, result, 0, 6, 6);
        AssertCornerUnchanged(baseGrid, result, 0, 60, 6);
    }

}
