using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSymmetryPainterTests
{
    [Fact]
    public void ApplyStroke_MirrorsAcrossVerticalAndHorizontalAxes()
    {
        var source = new KnotGrid(7, 7);
        var result = CarpetSymmetryPainter.ApplyStroke(source, [(1, 2)], 3, 4,
            CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal);

        Assert.Equal(3, result.GetColorIndex(1, 2));
        Assert.Equal(3, result.GetColorIndex(5, 2));
        Assert.Equal(3, result.GetColorIndex(1, 4));
        Assert.Equal(3, result.GetColorIndex(5, 4));
        Assert.Equal(0, source.GetColorIndex(1, 2));
    }

    [Fact]
    public void ApplyStroke_SupportsBothDiagonalAxesOnSquareMaps()
    {
        var result = CarpetSymmetryPainter.ApplyStroke(new KnotGrid(5, 5), [(1, 2)], 2, 3,
            CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal);

        Assert.Equal(2, result.GetColorIndex(1, 2));
        Assert.Equal(2, result.GetColorIndex(2, 1));
        Assert.Equal(2, result.GetColorIndex(2, 3));
        Assert.Equal(2, result.GetColorIndex(3, 2));
    }

    [Fact]
    public void ApplyStroke_RejectsDiagonalSymmetryOnNonSquareMap()
    {
        Assert.Throws<ArgumentException>(() => CarpetSymmetryPainter.ApplyStroke(
            new KnotGrid(8, 6), [(1, 1)], 1, 2, CarpetSymmetryAxes.MainDiagonal));
    }

    [Fact]
    public void ApplyStroke_RejectsOutOfBoundsPointsAndInvalidPaletteIndex()
    {
        var grid = new KnotGrid(4, 4);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSymmetryPainter.ApplyStroke(grid, [(4, 1)], 1, 2, CarpetSymmetryAxes.None));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSymmetryPainter.ApplyStroke(grid, [(1, 1)], 2, 2, CarpetSymmetryAxes.None));
    }
}
