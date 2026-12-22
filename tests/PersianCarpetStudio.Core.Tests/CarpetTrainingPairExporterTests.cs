using System.Text.Json;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetTrainingPairExporterTests
{
    [Fact]
    public async Task ExportAsync_PreservesExactKnotIndicesPaletteAndRegionMetadata()
    {
        var palette = new CarpetPalette([
            new PaletteColor(12, 34, 56),
            new PaletteColor(210, 160, 90, 200)
        ]);
        var sourceGrid = new KnotGrid(2, 2);
        sourceGrid.SetColorIndex(1, 0, 1);
        sourceGrid.SetColorIndex(0, 1, 1);
        var targetGrid = new KnotGrid(3, 2);
        targetGrid.SetColorIndex(1, 0, 1);
        targetGrid.SetColorIndex(2, 0, 1);
        targetGrid.SetColorIndex(0, 1, 1);
        var source = new CarpetDocument("sample", sourceGrid, palette,
            new CarpetDensity(30, 30),
            [new CarpetRegion("medallion", CarpetRegionKind.Medallion, 0, 0, 2, 2,
                RegionResizePolicy.PreserveAspect)]);
        var target = new CarpetDocument("sample-target", targetGrid, palette,
            new CarpetDensity(45, 30));
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".training.json");

        try
        {
            await CarpetTrainingPairExporter.ExportAsync(source, target, path);
            using var json = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var root = json.RootElement;
            Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
            Assert.Equal("paired-knot-map-reconstruction", root.GetProperty("task").GetString());
            Assert.Equal("sample", root.GetProperty("projectName").GetString());

            var sourceData = root.GetProperty("source");
            Assert.Equal(2, sourceData.GetProperty("width").GetInt32());
            Assert.Equal(2, sourceData.GetProperty("height").GetInt32());
            Assert.Equal(new[] { 0, 1, 1, 0 },
                sourceData.GetProperty("paletteIndices").EnumerateArray().Select(value => value.GetInt32()));
            Assert.Equal(2, sourceData.GetProperty("palette").GetArrayLength());
            Assert.Equal(12, sourceData.GetProperty("palette")[0].GetProperty("red").GetInt32());
            Assert.Equal(200, sourceData.GetProperty("palette")[1].GetProperty("alpha").GetInt32());
            Assert.Equal("medallion",
                sourceData.GetProperty("regions")[0].GetProperty("kind").GetString());

            var targetData = root.GetProperty("target");
            Assert.Equal(3, targetData.GetProperty("width").GetInt32());
            Assert.Equal(new[] { 0, 1, 1, 1, 0, 0 },
                targetData.GetProperty("paletteIndices").EnumerateArray().Select(value => value.GetInt32()));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task ExportAsync_RejectsDifferentPaletteOrderOrColors()
    {
        var source = CreateDocument("source", [new PaletteColor(1, 2, 3), new PaletteColor(4, 5, 6)]);
        var target = CreateDocument("target", [new PaletteColor(4, 5, 6), new PaletteColor(1, 2, 3)]);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".training.json");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CarpetTrainingPairExporter.ExportAsync(source, target, path));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task ExportAsync_RejectsBlankPath()
    {
        var document = CreateDocument("sample", [new PaletteColor(1, 2, 3)]);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CarpetTrainingPairExporter.ExportAsync(document, document, " "));
    }

    private static CarpetDocument CreateDocument(string name, PaletteColor[] colors) =>
        new(name, new KnotGrid(1, 1), new CarpetPalette(colors), new CarpetDensity(30, 30));
}
