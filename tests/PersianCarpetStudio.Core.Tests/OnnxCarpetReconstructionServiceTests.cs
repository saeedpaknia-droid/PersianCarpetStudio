using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxCarpetReconstructionServiceTests
{
    [Fact]
    public async Task ReconstructAsync_ThrowsBeforeModelValidationWhenAlreadyCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var source = new CarpetDocument(
            "Source rug",
            new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));

        var service = new OnnxCarpetReconstructionService();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.ReconstructAsync(
                source, "missing.manifest.json", 2, 2, cancellation.Token));
    }

    [Fact]
    public void CreateResult_RetainsOriginalPaletteAndReportsUnusedColors()
    {
        var sourcePalette = new CarpetPalette(
        [
            new PaletteColor(10, 20, 30),
            new PaletteColor(40, 50, 60, 128),
            new PaletteColor(70, 80, 90)
        ]);
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(2, 2),
            sourcePalette,
            new CarpetDensity(7, 8));
        var output = new KnotGrid(3, 1);
        output.SetColorIndex(0, 0, 2);
        output.SetColorIndex(1, 0, 0);
        output.SetColorIndex(2, 0, 2);

        var result = OnnxCarpetReconstructionService.CreateResult(
            source, output, new string('a', 64));

        Assert.Same(sourcePalette, result.Document.Palette);
        Assert.Equal(new[] { 2, 0, 2 }, result.Document.Grid.ToArray());
        Assert.Equal(3, result.Report.OutputKnotCount);
        Assert.Equal(2, result.Report.UsedPaletteColorCount);
        Assert.Equal(new[] { 1 }, result.Report.UnusedPaletteIndices);
        Assert.Equal(2, result.Report.SourceWidth);
        Assert.Equal(3, result.Report.OutputWidth);
        Assert.Equal(new string('A', 64), result.Report.ModelSha256);
        Assert.Equal(0, result.Report.PreservedRegionCount);
        Assert.Empty(result.Report.PreservationNotes);
    }

    [Fact]
    public void CreateResult_PreservesYarnDataAndScalesSemanticRegions()
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(10, 20, 30),
            new PaletteColor(40, 50, 60)
        ]);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 12.5, 125, 30, 50),
            [1] = new("Cotton", 8.0, 75, 20, 25)
        };
        var movement = YarnStockLedger.Purchase(
            paletteIndex: 0,
            grams: 15,
            unitPricePerKilogram: 30,
            occurredAt: DateTimeOffset.Parse("2026-01-02T03:04:05Z"),
            note: "Initial stock",
            supplierName: "Supplier",
            referenceNumber: "INV-001");
        var source = new CarpetDocument(
            "Source rug",
            new KnotGrid(4, 4),
            palette,
            new CarpetDensity(7, 8),
            [new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 1, 1, 2, 2, RegionResizePolicy.PreserveAspect)],
            profiles,
            [movement]);
        var output = new KnotGrid(8, 8);

        var result = OnnxCarpetReconstructionService.CreateResult(
            source, output, new string('c', 64));

        var region = Assert.Single(result.Document.Regions);
        Assert.Equal(2, region.X);
        Assert.Equal(2, region.Y);
        Assert.Equal(4, region.Width);
        Assert.Equal(4, region.Height);
        Assert.Equal(RegionResizePolicy.PreserveAspect, region.ResizePolicy);
        Assert.Equal(2, result.Document.YarnProfiles.Count);
        Assert.Equal(profiles[0], result.Document.YarnProfiles[0]);
        Assert.Equal(profiles[1], result.Document.YarnProfiles[1]);
        Assert.Equal(source.YarnStockMovements.ToArray(), result.Document.YarnStockMovements.ToArray());
        Assert.Equal(1, result.Report.PreservedRegionCount);
        Assert.Equal(2, result.Report.PreservedYarnProfileCount);
        Assert.Equal(1, result.Report.PreservedStockMovementCount);
        Assert.Single(result.Report.PreservationNotes);
    }

    [Fact]
    public void CreateResult_PreservesPhysicalDimensionsByAdjustingIndependentDensities()
    {
        var source = new CarpetDocument(
            "Source rug",
            new KnotGrid(100, 200),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 40));
        var output = new KnotGrid(200, 100);

        var result = OnnxCarpetReconstructionService.CreateResult(
            source, output, new string('d', 64), preservePhysicalSize: true);

        Assert.Equal(60, result.Document.Density.Horizontal);
        Assert.Equal(20, result.Document.Density.Vertical);
    }

    [Fact]
    public void CreateResult_RejectsOutputIndexOutsideOriginalPalette()
    {
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));
        var output = new KnotGrid(1, 1);
        output.SetColorIndex(0, 0, 1);

        Assert.Throws<InvalidDataException>(() =>
            OnnxCarpetReconstructionService.CreateResult(source, output, new string('b', 64)));
    }

    [Fact]
    public void CreateResult_RejectsInvalidModelFingerprint()
    {
        var source = new CarpetDocument(
            "Persian map",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));

        Assert.Throws<ArgumentException>(() =>
            OnnxCarpetReconstructionService.CreateResult(
                source, new KnotGrid(1, 1), "not-a-sha256"));
    }
}
