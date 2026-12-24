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
        Assert.Equal(0, report.HorizontalTransitionDifference);
        Assert.Equal(0, report.VerticalTransitionDifference);
        Assert.Equal(report.ReferenceHorizontalSeamContinuityPercent, report.CandidateHorizontalSeamContinuityPercent);
        Assert.Equal(report.ReferenceVerticalSeamContinuityPercent, report.CandidateVerticalSeamContinuityPercent);
    }

    [Fact]
    public void Analyze_ReportsBorderAgreementAndTransitionChanges()
    {
        var reference = new KnotGrid(3, 3);
        reference.SetColorIndex(1, 1, 1);
        var report = CarpetResizeQualityAnalyzer.Analyze(reference, new KnotGrid(3, 3));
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
        var outer = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);
        var inner = CarpetResizeQualityAnalyzer.Analyze(reference, candidate, 2);
        Assert.Equal(100d, outer.BorderExactMatchPercent);
        Assert.True(inner.BorderExactMatchPercent < 100d);
    }

    [Fact]
    public void Analyze_DetectsBrokenHorizontalMotifBoundaryContinuity()
    {
        var reference = new KnotGrid(3, 3);
        var candidate = new KnotGrid(3, 3);
        for (var y = 0; y < 3; y++) { reference.SetColorIndex(1, y, 1); candidate.SetColorIndex(1, y, 1); }
        candidate.SetColorIndex(1, 1, 0);
        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);
        Assert.Equal(100d, report.ReferenceHorizontalSeamContinuityPercent);
        Assert.True(report.CandidateHorizontalSeamContinuityPercent < 100d);
    }

    [Fact]
    public void Analyze_DetectsBrokenVerticalMotifBoundaryContinuity()
    {
        var reference = new KnotGrid(3, 3);
        var candidate = new KnotGrid(3, 3);
        for (var x = 0; x < 3; x++) { reference.SetColorIndex(x, 1, 1); candidate.SetColorIndex(x, 1, 1); }
        candidate.SetColorIndex(1, 1, 0);
        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);
        Assert.Equal(100d, report.ReferenceVerticalSeamContinuityPercent);
        Assert.True(report.CandidateVerticalSeamContinuityPercent < 100d);
    }

    [Fact]
    public void Analyze_ReportsIndependentMetricsForMedallionBorderAndField()
    {
        var reference = new KnotGrid(10, 10);
        var candidate = new KnotGrid(10, 10);
        var regions = new[]
        {
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 3, 3, 4, 4, RegionResizePolicy.PreserveAspect),
            new CarpetRegion("Border", CarpetRegionKind.Border, 0, 0, 10, 2, RegionResizePolicy.RepeatAlongLongAxis),
            new CarpetRegion("Field", CarpetRegionKind.Field, 2, 2, 6, 6, RegionResizePolicy.FitToBounds)
        };
        candidate.SetColorIndex(4, 4, 1);
        candidate.SetColorIndex(1, 0, 1);
        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate, 1, regions);
        Assert.Equal(3, report.RegionMetrics.Count);
        Assert.Equal(93.75d, report.RegionMetrics.Single(x => x.Name == "Medallion").ExactMatchPercent);
        Assert.Equal(95d, report.RegionMetrics.Single(x => x.Name == "Border").ExactMatchPercent);
        Assert.Equal(97.22222222222223, report.RegionMetrics.Single(x => x.Name == "Field").ExactMatchPercent, 10);
    }

    [Fact]
    public void Analyze_RejectsRegionOutsideGrid()
    {
        var region = new CarpetRegion("bad", CarpetRegionKind.Field, 1, 1, 4, 4, RegionResizePolicy.FitToBounds);
        Assert.Throws<ArgumentException>(() => CarpetResizeQualityAnalyzer.Analyze(
            new KnotGrid(3, 3), new KnotGrid(3, 3), 1, [region]));
    }

    [Fact]
    public void Analyze_RejectsNonPositiveBorderThickness()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetResizeQualityAnalyzer.Analyze(new KnotGrid(2, 2), new KnotGrid(2, 2), 0));
    }

    [Fact]
    public void Analyze_RejectsDifferentDimensions()
    {
        Assert.Throws<ArgumentException>(() => CarpetResizeQualityAnalyzer.Analyze(new KnotGrid(2, 2), new KnotGrid(2, 3)));
    }

    [Fact]
    public void Analyze_ReportsTransitionDifferencesForEachSemanticRegion()
    {
        var reference = new KnotGrid(4, 3);
        var candidate = new KnotGrid(4, 3);
        // Reference contains a vertical split in the medallion and a horizontal split in the field.
        for (var y = 0; y < 2; y++)
        {
            reference.SetColorIndex(2, y, 1);
            candidate.SetColorIndex(2, y, 1);
        }
        reference.SetColorIndex(1, 2, 1);
        reference.SetColorIndex(3, 2, 1);
        // Candidate loses the horizontal transition in the field.
        var regions = new[]
        {
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 4, 2,
                RegionResizePolicy.PreserveAspect),
            new CarpetRegion("Field", CarpetRegionKind.Field, 0, 2, 4, 1,
                RegionResizePolicy.FitToBounds)
        };

        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate, 1, regions);

        var medallion = report.RegionMetrics.Single(x => x.Name == "Medallion");
        var field = report.RegionMetrics.Single(x => x.Name == "Field");
        Assert.Equal(0, medallion.HorizontalTransitionDifference);
        Assert.Equal(0, medallion.VerticalTransitionDifference);
        Assert.Equal(3, field.HorizontalTransitionDifference);
        Assert.Equal(0, field.VerticalTransitionDifference);
    }


    [Fact]
    public void Analyze_CountsSparseHighPaletteIndicesWithoutHashSetPerColor()
    {
        var reference = new KnotGrid(3, 1);
        reference.SetColorIndex(0, 0, 30_000_000);
        reference.SetColorIndex(1, 0, 20_000_000);
        reference.SetColorIndex(2, 0, 30_000_000);
        var candidate = new KnotGrid(3, 1);
        candidate.SetColorIndex(0, 0, 30_000_000);
        candidate.SetColorIndex(1, 0, 0);
        candidate.SetColorIndex(2, 0, 30_000_000);

        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);

        Assert.Equal(2, report.ReferenceUsedColors);
        Assert.Equal(2, report.CandidateUsedColors);
    }

    [Fact]
    public void Analyze_UsesSparseFallbackForIndicesOutsideProjectPaletteRange()
    {
        var reference = new KnotGrid(2, 1);
        reference.SetColorIndex(0, 0, int.MaxValue);
        reference.SetColorIndex(1, 0, 7);
        var candidate = new KnotGrid(2, 1);
        candidate.SetColorIndex(0, 0, int.MaxValue);
        candidate.SetColorIndex(1, 0, 0);

        var report = CarpetResizeQualityAnalyzer.Analyze(reference, candidate);

        Assert.Equal(2, report.ReferenceUsedColors);
        Assert.Equal(2, report.CandidateUsedColors);
    }
}
