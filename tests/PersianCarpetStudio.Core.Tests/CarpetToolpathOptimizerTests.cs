using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetToolpathOptimizerTests
{
    [Fact]
    public void Optimize_ReducesUntuftedTravelForScatteredOpenPaths()
    {
        var paths = new[]
        {
            OpenPath(20, 21),
            OpenPath(1, 2),
            OpenPath(10, 11)
        };

        var result = CarpetToolpathOptimizer.Optimize(paths, new CarpetDensity(30, 30));

        Assert.True(result.OrderingApplied);
        Assert.True(result.AfterTravelLengthMm < result.BeforeTravelLengthMm);
        Assert.True(result.AfterProductionTimeSeconds < result.BeforeProductionTimeSeconds);
        Assert.True(result.OptimizationPercentage > 0);
        Assert.Equal(3, result.Paths.Count);
    }

    [Fact]
    public void Optimize_ReversesOpenPathWhenItsEndIsCloserToMachineStart()
    {
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(2, 0), new CarpetVectorPoint(1, 0)]);

        var result = CarpetToolpathOptimizer.Optimize([path], new CarpetDensity(35, 35));

        Assert.Equal(new CarpetVectorPoint(1, 0), result.Paths[0].Points[0]);
        Assert.Equal(new CarpetVectorPoint(2, 0), result.Paths[0].Points[^1]);
    }

    [Fact]
    public void Optimize_RotatesClosedPathWithoutChangingItsWinding()
    {
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(10, 0), new CarpetVectorPoint(11, 0),
            new CarpetVectorPoint(11, 1), new CarpetVectorPoint(10, 1),
            new CarpetVectorPoint(10, 0)
        ]);
        var originalArea = path.SignedArea;

        var result = CarpetToolpathOptimizer.Optimize([path], new CarpetDensity(35, 35));

        Assert.Equal(originalArea, result.Paths[0].SignedArea);
        Assert.Equal(result.Paths[0].Points[0], result.Paths[0].Points[^1]);
        Assert.Equal(new CarpetVectorPoint(10, 0), result.Paths[0].Points[0]);
    }

    [Fact]
    public void Optimize_ThreeOptNeverWorsensTheMeasuredRoute()
    {
        var paths = new[]
        {
            OpenPath(20, 21),
            OpenPath(1, 2),
            OpenPath(18, 19),
            OpenPath(3, 4),
            OpenPath(10, 11),
            OpenPath(8, 9)
        };

        var result = CarpetToolpathOptimizer.Optimize(paths, new CarpetDensity(30, 30),
            new CarpetToolpathOptimizationOptions
            {
                TwoOptPasses = 1,
                ThreeOptPasses = 1,
                ThreeOptPathLimit = 12
            });

        Assert.Equal(paths.Length, result.Paths.Count);
        Assert.True(result.AfterProductionTimeSeconds <= result.BeforeProductionTimeSeconds + 1e-9);
        Assert.True(result.AfterTravelLengthMm <= result.BeforeTravelLengthMm + 1e-9);
        Assert.True(result.OptimizationPercentage >= 0);
    }

    [Fact]
    public void Optimize_OrOptRelocatesPathChainsWhenGreedyAndTwoOptAreDisabled()
    {
        var paths = new[]
        {
            OpenPath(20, 21),
            OpenPath(1, 2),
            OpenPath(10, 11),
            OpenPath(3, 4)
        };

        var result = CarpetToolpathOptimizer.Optimize(paths, new CarpetDensity(30, 30),
            new CarpetToolpathOptimizationOptions
            {
                MaximumGreedyPathCount = 1,
                TwoOptPasses = 0,
                ThreeOptPasses = 0,
                OrOptPasses = 2,
                OrOptPathLimit = 8
            });

        Assert.True(result.OrOptApplied);
        Assert.True(result.AfterTravelLengthMm < result.BeforeTravelLengthMm);
        Assert.True(result.AfterProductionTimeSeconds < result.BeforeProductionTimeSeconds);
        Assert.Equal(paths.Length, result.Paths.Count);
        Assert.Equal(
            paths.Select(path => path.Points.Min(point => point.X)).Order(),
            result.Paths.Select(path => path.Points.Min(point => point.X)).Order());
    }

    [Fact]
    public void Optimize_OrOptCanBeDisabled()
    {
        var paths = new[] { OpenPath(20, 21), OpenPath(1, 2), OpenPath(10, 11) };

        var result = CarpetToolpathOptimizer.Optimize(paths, new CarpetDensity(30, 30),
            new CarpetToolpathOptimizationOptions
            {
                MaximumGreedyPathCount = 1,
                TwoOptPasses = 0,
                ThreeOptPasses = 0,
                OrOptPasses = 0
            });

        Assert.False(result.OrOptApplied);
        Assert.False(result.OrderingApplied);
    }

    [Fact]
    public void Optimize_RejectsInvalidMachineSpeeds()
    {
        var path = OpenPath(1, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetToolpathOptimizer.Optimize([path], new CarpetDensity(30, 30),
                new CarpetToolpathOptimizationOptions { TravelSpeedMmPerSecond = 0 }));
    }

    private static CarpetVectorPath OpenPath(double firstX, double lastX) =>
        new(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(firstX, 0), new CarpetVectorPoint(lastX, 0)]);
}
