using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public class CarpetRegionTests
{
    [Fact]
    public void Constructor_TrimsNameAndStoresKnotBoundsAndPolicy()
    {
        var region = new CarpetRegion("  Center medallion  ", CarpetRegionKind.Medallion,
            10, 20, 30, 40, RegionResizePolicy.PreserveAspect);

        Assert.Equal("Center medallion", region.Name);
        Assert.Equal(10, region.X);
        Assert.Equal(20, region.Y);
        Assert.Equal(40, region.RightExclusive);
        Assert.Equal(60, region.BottomExclusive);
        Assert.Equal(RegionResizePolicy.PreserveAspect, region.ResizePolicy);
    }

    [Fact]
    public void Constructor_RejectsInvalidDimensionsAndEnums()
    {
        Assert.Throws<ArgumentException>(() => new CarpetRegion(" ", CarpetRegionKind.Motif,
            0, 0, 1, 1, RegionResizePolicy.Independent));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CarpetRegion("Border", CarpetRegionKind.Border,
            0, 0, 0, 2, RegionResizePolicy.RepeatPattern));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CarpetRegion("Border", CarpetRegionKind.Border,
            0, 0, 2, 2, (RegionResizePolicy)99));
    }

    [Fact]
    public void ValidateAgainst_RequiresEntireRegionInsideGrid()
    {
        var grid = new KnotGrid(100, 80);
        var valid = new CarpetRegion("Border", CarpetRegionKind.Border, 0, 70, 100, 10,
            RegionResizePolicy.RepeatPattern);
        var invalid = new CarpetRegion("Motif", CarpetRegionKind.Motif, 90, 70, 20, 10,
            RegionResizePolicy.PreserveAspect);

        valid.ValidateAgainst(grid);
        Assert.Throws<ArgumentException>(() => invalid.ValidateAgainst(grid));
    }

    [Fact]
    public void Intersects_DetectsOverlapButNotTouchingEdges()
    {
        var first = new CarpetRegion("A", CarpetRegionKind.Motif, 0, 0, 10, 10,
            RegionResizePolicy.PreserveAspect);
        var overlap = new CarpetRegion("B", CarpetRegionKind.Motif, 9, 9, 5, 5,
            RegionResizePolicy.FitToBounds);
        var adjacent = new CarpetRegion("C", CarpetRegionKind.Border, 10, 0, 3, 10,
            RegionResizePolicy.RepeatPattern);

        Assert.True(first.Intersects(overlap));
        Assert.False(first.Intersects(adjacent));
    }
}
