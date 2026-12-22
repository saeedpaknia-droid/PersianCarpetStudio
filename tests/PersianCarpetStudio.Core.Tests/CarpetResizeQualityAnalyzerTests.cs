using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizeQualityAnalyzerTests
{
    [Fact]
    public void Analyze_IdenticalMapsReportsPerfectAgreementAndNoTransitionDifference()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(1, 1, 1);

        var report = CarpetResizeQualityAnalyzer.Analyze(grid, grid);

        Assert.Equal(100d, report.ExactMatchPercent);
        Assert.Equal(100d, report.BorderExactMatchPercent);
        Assert.Equal(report.ReferenceHorizontalTransitions, report.CandidateHorizontalTransitions);
        Assert.Equal(report.ReferenceVerticalTransitions, report.CandidateVerticalTransitions);
        Assert.Equal(0, report.HorizontalTransitionDifference);
        Assert.Equal(0, report.VerticalTransitionDifference);
    }

    [Fact]
    public void Analyze_ReportsBorderAgreementAndTransitionChanges()
    {
        var reference = new KnotGrid(3, 3);
        reference.SetColorIndex(1, 1, 1);
        var candidate = new KnotGrid(3, 3);

        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);

        Assert.Equal(88.88888888888889, report.ExactMatchPercent, 10);
        Assert.Equal(100d, report.BorderExactMatchPercent);
        Assert.Equal(2, report.ReferenceVerticalTransitions);
        Assert.Equal(0, report.CandidateVerticalTransitions);
        Assert.Equal(2, report.VerticalTransitionDifference);
        Assert.Equal(2, report.ReferenceUsedColors);
        Assert.Equal(1, report.CandidateUsedColors);
    }

    [Fact]
    public void Analyze_UsesRequestedBorderThicknessForNestedFrameQuality()
    {
        var reference = new KnotGrid(7, 7);
        var candidate = new KnotGrid(7, 7);
        reference.SetColorIndex(1, 3, 1);
        candidate.SetColorIndex(1, 3, 0);

        var outerOnly = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);
        var twoKnotBand = CarpetResizeQualityAnalyzer.Analyze(reference, candidate, borderThickness: 2);

        Assert.Equal(100d, outerOnly.BorderExactMatchPercent);
        Assert.True(twoKnotBand.BorderExactMatchPercent < 100d);
    }

    [Fact]
    public void Analyze_RejectsNonPositiveBorderThickness()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetResizeQualityAnalyzer.Analyze(new KnotGrid(2, 2), new KnotGrid(2, 2), 0));
    }

    [Fact]
    public void Analyze_RejectsDifferentDimensions()
    {
        Assert.Throws<ArgumentException>(() =>
            CarpetResizeQualityAnalyzer.Analyze(new KnotGrid(2, 2), new KnotGrid(2, 3)));
    }
}
