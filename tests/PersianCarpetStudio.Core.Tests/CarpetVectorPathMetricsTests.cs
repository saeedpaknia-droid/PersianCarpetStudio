using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetVectorPathMetricsTests
{
    [Fact]
    public void Analyze_ConvertsAnisotropicKnotLengthsAndAreasToMillimeters()
    {
        var outline = new CarpetVectorPath(2, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0), new CarpetVectorPoint(2, 0),
            new CarpetVectorPoint(2, 3), new CarpetVectorPoint(0, 3),
            new CarpetVectorPoint(0, 0)
        ]);
        var density = new CarpetDensity(35, 70);

        var result = CarpetVectorPathMetrics.Analyze([outline], density);

        var metric = Assert.Single(result.Paths);
        Assert.Equal(10, metric.LengthKnots, 6);
        Assert.Equal(14, metric.LengthMillimeters, 6);
        Assert.Equal(12, metric.SignedAreaSquareMillimeters, 6);
        Assert.Equal(12, result.TotalClosedAreaSquareMillimeters, 6);
        Assert.Equal(1, result.ClosedPathCount);
        Assert.Equal(0, result.OpenPathCount);
        Assert.Equal(2, metric.MaximumX);
        Assert.Equal(3, metric.MaximumY);
    }

    [Fact]
    public void Analyze_ReportsOpenAndClosedPathsAndAggregatePhysicalLength()
    {
        var open = new CarpetVectorPath(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(0, 0), new CarpetVectorPoint(1, 0)]);
        var closed = new CarpetVectorPath(1, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0), new CarpetVectorPoint(1, 0),
            new CarpetVectorPoint(1, 1), new CarpetVectorPoint(0, 0)
        ]);

        var result = CarpetVectorPathMetrics.Analyze([open, closed], new CarpetDensity(70, 70));

        Assert.Equal(2, result.Paths.Count);
        Assert.Equal(1, result.OpenPathCount);
        Assert.Equal(1, result.ClosedPathCount);
        Assert.Equal(2 + Math.Sqrt(2), result.TotalLengthMillimeters, 6);
    }

    [Fact]
    public void Analyze_RejectsNullArguments()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CarpetVectorPathMetrics.Analyze(null!, new CarpetDensity(35, 35)));
        Assert.Throws<ArgumentNullException>(() =>
            CarpetVectorPathMetrics.Analyze([], null!));
    }
}
