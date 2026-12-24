using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetGridComparerTests
{
    [Fact]
    public void Compare_IdenticalMapsReportsOneHundredPercent()
    {
        var reference = new KnotGrid(3, 2);
        reference.SetColorIndex(0, 0, 0);
        reference.SetColorIndex(1, 0, 1);
        reference.SetColorIndex(2, 0, 2);
        reference.SetColorIndex(0, 1, 2);
        reference.SetColorIndex(1, 1, 1);
        reference.SetColorIndex(2, 1, 0);

        var report = CarpetGridComparer.Compare(reference, reference);

        Assert.Equal(6, report.ComparedKnots);
        Assert.Equal(0, report.MismatchedKnots);
        Assert.Equal(100d, report.ExactMatchPercent);
        Assert.Empty(report.MissingColorIndices);
    }

    [Fact]
    public void Compare_ReportsMismatchRateAndMissingColors()
    {
        var reference = new KnotGrid(2, 2);
        reference.SetColorIndex(0, 0, 0);
        reference.SetColorIndex(1, 0, 1);
        reference.SetColorIndex(0, 1, 2);
        reference.SetColorIndex(1, 1, 1);
        var candidate = new KnotGrid(2, 2);
        candidate.SetColorIndex(0, 0, 0);
        candidate.SetColorIndex(1, 0, 1);
        candidate.SetColorIndex(0, 1, 1);
        candidate.SetColorIndex(1, 1, 1);

        var report = CarpetGridComparer.Compare(reference, candidate);

        Assert.Equal(4, report.ComparedKnots);
        Assert.Equal(1, report.MismatchedKnots);
        Assert.Equal(75d, report.ExactMatchPercent);
        Assert.Equal(new[] { 2 }, report.MissingColorIndices);
        Assert.Equal(3, report.ReferenceColorCount);
        Assert.Equal(2, report.CandidateColorCount);
    }

    [Fact]
    public void Compare_RejectsDifferentDimensions()
    {
        Assert.Throws<ArgumentException>(() =>
            CarpetGridComparer.Compare(new KnotGrid(2, 2), new KnotGrid(3, 2)));
    }

    [Fact]
    public void Compare_HandlesSparseHighPaletteIndicesWithCompactUsageStorage()
    {
        var reference = new KnotGrid(3, 1);
        reference.SetColorIndex(0, 0, 30_000_000);
        reference.SetColorIndex(1, 0, 20_000_000);
        reference.SetColorIndex(2, 0, 30_000_000);
        var candidate = new KnotGrid(3, 1);
        candidate.SetColorIndex(0, 0, 30_000_000);
        candidate.SetColorIndex(1, 0, 0);
        candidate.SetColorIndex(2, 0, 30_000_000);

        var report = CarpetGridComparer.Compare(reference, candidate);

        Assert.Equal(2, report.ReferenceColorCount);
        Assert.Equal(2, report.CandidateColorCount);
        Assert.Equal(new[] { 20_000_000 }, report.MissingColorIndices);
        Assert.Equal(1, report.MismatchedKnots);
    }

    [Fact]
    public void Compare_UsesSparseFallbackForIndicesOutsideProjectPaletteRange()
    {
        var reference = new KnotGrid(2, 1);
        reference.SetColorIndex(0, 0, int.MaxValue);
        reference.SetColorIndex(1, 0, 7);
        var candidate = new KnotGrid(2, 1);
        candidate.SetColorIndex(0, 0, int.MaxValue);
        candidate.SetColorIndex(1, 0, 0);

        var report = CarpetGridComparer.Compare(reference, candidate);

        Assert.Equal(2, report.ReferenceColorCount);
        Assert.Equal(2, report.CandidateColorCount);
        Assert.Equal(new[] { 7 }, report.MissingColorIndices);
        Assert.Equal(1, report.MismatchedKnots);
    }

    [Fact]
    public void Compare_BoundsMissingColorDetailsButRetainsExactOmittedCount()
    {
        const int colorCount = 5_000;
        var reference = new KnotGrid(colorCount, 1);
        for (var index = 0; index < colorCount; index++)
            reference.SetColorIndex(index, 0, index);
        var candidate = new KnotGrid(colorCount, 1);

        var report = CarpetGridComparer.Compare(reference, candidate);

        Assert.Equal(colorCount, report.ReferenceColorCount);
        Assert.Equal(1, report.CandidateColorCount);
        Assert.Equal(4_999, report.MissingColorIndices.Count + report.OmittedMissingColorCount);
        Assert.Equal(4_096, report.MissingColorIndices.Count);
        Assert.Equal(903, report.OmittedMissingColorCount);
    }
}
