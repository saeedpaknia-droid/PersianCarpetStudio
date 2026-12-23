using System.Text.Json;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>
/// Exports a lossless, palette-index-preserving supervised pair for future model training.
/// Exporting samples does not train a model or imply that an ONNX model is available.
/// </summary>
public static class CarpetTrainingPairExporter
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Writes an input/target map pair as JSON. Both maps must use the exact same ordered palette
    /// so each integer cell remains a stable yarn/color class across the pair.
    /// </summary>
    public static async Task ExportAsync(
        CarpetDocument source,
        CarpetDocument target,
        string path,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!source.Palette.ToArray().SequenceEqual(target.Palette.ToArray()))
            throw new ArgumentException(
                "Source and target maps must have identical ordered palettes for lossless training export.",
                nameof(target));

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var temporaryPath = fullPath + ".tmp";

        var sample = new TrainingPairData(
            CurrentSchemaVersion,
            "paired-knot-map-reconstruction",
            source.Name,
            CreateMapData(source),
            CreateMapData(target));

        try
        {
            await using (var stream = new FileStream(
                temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536, true))
            {
                await JsonSerializer.SerializeAsync(stream, sample, JsonOptions, cancellationToken)
                    .ConfigureAwait(false);
            }

            File.Move(temporaryPath, fullPath, true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static MapData CreateMapData(CarpetDocument document) =>
        new(
            document.Grid.Width,
            document.Grid.Height,
            document.Grid.ToArray(),
            document.Palette.ToArray().Select(color =>
                new PaletteData(color.Red, color.Green, color.Blue, color.Alpha)).ToArray(),
            document.Density.Horizontal,
            document.Density.Vertical,
            document.Regions.Select(region => new RegionData(
                region.Name,
                region.Kind.ToString(),
                region.X,
                region.Y,
                region.Width,
                region.Height,
                region.ResizePolicy.ToString())).ToArray());

    private sealed record TrainingPairData(
        int SchemaVersion,
        string Task,
        string ProjectName,
        MapData Source,
        MapData Target);

    private sealed record MapData(
        int Width,
        int Height,
        int[] PaletteIndices,
        PaletteData[] Palette,
        double HorizontalDensity,
        double VerticalDensity,
        RegionData[] Regions);

    private sealed record PaletteData(byte Red, byte Green, byte Blue, byte Alpha);

    private sealed record RegionData(
        string Name,
        string Kind,
        int X,
        int Y,
        int Width,
        int Height,
        string ResizePolicy);
}
