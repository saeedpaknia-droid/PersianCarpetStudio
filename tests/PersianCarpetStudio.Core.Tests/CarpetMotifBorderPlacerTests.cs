using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMotifBorderPlacerTests
{
    private static KnotGrid Motif()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 2);
        grid.SetColorIndex(0, 1, 3);
        grid.SetColorIndex(1, 1, 4);
        return grid;
    }

    [Fact]
    public void Apply_TilesMotifAcrossTopAndBottomAndPreservesInterior()
    {
        var source = new KnotGrid(6, 6);
        var result = CarpetMotifBorderPlacer.Apply(source, Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.Top | CarpetMotifBorderSides.Bottom));

        Assert.Equal(new[] { 1, 2, 1, 2, 1, 2 }, Enumerable.Range(0, 6).Select(x => result.GetColorIndex(x, 0)));
        Assert.Equal(new[] { 3, 4, 3, 4, 3, 4 }, Enumerable.Range(0, 6).Select(x => result.GetColorIndex(x, 1)));
        Assert.Equal(new[] { 3, 4, 3, 4, 3, 4 }, Enumerable.Range(0, 6).Select(x => result.GetColorIndex(x, 4)));
        Assert.Equal(new[] { 1, 2, 1, 2, 1, 2 }, Enumerable.Range(0, 6).Select(x => result.GetColorIndex(x, 5)));
        Assert.Equal(0, result.GetColorIndex(3, 3));
        Assert.Equal(0, source.GetColorIndex(0, 0));
    }

    [Fact]
    public void Apply_RotatesMotifOnLeftAndRightAndKeepsTopBottomCorners()
    {
        var source = new KnotGrid(6, 6);
        var result = CarpetMotifBorderPlacer.Apply(source, Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.All));

        Assert.Equal(2, result.GetColorIndex(0, 2));
        Assert.Equal(1, result.GetColorIndex(1, 2));
        Assert.Equal(4, result.GetColorIndex(4, 2));
        Assert.Equal(3, result.GetColorIndex(5, 2));
        Assert.Equal(1, result.GetColorIndex(0, 0));
        Assert.Equal(2, result.GetColorIndex(5, 0));
        Assert.Equal(0, result.GetColorIndex(2, 2));
    }

    [Fact]
    public void Apply_OffsetAndMirrorAlternateRepeatsChangeHorizontalPhase()
    {
        var source = new KnotGrid(8, 5);
        var result = CarpetMotifBorderPlacer.Apply(source, Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.Top, OffsetKnots: 1,
                MirrorAlternateRepeats: true));

        Assert.Equal(new[] { 2, 1, 1, 2, 1, 1, 2, 2 },
            Enumerable.Range(0, 8).Select(x => result.GetColorIndex(x, 0)));
    }

    [Fact]
    public void Apply_RejectsInvalidSidesPaletteIndicesAndOversizedBorder()
    {
        var source = new KnotGrid(3, 2);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMotifBorderPlacer.Apply(source, Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.None)));
        Assert.Throws<ArgumentException>(() => CarpetMotifBorderPlacer.Apply(source, new KnotGrid(2, 2, 5), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.Top)));
        Assert.Throws<ArgumentException>(() => CarpetMotifBorderPlacer.Apply(source, Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.Top)));
        Assert.Throws<ArgumentException>(() => CarpetMotifBorderPlacer.Apply(new KnotGrid(4, 6), Motif(), 5,
            new CarpetMotifBorderOptions(CarpetMotifBorderSides.Left | CarpetMotifBorderSides.Right)));
    }
}
