using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCloneStampTests
{
    [Fact]
    public void Apply_CopiesCircularIndexedAreaAndPreservesOutsideAndSource()
    {
        var grid = new KnotGrid(7, 7, 0);
        for (var y = 0; y < 7; y++)
        for (var x = 0; x < 7; x++)
            grid.SetColorIndex(x, y, x < 3 ? 1 : 2);
        var original = grid.ToArray();

        var result = CarpetCloneStamp.Apply(grid, new CarpetCloneStampOptions(1, 3, 5, 3, 1));

        Assert.Equal(1, result.Grid.GetColorIndex(5, 3));
        Assert.Equal(1, result.Grid.GetColorIndex(5, 2));
        Assert.Equal(1, result.Grid.GetColorIndex(5, 4));
        Assert.Equal(1, result.Grid.GetColorIndex(6, 3));
        Assert.Equal(original, grid.ToArray());
        Assert.Equal(5, result.ChangedKnotCount);
    }

    [Fact]
    public void Apply_ClipsTargetAndCountsSourcePixelsOutsideMap()
    {
        var grid = new KnotGrid(4, 4, 1);
        var result = CarpetCloneStamp.Apply(grid, new CarpetCloneStampOptions(0, 0, 3, 3, 2));
        Assert.InRange(result.ChangedKnotCount, 0, 4);
        Assert.True(result.SkippedSourceKnotCount > 0);
    }

    [Fact]
    public void Apply_RejectsInvalidCentersAndRadius()
    {
        var grid = new KnotGrid(3, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetCloneStamp.Apply(grid, new CarpetCloneStampOptions(-1, 0, 1, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetCloneStamp.Apply(grid, new CarpetCloneStampOptions(0, 0, 1, 1, 0)));
    }
}
