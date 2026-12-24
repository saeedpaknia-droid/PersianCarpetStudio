using System.Text.Json;
using System.Text.Json.Serialization;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Versioned JSON persistence for lossless carpet projects.</summary>
public static class CarpetProjectFile
{
    public const int CurrentSchemaVersion = 4;
    public const int MaximumKnotCount = CarpetGridLimits.MaximumKnotCount;
    public const int MaximumPaletteEntries = MaximumKnotCount;
    public const long MaximumProjectFileBytes = 512L * 1024 * 1024;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict
    };

    public static async Task SaveAsync(CarpetDocument document, string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var cellCount = (long)document.Grid.Width * document.Grid.Height;
        if (cellCount > MaximumKnotCount)
            throw new InvalidDataException($"The project exceeds the {MaximumKnotCount:N0}-knot project limit.");
        if (document.Palette.Count > MaximumPaletteEntries)
            throw new InvalidDataException($"A project cannot contain more than {MaximumPaletteEntries:N0} palette entries.");

        var cells = document.Grid.ToArray();
        var palette = document.Palette.ToArray();
        if (cells.Any(index => index < 0 || index >= palette.Length))
            throw new InvalidDataException("The carpet grid contains a knot that references an invalid palette index.");

        var data = new ProjectData(
            CurrentSchemaVersion,
            document.Name,
            document.Grid.Width,
            document.Grid.Height,
            cells,
            palette,
            document.Density.Horizontal,
            document.Density.Vertical,
            document.Regions.ToArray(),
            document.YarnProfiles.ToDictionary(pair => pair.Key, pair => pair.Value),
            document.YarnStockMovements.ToArray());

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = fullPath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536,
                    FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, data, Options, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
                if (stream.Length > MaximumProjectFileBytes)
                    throw new InvalidDataException($"A project file cannot exceed {MaximumProjectFileBytes / (1024 * 1024)} MiB.");
            }
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, fullPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    public static async Task<CarpetDocument> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await using var stream = new FileStream(Path.GetFullPath(path), FileMode.Open, FileAccess.Read, FileShare.Read, 65536, true);
        if (stream.Length > MaximumProjectFileBytes)
            throw new InvalidDataException($"A project file cannot exceed {MaximumProjectFileBytes / (1024 * 1024)} MiB.");

        var data = await JsonSerializer.DeserializeAsync<ProjectData>(stream, Options, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException("The project file is empty or invalid.");
        if (data.SchemaVersion is < 1 or > CurrentSchemaVersion)
            throw new InvalidDataException($"Unsupported project schema version: {data.SchemaVersion}.");
        if (string.IsNullOrWhiteSpace(data.Name) ||
            data.Width <= 0 || data.Height <= 0 ||
            data.Cells is null || data.Palette is null || data.Palette.Length == 0)
            throw new InvalidDataException("The project file is missing required name, grid, or palette data.");
        if (data.Palette.Length > MaximumPaletteEntries)
            throw new InvalidDataException($"The project contains more than {MaximumPaletteEntries:N0} palette entries.");

        var expectedCellCount = (long)data.Width * data.Height;
        if (expectedCellCount > MaximumKnotCount)
            throw new InvalidDataException($"The project exceeds the {MaximumKnotCount:N0}-knot project limit.");
        if (data.Cells.LongLength != expectedCellCount)
            throw new InvalidDataException("The knot data length does not match the grid dimensions.");
        if (data.Cells.Any(index => index < 0 || index >= data.Palette.Length))
            throw new InvalidDataException("The project contains a knot that references an invalid palette index.");
        if (!double.IsFinite(data.HorizontalDensity) || data.HorizontalDensity <= 0 ||
            !double.IsFinite(data.VerticalDensity) || data.VerticalDensity <= 0)
            throw new InvalidDataException("The project contains invalid knot-density values.");

        var validationGrid = new KnotGrid(data.Width, data.Height);
        if (data.Regions is not null)
        {
            foreach (var region in data.Regions)
            {
                if (region is null)
                    throw new InvalidDataException("The project contains a null carpet region.");
                try
                {
                    region.ValidateAgainst(validationGrid);
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidDataException("The project contains a carpet region outside the knot grid.", exception);
                }
            }
        }

        if (data.YarnProfiles is not null)
        {
            foreach (var pair in data.YarnProfiles)
            {
                var profile = pair.Value;
                if (pair.Key < 0 || pair.Key >= data.Palette.Length || profile is null ||
                    string.IsNullOrWhiteSpace(profile.MaterialName) ||
                    !double.IsFinite(profile.GramsPerThousandKnots) || profile.GramsPerThousandKnots <= 0 ||
                    !double.IsFinite(profile.InventoryGrams) || profile.InventoryGrams < 0 ||
                    !double.IsFinite(profile.PricePerKilogram) || profile.PricePerKilogram < 0 ||
                    !double.IsFinite(profile.PackageWeightGrams) || profile.PackageWeightGrams < 0)
                    throw new InvalidDataException($"The project contains an invalid yarn profile for palette index {pair.Key}.");
            }
        }

        if (data.YarnStockMovements is not null)
        {
            try
            {
                YarnStockLedger.ValidateMovements(data.YarnStockMovements);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException("The project contains an invalid yarn stock movement.", exception);
            }

            if (data.YarnStockMovements.Any(movement => movement.PaletteIndex >= data.Palette.Length))
                throw new InvalidDataException("A yarn stock movement references a missing palette color.");
        }

        var grid = validationGrid;
        for (var y = 0; y < data.Height; y++)
        for (var x = 0; x < data.Width; x++)
            grid.SetColorIndex(x, y, data.Cells[(y * data.Width) + x]);

        return new CarpetDocument(
            data.Name,
            grid,
            new CarpetPalette(data.Palette),
            new CarpetDensity(data.HorizontalDensity, data.VerticalDensity),
            data.Regions,
            data.YarnProfiles,
            data.YarnStockMovements);
    }

    private sealed record ProjectData(
        int SchemaVersion,
        string Name,
        int Width,
        int Height,
        int[]? Cells,
        PaletteColor[]? Palette,
        double HorizontalDensity,
        double VerticalDensity,
        CarpetRegion[]? Regions = null,
        Dictionary<int, YarnMaterialProfile>? YarnProfiles = null,
        YarnStockMovement[]? YarnStockMovements = null);
}
