using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMotifCornerPlacerTests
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
    public void Apply_PlacesAllCornersAndPreservesInteriorAndSource()
    {
        var source = new KnotGrid(6, 6);
        var result = CarpetMotifCornerPlacer.Apply(source, Motif(), 5,
            new CarpetMotifCornerOptions(CarpetMotifCorners.All));

        Assert.Equal(1, result.GetColorIndex(0, 0));
        Assert.Equal(2, result.GetColorIndex(5, 0));
        Assert.Equal(3, result.GetColorIndex(0, 5));
        Assert.Equal(4, result.GetColorIndex(5, 5));
        Assert.Equal(0, result.GetColorIndex(2, 2));
        Assert.Equal(0, source.GetColorIndex(0, 0));
    }

    [Fact]
    public void Apply_RotatesAndMirrorsWithoutResampling()
    {
        var result = CarpetMotifCornerPlacer.Apply(new KnotGrid(6, 6), Motif(), 5,
            new CarpetMotifCornerOptions(CarpetMotifCorners.TopLeft,
                RotationQuarterTurns: 1));
        Assert.Equal(3, result.GetColorIndex(0, 0));
        Assert.Equal(1, result.GetColorIndex(1, 0));
        Assert.Equal(4, result.GetColorIndex(0, 1));
        Assert.Equal(2, result.GetColorIndex(1, 1));

        var mirrored = CarpetMotifCornerPlacer.Apply(new KnotGrid(6, 6), Motif(), 5,
            new CarpetMotifCornerOptions(CarpetMotifCorners.TopRight, MirrorHorizontal: true));
        Assert.Equal(1, mirrored.GetColorIndex(5, 0));
        Assert.Equal(2, mirrored.GetColorIndex(4, 0));
    }

    [Fact]
    public void Apply_RejectsInvalidPaletteRotationAndOverlappingCorners()
    {
        Assert.Throws<ArgumentException>(() => CarpetMotifCornerPlacer.Apply(new KnotGrid(6, 6),
            new KnotGrid(2, 2, 5), 5, new CarpetMotifCornerOptions(CarpetMotifCorners.TopLeft)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMotifCornerPlacer.Apply(new KnotGrid(6, 6),
            Motif(), 5, new CarpetMotifCornerOptions(CarpetMotifCorners.TopLeft, RotationQuarterTurns: 4)));
        Assert.Throws<ArgumentException>(() => CarpetMotifCornerPlacer.Apply(new KnotGrid(3, 6),
            Motif(), 5, new CarpetMotifCornerOptions(CarpetMotifCorners.TopLeft | CarpetMotifCorners.TopRight)));
    }
}
