using Xunit;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetProjectFileTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesGridPaletteDensityAndRegions()
    {
        var grid = new KnotGrid(8, 6);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        var regions = new[]
        {
            new CarpetRegion("ترنج", CarpetRegionKind.Medallion, 2, 1, 4, 4,
                RegionResizePolicy.PreserveAspect),
            new CarpetRegion("حاشیه بالا", CarpetRegionKind.Border, 0, 0, 8, 1,
                RegionResizePolicy.RepeatPattern)
        };
        var source = new CarpetDocument("sample",
            grid,
            new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 150, 100, 128)]),
            new CarpetDensity(31, 29),
            regions,
            new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new("Wool", 2.5, 120, 450000),
                [1] = new("Silk", 1.2, 45, 1800000)
            },
            new[]
            {
                YarnStockLedger.Purchase(0, 500, 450000, DateTimeOffset.Parse("2026-12-22T10:00:00Z"), "Bought wool"),
                YarnStockLedger.Consumption(0, 75, DateTimeOffset.Parse("2026-12-22T11:00:00Z"), "Used wool")
            });
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");

        try
        {
            await CarpetProjectFile.SaveAsync(source, path);
            var loaded = await CarpetProjectFile.LoadAsync(path);
            Assert.Equal(source.Name, loaded.Name);
            Assert.Equal(source.Grid.ToArray(), loaded.Grid.ToArray());
            Assert.Equal(source.Palette.ToArray(), loaded.Palette.ToArray());
            Assert.Equal(31, loaded.Density.Horizontal);
            Assert.Equal(29, loaded.Density.Vertical);
            Assert.Equal(regions, loaded.Regions);
            Assert.Equal(source.YarnProfiles.OrderBy(pair => pair.Key), loaded.YarnProfiles.OrderBy(pair => pair.Key));
            Assert.Equal(450000, loaded.YarnProfiles[0].PricePerKilogram);
            Assert.Equal(1800000, loaded.YarnProfiles[1].PricePerKilogram);
            Assert.Equal(2, loaded.YarnStockMovements.Count);
            Assert.Equal(500, loaded.YarnStockMovements[0].DeltaGrams);
            Assert.Equal(-75, loaded.YarnStockMovements[1].DeltaGrams);
            Assert.Equal(545, YarnStockLedger.GetBalance(120, loaded.YarnStockMovements, 0));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
    [Fact]
    public async Task Load_RejectsCellsThatReferenceMissingPaletteColors()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var invalidProject = new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 1 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        };

        try
        {
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(invalidProject));
            await Assert.ThrowsAsync<InvalidDataException>(() => CarpetProjectFile.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Load_RejectsInvalidDensityValues()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var invalidProject = new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 0d,
            VerticalDensity = 30d
        };

        try
        {
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(invalidProject));
            await Assert.ThrowsAsync<InvalidDataException>(() => CarpetProjectFile.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Load_RejectsBlankProjectName()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = " ",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        });
    }

    [Fact]
    public async Task Load_RejectsEmptyPalette()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = Array.Empty<PaletteColor>(),
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        });
    }

    [Fact]
    public async Task Load_RejectsGridDimensionOverflow()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = int.MaxValue,
            Height = 2,
            Cells = Array.Empty<int>(),
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        });
    }

    [Fact]
    public async Task Load_RejectsGridAboveMaximumKnotCount()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "too-large",
            Width = CarpetProjectFile.MaximumKnotCount + 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        });
    }

    [Fact]
    public async Task Load_PreservesSourceImagePaletteAbove256Colors()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var sourcePalette = Enumerable.Range(0, CarpetPalette.MaximumWeavingColorCount + 1)
            .Select(index => new PaletteColor((byte)(index % 256), (byte)(index / 256), 0))
            .ToArray();
        var project = new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "source-image",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = sourcePalette,
            HorizontalDensity = 30d,
            VerticalDensity = 30d
        };

        try
        {
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(project));
            var loaded = await CarpetProjectFile.LoadAsync(path);

            Assert.Equal(sourcePalette, loaded.Palette.ToArray());
            Assert.Equal(CarpetPalette.MaximumWeavingColorCount + 1, loaded.Palette.Count);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Load_RejectsOversizedFileBeforeDeserialization()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        try
        {
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                stream.SetLength(CarpetProjectFile.MaximumProjectFileBytes + 1);

            await Assert.ThrowsAsync<InvalidDataException>(() => CarpetProjectFile.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Save_CancellationPreservesExistingProjectAndCleansTemporaryFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var original = new CarpetDocument("original", new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(10, 20, 30)]), new CarpetDensity(30, 30));
        var replacement = new CarpetDocument("replacement", new KnotGrid(3, 3),
            new CarpetPalette([new PaletteColor(40, 50, 60)]), new CarpetDensity(32, 32));

        try
        {
            await CarpetProjectFile.SaveAsync(original, path);
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => CarpetProjectFile.SaveAsync(replacement, path, cancellation.Token));

            var loaded = await CarpetProjectFile.LoadAsync(path);
            Assert.Equal("original", loaded.Name);
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!,
                Path.GetFileName(path) + ".tmp-*"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            foreach (var temporaryFile in Directory.GetFiles(Path.GetDirectoryName(path)!,
                         Path.GetFileName(path) + ".tmp-*"))
                File.Delete(temporaryFile);
        }
    }

    [Fact]
    public async Task Save_RejectsGridChangedToInvalidPaletteIndexAndPreservesExistingFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var original = new CarpetDocument("original", new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(10, 20, 30)]), new CarpetDensity(30, 30));
        var invalidGrid = new KnotGrid(2, 2);
        var mutated = new CarpetDocument("mutated", invalidGrid,
            new CarpetPalette([new PaletteColor(40, 50, 60)]), new CarpetDensity(32, 32));
        invalidGrid.SetColorIndex(0, 0, 1);

        try
        {
            await CarpetProjectFile.SaveAsync(original, path);

            await Assert.ThrowsAsync<InvalidDataException>(
                () => CarpetProjectFile.SaveAsync(mutated, path));

            var loaded = await CarpetProjectFile.LoadAsync(path);
            Assert.Equal("original", loaded.Name);
            Assert.Equal(new[] { 0, 0, 0, 0 }, loaded.Grid.ToArray());
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!,
                Path.GetFileName(path) + ".tmp-*"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            foreach (var temporaryFile in Directory.GetFiles(Path.GetDirectoryName(path)!,
                         Path.GetFileName(path) + ".tmp-*"))
                File.Delete(temporaryFile);
        }
    }

    [Fact]
    public async Task Save_ConcurrentWritesUseIndependentTemporaryFiles()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        var first = new CarpetDocument("first", new KnotGrid(16, 16),
            new CarpetPalette([new PaletteColor(10, 20, 30)]), new CarpetDensity(30, 30));
        var second = new CarpetDocument("second", new KnotGrid(24, 24),
            new CarpetPalette([new PaletteColor(40, 50, 60)]), new CarpetDensity(32, 32));

        try
        {
            await Task.WhenAll(
                CarpetProjectFile.SaveAsync(first, path),
                CarpetProjectFile.SaveAsync(second, path));

            var loaded = await CarpetProjectFile.LoadAsync(path);
            Assert.Contains(loaded.Name, new[] { "first", "second" });
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!,
                Path.GetFileName(path) + ".tmp-*"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            foreach (var temporaryFile in Directory.GetFiles(Path.GetDirectoryName(path)!,
                         Path.GetFileName(path) + ".tmp-*"))
                File.Delete(temporaryFile);
        }
    }

    [Fact]
    public async Task Load_RejectsInvalidYarnPackageWeight()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d,
            YarnProfiles = new Dictionary<int, object>
            {
                [0] = new
                {
                    MaterialName = "Wool",
                    GramsPerThousandKnots = 2d,
                    InventoryGrams = 0d,
                    PricePerKilogram = 100d,
                    PackageWeightGrams = -1d
                }
            }
        });
    }

    private static async Task AssertInvalidProject(object project)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");
        try
        {
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(project));
            await Assert.ThrowsAsync<InvalidDataException>(() => CarpetProjectFile.LoadAsync(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task Load_RejectsRegionOutsideGrid()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d,
            Regions = new[]
            {
                new
                {
                    Name = "outside",
                    Kind = CarpetRegionKind.Border,
                    X = 1,
                    Y = 0,
                    Width = 1,
                    Height = 1,
                    ResizePolicy = RegionResizePolicy.RepeatPattern
                }
            }
        });
    }

    [Fact]
    public async Task Load_RejectsInvalidYarnProfile()
    {
        await AssertInvalidProject(new
        {
            SchemaVersion = CarpetProjectFile.CurrentSchemaVersion,
            Name = "invalid",
            Width = 1,
            Height = 1,
            Cells = new[] { 0 },
            Palette = new[] { new PaletteColor(10, 20, 30) },
            HorizontalDensity = 30d,
            VerticalDensity = 30d,
            YarnProfiles = new Dictionary<int, object>
            {
                [0] = new
                {
                    MaterialName = "Wool",
                    GramsPerThousandKnots = -1d,
                    InventoryGrams = 0d,
                    PricePerKilogram = 100d
                }
            }
        });
    }

}
