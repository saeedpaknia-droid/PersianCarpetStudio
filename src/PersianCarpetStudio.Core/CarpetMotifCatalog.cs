namespace PersianCarpetStudio.Core;

public sealed record CarpetMotifCatalogItem(
    string Name,
    string FilePath,
    int Width,
    int Height,
    int PaletteColorCount,
    long FileSizeBytes);

public sealed record CarpetMotifCatalogIssue(string FilePath, string Message);

public sealed record CarpetMotifCatalogResult(
    IReadOnlyList<CarpetMotifCatalogItem> Items,
    IReadOnlyList<CarpetMotifCatalogIssue> Issues);

/// <summary>
/// Indexes a local folder of portable motif files without loading their grids into memory
/// permanently. Only top-level *.pcmotif.json files are considered.
/// </summary>
public static class CarpetMotifCatalog
{
    private const long MaximumFileBytes = 64L * 1024 * 1024;

    public static CarpetMotifCatalogResult Scan(string directoryPath, string? searchText = null)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
            throw new ArgumentException("A motif folder path is required.", nameof(directoryPath));
        if (!Directory.Exists(directoryPath))
            throw new DirectoryNotFoundException($"Motif folder was not found: {directoryPath}");

        var items = new List<CarpetMotifCatalogItem>();
        var issues = new List<CarpetMotifCatalogIssue>();
        foreach (var path in Directory.EnumerateFiles(directoryPath, "*.pcmotif.json", SearchOption.TopDirectoryOnly)
                     .OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var info = new FileInfo(path);
                if (info.Length is <= 0 or > MaximumFileBytes)
                    throw new InvalidDataException("Motif file is empty or exceeds the 64 MB catalog safety limit.");
                var entry = CarpetMotifLibraryFile.Parse(File.ReadAllText(path));
                if (!string.IsNullOrWhiteSpace(searchText) &&
                    !entry.Name.Contains(searchText.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                items.Add(new CarpetMotifCatalogItem(
                    entry.Name, Path.GetFullPath(path), entry.Grid.Width, entry.Grid.Height,
                    entry.Palette.Count, info.Length));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                               ArgumentException or InvalidDataException or OverflowException)
            {
                issues.Add(new CarpetMotifCatalogIssue(Path.GetFullPath(path), exception.Message));
            }
        }

        return new CarpetMotifCatalogResult(items
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray(), issues);
    }

    public static CarpetMotifLibraryEntry Load(CarpetMotifCatalogItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var info = new FileInfo(item.FilePath);
        if (!info.Exists || info.Length is <= 0 or > MaximumFileBytes)
            throw new InvalidDataException("The selected motif file is missing, empty or exceeds the 64 MB safety limit.");
        var entry = CarpetMotifLibraryFile.Parse(File.ReadAllText(item.FilePath));
        if (entry.Name != item.Name || entry.Grid.Width != item.Width ||
            entry.Grid.Height != item.Height || entry.Palette.Count != item.PaletteColorCount)
            throw new InvalidDataException("The motif file changed after the catalog was scanned. Refresh the catalog.");
        return entry;
    }
}
