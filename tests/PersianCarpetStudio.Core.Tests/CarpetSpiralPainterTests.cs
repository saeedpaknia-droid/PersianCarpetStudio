using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSpiralPainterTests
{
    [Fact]
    public void Draw_CreatesSpiralAndPreservesSourceGrid()
    {
        var source = new KnotGrid(21, 21, 0);

        var result = CarpetSpiralPainter.Draw(source, 10, 10, 2, 0, 8, 1, 2);

        Assert.Contains(1, result.ToArray());
        Assert.Equal(0, source.GetColorIndex(10, 10));
        Assert.Equal(1, result.GetColorIndex(10, 10));
    }

    [Fact]
    public void Draw_WithNonZeroStartRadiusDoesNotPaintAnUnrequestedCenterLeadIn()
    {
        var source = new KnotGrid(21, 21, 0);

        var result = CarpetSpiralPainter.Draw(source, 10, 10, 1, 3, 8, 1, 2);

        Assert.Equal(0, result.GetColorIndex(10, 10));
        Assert.Equal(1, result.GetColorIndex(13, 10));
    }

    [Fact]
    public void Draw_AppliesBrushRadiusAndCombinedSymmetry()
    {
        var source = new KnotGrid(21, 21, 0);

        var thin = CarpetSpiralPainter.Draw(source, 10, 10, 1.5, 0, 8, 1, 2);
        var thick = CarpetSpiralPainter.Draw(source, 10, 10, 1.5, 0, 8, 1, 2,
            brushRadius: 1,
            symmetryAxes: CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal);

        Assert.True(thick.ToArray().Count(value => value == 1) > thin.ToArray().Count(value => value == 1));
        for (var y = 0; y < 21; y++)
        for (var x = 0; x < 21; x++)
        {
            Assert.Equal(thick.GetColorIndex(20 - x, y), thick.GetColorIndex(x, y));
            Assert.Equal(thick.GetColorIndex(x, 20 - y), thick.GetColorIndex(x, y));
        }
    }

    [Fact]
    public void Draw_RejectsInvalidParametersAndUnsafeRadius()
    {
        var source = new KnotGrid(11, 9);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSpiralPainter.Draw(source, 5, 4, double.NaN, 0, 3, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSpiralPainter.Draw(source, 5, 4, 1, 0, 5, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSpiralPainter.Draw(source, 5, 4, 1, 0, 3, 2, 2));
        Assert.Throws<ArgumentException>(() =>
            CarpetSpiralPainter.Draw(source, 5, 4, 1, 0, 3, 1, 2,
                symmetryAxes: CarpetSymmetryAxes.MainDiagonal));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSpiralPainter.Draw(source, 5, 4, 1, 0, 3, 1, 2,
                symmetryAxes: (CarpetSymmetryAxes)32));
    }
}
