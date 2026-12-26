namespace PersianCarpetStudio.Core;

public sealed record CarpetMotifCatalogItem(
    string Name,
    string FilePath,
    int Width,
    int Height,
    int PaletteColorCount,
    long FileSizeBytes,
    string ContentSha256 = "");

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
                var bytes = File.ReadAllBytes(path);
                var entry = CarpetMotifLibraryFile.Parse(System.Text.Encoding.UTF8.GetString(bytes));
                if (!string.IsNullOrWhiteSpace(searchText) &&
                    !entry.Name.Contains(searchText.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                items.Add(new CarpetMotifCatalogItem(
                    entry.Name, Path.GetFullPath(path), entry.Grid.Width, entry.Grid.Height,
                    entry.Palette.Count, bytes.LongLength,
                    Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))));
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

        var bytes = File.ReadAllBytes(item.FilePath);
        var fingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        if (!string.IsNullOrEmpty(item.ContentSha256) &&
            !string.Equals(fingerprint, item.ContentSha256, StringComparison.Ordinal))
            throw new InvalidDataException("The motif file contents changed after the catalog was scanned. Refresh the catalog.");

        var entry = CarpetMotifLibraryFile.Parse(System.Text.Encoding.UTF8.GetString(bytes));
        if (entry.Name != item.Name || entry.Grid.Width != item.Width ||
            entry.Grid.Height != item.Height || entry.Palette.Count != item.PaletteColorCount ||
            bytes.LongLength != item.FileSizeBytes)
            throw new InvalidDataException("The motif file changed after the catalog was scanned. Refresh the catalog.");
        return entry;
    }
}
