using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCurvePainterTests
{
    [Fact]
    public void DrawCubicBezier_PaintsEndpointsAndCurveInterior()
    {
        var source = new KnotGrid(21, 21);
        var result = CarpetCurvePainter.DrawCubicBezier(source, (2, 2), (2, 18), (18, 18), (18, 2), 1, 2);

        Assert.Equal(1, result.GetColorIndex(2, 2));
        Assert.Equal(1, result.GetColorIndex(18, 2));
        Assert.Contains(result.ToArray(), color => color == 1);
        Assert.Equal(0, source.GetColorIndex(2, 2));
    }

    [Fact]
    public void DrawCubicBezier_AppliesSymmetryToCurve()
    {
        var result = CarpetCurvePainter.DrawCubicBezier(new KnotGrid(21, 21),
            (2, 5), (5, 2), (8, 2), (10, 5), 1, 2, CarpetSymmetryAxes.Vertical);

        for (var y = 0; y < result.Height; y++)
        for (var x = 0; x < result.Width; x++)
            Assert.Equal(result.GetColorIndex(x, y), result.GetColorIndex(result.Width - 1 - x, y));
    }

    [Fact]
    public void DrawCubicBezier_RejectsControlPointsOutsideMap()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetCurvePainter.DrawCubicBezier(
            new KnotGrid(10, 10), (1, 1), (-1, 2), (5, 5), (8, 8), 1, 2));
    }
}
