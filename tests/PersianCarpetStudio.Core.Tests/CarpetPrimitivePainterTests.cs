using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPrimitivePainterTests
{
    [Fact]
    public void DrawLine_PaintsBothEndpointsAndRasterizedPathWithoutChangingSource()
    {
        var source = new KnotGrid(8, 8);
        var result = CarpetPrimitivePainter.DrawLine(source, 1, 1, 6, 4, 2, 3);

        Assert.Equal(2, result.GetColorIndex(1, 1));
        Assert.Equal(2, result.GetColorIndex(6, 4));
        Assert.Contains(result.ToArray(), value => value == 2);
        Assert.Equal(0, source.GetColorIndex(1, 1));
    }

    [Fact]
    public void DrawRectangle_UsesNormalizedCornersAndCanFillInterior()
    {
        var source = new KnotGrid(8, 7);
        var outline = CarpetPrimitivePainter.DrawRectangle(source, 5, 4, 2, 1, 1, 2);
        var filled = CarpetPrimitivePainter.DrawRectangle(source, 5, 4, 2, 1, 1, 2, filled: true);

        Assert.Equal(1, outline.GetColorIndex(2, 1));
        Assert.Equal(1, outline.GetColorIndex(5, 4));
        Assert.Equal(0, outline.GetColorIndex(3, 2));
        Assert.Equal(1, filled.GetColorIndex(3, 2));
        Assert.Equal(0, source.GetColorIndex(3, 2));
    }

    [Fact]
    public void DrawEllipse_CreatesClosedOutlineAndFilledInterior()
    {
        var source = new KnotGrid(11, 9);
        var outline = CarpetPrimitivePainter.DrawEllipse(source, 1, 1, 9, 7, 1, 2);
        var filled = CarpetPrimitivePainter.DrawEllipse(source, 1, 1, 9, 7, 1, 2, filled: true);

        Assert.Equal(1, outline.GetColorIndex(5, 1));
        Assert.Equal(1, outline.GetColorIndex(5, 7));
        Assert.Equal(0, outline.GetColorIndex(5, 4));
        Assert.Equal(1, filled.GetColorIndex(5, 4));
        Assert.Equal(0, source.GetColorIndex(5, 4));
    }

    [Fact]
    public void DrawEllipse_WithSingleAxisDegeneracyDrawsLine()
    {
        var result = CarpetPrimitivePainter.DrawEllipse(new KnotGrid(7, 7),
            3, 1, 3, 5, 1, 2);

        for (var y = 1; y <= 5; y++)
            Assert.Equal(1, result.GetColorIndex(3, y));
    }

    [Fact]
    public void DrawRectangle_AppliesRequestedSymmetry()
    {
        var result = CarpetPrimitivePainter.DrawRectangle(new KnotGrid(11, 11),
            1, 2, 3, 4, 1, 2, symmetry: CarpetSymmetryAxes.Vertical);

        for (var y = 0; y < result.Height; y++)
        for (var x = 0; x < result.Width; x++)
            Assert.Equal(result.GetColorIndex(x, y), result.GetColorIndex(10 - x, y));
    }

    [Fact]
    public void DrawLine_RejectsOutOfBoundsAndInvalidPaletteIndex()
    {
        var source = new KnotGrid(5, 5);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrimitivePainter.DrawLine(source, 0, 0, 5, 4, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPrimitivePainter.DrawLine(source, 0, 0, 4, 4, 2, 2));
    }
}
