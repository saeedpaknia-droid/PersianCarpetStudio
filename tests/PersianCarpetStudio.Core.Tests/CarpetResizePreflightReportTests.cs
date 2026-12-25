using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizePreflightReportTests
{
    [Fact]
    public void Analyze_ReportsExactLostPaletteCountWhenDisplayedIndexListIsBounded()
    {
        const int paletteSize = 5_000;
        var palette = new CarpetPalette(Enumerable.Range(0, paletteSize)
            .Select(index => new PaletteColor(
                (byte)(index & 0xFF),
                (byte)((index >> 8) & 0xFF),
                (byte)((index >> 16) & 0xFF))));

        var sourceGrid = new KnotGrid(paletteSize, 1);
        for (var index = 0; index < paletteSize; index++)
            sourceGrid.SetColorIndex(index, 0, index);

        var candidateGrid = new KnotGrid(1, 1);
        var source = new CarpetDocument(
            "Source", sourceGrid, palette, new CarpetDensity(7, 7));
        var candidate = new CarpetDocument(
            "Candidate", candidateGrid, palette, new CarpetDensity(7, 7));

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.Equal(paletteSize - 1, report.LostPaletteColorCount);
        Assert.Equal(4_096, report.LostPaletteIndices.Count);
        Assert.Equal(paletteSize - 1 - 4_096, report.OmittedLostPaletteColorCount);
        Assert.True(report.HasWarnings);
        Assert.Equal(paletteSize, report.SourceUsedColors);
        Assert.Equal(1, report.TargetUsedColors);
    }

    [Fact]
    public void Analyze_RejectsDocumentsWithDifferentPaletteSizes()
    {
        var source = new CarpetDocument(
            "Source",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));
        var candidate = new CarpetDocument(
            "Candidate",
            new KnotGrid(1, 1),
            new CarpetPalette([
                new PaletteColor(0, 0, 0),
                new PaletteColor(255, 255, 255)
            ]),
            new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            CarpetResizePreflightReport.Analyze(source, candidate));
    }

    [Fact]
    public void Analyze_WarnsWhenSourceRegionIsMissingFromCandidate()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        var source = new CarpetDocument("Source", new KnotGrid(4, 4), palette,
            new CarpetDensity(7, 7),
            [new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 1, 1, 2, 2,
                RegionResizePolicy.PreserveAspect)]);
        var candidate = new CarpetDocument("Candidate", new KnotGrid(8, 8), palette,
            new CarpetDensity(14, 14));

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        var risk = Assert.Single(report.RegionRisks);
        Assert.True(risk.IsAtRisk);
        Assert.True(risk.IsMissingInCandidate);
        Assert.False(risk.IsNewInCandidate);
        Assert.Contains("missing", risk.Reason);
        Assert.True(report.HasWarnings);
    }

    [Fact]
    public void Analyze_WarnsWhenCandidateIntroducesOrChangesRegionIdentity()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        var source = new CarpetDocument("Source", new KnotGrid(4, 4), palette,
            new CarpetDensity(7, 7),
            [new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 1, 1, 2, 2,
                RegionResizePolicy.PreserveAspect)]);
        var candidate = new CarpetDocument("Candidate", new KnotGrid(8, 8), palette,
            new CarpetDensity(14, 14),
            [
                new CarpetRegion("Corner motif", CarpetRegionKind.Corner, 1, 1, 4, 4,
                    RegionResizePolicy.PreserveAspect),
                new CarpetRegion("New border", CarpetRegionKind.Border, 0, 0, 8, 1,
                    RegionResizePolicy.RepeatAlongLongAxis)
            ]);

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.Equal(2, report.RegionRisks.Count);
        Assert.True(report.RegionRisks[0].IsAtRisk);
        Assert.False(report.RegionRisks[0].IsMissingInCandidate);
        Assert.False(report.RegionRisks[0].IsNewInCandidate);
        Assert.Contains("identity", report.RegionRisks[0].Reason);
        Assert.True(report.RegionRisks[1].IsAtRisk);
        Assert.True(report.RegionRisks[1].IsNewInCandidate);
        Assert.True(report.HasWarnings);
    }

    [Fact]
    public void Analyze_MatchesRegionsBySemanticIdentityWhenCandidateOrderChanges()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        var source = new CarpetDocument("Source", new KnotGrid(8, 8), palette,
            new CarpetDensity(7, 7),
            [
                new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 2, 2, 4, 4,
                    RegionResizePolicy.PreserveAspect),
                new CarpetRegion("Border", CarpetRegionKind.Border, 0, 0, 8, 1,
                    RegionResizePolicy.RepeatAlongLongAxis)
            ]);
        var candidate = new CarpetDocument("Candidate", new KnotGrid(16, 16), palette,
            new CarpetDensity(14, 14),
            [
                new CarpetRegion("Border", CarpetRegionKind.Border, 0, 0, 16, 2,
                    RegionResizePolicy.RepeatAlongLongAxis),
                new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 4, 4, 8, 8,
                    RegionResizePolicy.PreserveAspect)
            ]);

        var report = CarpetResizePreflightReport.Analyze(source, candidate);

        Assert.Equal(2, report.RegionRisks.Count);
        Assert.All(report.RegionRisks, risk => Assert.False(risk.IsAtRisk));
        Assert.All(report.RegionRisks, risk => Assert.False(risk.IsMissingInCandidate));
        Assert.All(report.RegionRisks, risk => Assert.False(risk.IsNewInCandidate));
    }
}
