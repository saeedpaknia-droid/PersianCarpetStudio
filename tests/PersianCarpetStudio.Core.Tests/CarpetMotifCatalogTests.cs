using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMotifCatalogTests
{
    [Fact]
    public void Scan_IndexesMotifsAndSearchesNamesWithoutCaseSensitivity()
    {
        var folder = CreateFolder();
        try
        {
            WriteMotif(folder, "گل و ترنج", 3, 2);
            WriteMotif(folder, "حاشیه", 4, 1);
            File.WriteAllText(Path.Combine(folder, "ignore.json"), "{}");

            var all = CarpetMotifCatalog.Scan(folder);
            var filtered = CarpetMotifCatalog.Scan(folder, "ترنج");

            Assert.Equal(2, all.Items.Count);
            Assert.Empty(all.Issues);
            Assert.Single(filtered.Items);
            Assert.Equal("گل و ترنج", filtered.Items[0].Name);
            Assert.Equal(3, filtered.Items[0].Width);
            Assert.Equal(2, filtered.Items[0].Height);
            Assert.Equal(64, filtered.Items[0].ContentSha256.Length);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Scan_ReportsMalformedMotifFilesWithoutLosingValidEntries()
    {
        var folder = CreateFolder();
        try
        {
            WriteMotif(folder, "معتبر", 2, 2);
            File.WriteAllText(Path.Combine(folder, "خراب.pcmotif.json"), "{");

            var result = CarpetMotifCatalog.Scan(folder);

            Assert.Single(result.Items);
            Assert.Single(result.Issues);
            Assert.Contains("خراب", result.Issues[0].FilePath);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Load_RestoresIndexedMotifFromCatalogItem()
    {
        var folder = CreateFolder();
        try
        {
            var path = WriteMotif(folder, "نمونه", 2, 3);
            var item = Assert.Single(CarpetMotifCatalog.Scan(folder).Items);

            var loaded = CarpetMotifCatalog.Load(item);

            Assert.Equal("نمونه", loaded.Name);
            Assert.Equal(2, loaded.Grid.Width);
            Assert.Equal(3, loaded.Grid.Height);
            Assert.Equal(path, item.FilePath);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Load_RejectsContentChangedAfterScanEvenWhenMetadataIsUnchanged()
    {
        var folder = CreateFolder();
        try
        {
            var path = WriteMotif(folder, "نمونه", 2, 3);
            var item = Assert.Single(CarpetMotifCatalog.Scan(folder).Items);
            var changedPalette = new CarpetPalette([new PaletteColor(11, 20, 30), new PaletteColor(200, 190, 180)]);
            File.WriteAllText(path, CarpetMotifLibraryFile.Serialize("نمونه", new KnotGrid(2, 3), changedPalette));

            var error = Assert.Throws<InvalidDataException>(() => CarpetMotifCatalog.Load(item));

            Assert.Contains("contents changed", error.Message);
            Assert.Equal(path, item.FilePath);
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void Scan_RejectsMissingFolder()
    {
        Assert.Throws<DirectoryNotFoundException>(() =>
            CarpetMotifCatalog.Scan(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }

    private static string CreateFolder()
    {
        var path = Path.Combine(Path.GetTempPath(), "CarpetMotifCatalog-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string WriteMotif(string folder, string name, int width, int height)
    {
        var palette = new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 190, 180)]);
        var grid = new KnotGrid(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            grid.SetColorIndex(x, y, (x + y + 1) % 2);
        var path = Path.Combine(folder, name + ".pcmotif.json");
        File.WriteAllText(path, CarpetMotifLibraryFile.Serialize(name, grid, palette));
        return Path.GetFullPath(path);
    }
}
