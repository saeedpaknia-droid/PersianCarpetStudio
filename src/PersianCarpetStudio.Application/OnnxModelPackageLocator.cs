namespace PersianCarpetStudio.Application;

/// <summary>Locates the model package installed beside the desktop application.</summary>
public static class OnnxModelPackageLocator
{
    public const string BundledDirectoryName = "Models";
    public const string ManifestFileName = "carpet-reconstruction.manifest.json";

    /// <summary>
    /// Returns the bundled v1 model manifest when it exists. An explicit base directory
    /// is supported for tests; an omitted directory uses the executable's application folder.
    /// </summary>
    public static string? FindBundledManifest(string? baseDirectory = null)
    {
        if (baseDirectory is not null && string.IsNullOrWhiteSpace(baseDirectory))
            throw new ArgumentException("The application base directory cannot be empty.", nameof(baseDirectory));

        var applicationDirectory = Path.GetFullPath(baseDirectory ?? AppContext.BaseDirectory);
        var modelsDirectory = Path.GetFullPath(Path.Combine(applicationDirectory, BundledDirectoryName));
        var manifestPath = Path.GetFullPath(Path.Combine(modelsDirectory, ManifestFileName));

        var relativePath = Path.GetRelativePath(applicationDirectory, manifestPath);
        if (Path.IsPathRooted(relativePath) ||
            relativePath == ".." ||
            relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            relativePath.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The bundled model manifest must stay inside the application directory.");
        }

        return File.Exists(manifestPath) ? manifestPath : null;
    }
}
