using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSkeletonizerTests
{
    [Fact]
    public void Create_ThinsSolidRectangleAndProducesCenterlinePath()
    {
        var grid = new KnotGrid(9, 3);
        for (var y = 0; y < 3; y++)
        for (var x = 0; x < 9; x++)
            grid.SetColorIndex(x, y, 1);
        var original = grid.ToArray();

        var result = CarpetSkeletonizer.Create(grid, foregroundPaletteIndex: 1);

        Assert.InRange(result.SkeletonPixelCount, 1, 26);
        Assert.NotEmpty(result.CenterlinePaths);
        Assert.All(result.CenterlinePaths,
            path => Assert.Equal(CarpetVectorPathKind.Centerline, path.Kind));
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Create_RejectsIdenticalForegroundAndBackgroundIndices()
    {
        Assert.Throws<ArgumentException>(() =>
            CarpetSkeletonizer.Create(new KnotGrid(3, 3), 0, 0));
    }
}
