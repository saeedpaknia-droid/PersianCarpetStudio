using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCrossPlantingHistogramTests
{
    [Fact]
    public void Analyze_AggregatesKnotUsageAcrossFramesAndSortsByConsumption()
    {
        var report = new CarpetCrossPlantingReport(2, 4,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 2,
            [
                new CarpetCrossPlantingColorUsage(0, 6),
                new CarpetCrossPlantingColorUsage(1, 2)
            ], true),
            new CarpetCrossPlantingFrameUsage(2, 2, 4,
            [
                new CarpetCrossPlantingColorUsage(0, 2),
                new CarpetCrossPlantingColorUsage(2, 10)
            ], true)
        ]);

        var histogram = CarpetCrossPlantingColorHistogram.Analyze(report);

        Assert.Equal(20, histogram.TotalKnots);
        Assert.Equal(new[] { 2, 0, 1 }, histogram.Colors.Select(item => item.PaletteIndex));
        Assert.Equal(10, histogram.Colors[0].TotalKnots);
        Assert.Equal(1, histogram.Colors[0].FrameCount);
        Assert.Equal(0.5, histogram.Colors[0].PercentageOfCarpet, 10);
        Assert.Equal(10, histogram.Colors[0].AverageKnotsPerFrame, 10);
        Assert.Equal(0.4, histogram.Colors[1].PercentageOfCarpet, 10);
        Assert.Equal(1, histogram.Colors[2].FrameCount);
    }

    [Fact]
    public void Analyze_EmptyReportReturnsZeroTotalAndNoColors()
    {
        var report = new CarpetCrossPlantingReport(10, 8, []);

        var histogram = CarpetCrossPlantingColorHistogram.Analyze(report);

        Assert.Equal(0, histogram.TotalKnots);
        Assert.Empty(histogram.Colors);
    }

    [Fact]
    public void Analyze_RejectsNegativeKnotCounts()
    {
        var report = new CarpetCrossPlantingReport(2, 4,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 2,
                [new CarpetCrossPlantingColorUsage(0, -1)], true)
        ]);

        Assert.Throws<ArgumentException>(() => CarpetCrossPlantingColorHistogram.Analyze(report));
    }
}
