using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Discrete-map integrity and palette-usage summary for one AI reconstruction.</summary>
public sealed record OnnxCarpetReconstructionReport(
    int SourceWidth,
    int SourceHeight,
    int OutputWidth,
    int OutputHeight,
    int OutputKnotCount,
    int PaletteSize,
    int UsedPaletteColorCount,
    IReadOnlyList<int> UnusedPaletteIndices,
    string ModelSha256);

/// <summary>A reconstructed carpet document plus integrity information.</summary>
public sealed record OnnxCarpetReconstructionResult(
    CarpetDocument Document,
    OnnxCarpetReconstructionReport Report);

/// <summary>
/// Coordinates model-package validation, inference, and construction of a new discrete carpet
/// document. The source palette order and exact RGBA values are retained unchanged.
/// </summary>
public sealed class OnnxCarpetReconstructionService
{
    private readonly OnnxCarpetReconstructionEngine _engine;

    public OnnxCarpetReconstructionService(OnnxCarpetReconstructionEngine? engine = null)
    {
        _engine = engine ?? new OnnxCarpetReconstructionEngine();
    }

    public async Task<OnnxCarpetReconstructionResult> ReconstructAsync(
        CarpetDocument source,
        string manifestPath,
        int targetWidth,
        int targetHeight,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var package = await OnnxModelPackageValidator.ValidateAsync(
            manifestPath, cancellationToken).ConfigureAwait(false);
        if (!package.IsValid || package.ModelPath is null || package.Sha256 is null)
            throw new InvalidDataException(package.Error ?? "The ONNX model package is invalid.");

        cancellationToken.ThrowIfCancellationRequested();
        var outputGrid = _engine.Reconstruct(source, package.ModelPath, targetWidth, targetHeight);
        return CreateResult(source, outputGrid, package.Sha256);
    }

    /// <summary>Builds the output document and verifies every knot references the original palette.</summary>
    public static OnnxCarpetReconstructionResult CreateResult(
        CarpetDocument source,
        KnotGrid outputGrid,
        string modelSha256)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(outputGrid);
        if (string.IsNullOrWhiteSpace(modelSha256) || modelSha256.Length != 64 ||
            !modelSha256.All(Uri.IsHexDigit))
            throw new ArgumentException("A valid SHA-256 model fingerprint is required.", nameof(modelSha256));

        var used = new bool[source.Palette.Count];
        for (var y = 0; y < outputGrid.Height; y++)
        for (var x = 0; x < outputGrid.Width; x++)
        {
            var paletteIndex = outputGrid.GetColorIndex(x, y);
            if ((uint)paletteIndex >= (uint)source.Palette.Count)
                throw new InvalidDataException(
                    $"Reconstructed knot ({x}, {y}) references palette index {paletteIndex}, outside the source palette.");
            used[paletteIndex] = true;
        }

        var unused = Enumerable.Range(0, used.Length).Where(index => !used[index]).ToArray();
        var document = new CarpetDocument(
            $"{source.Name} - AI resized",
            outputGrid,
            source.Palette,
            source.Density,
            ScaleRegions(source, outputGrid),
            source.YarnProfiles,
            source.YarnStockMovements);
        var report = new OnnxCarpetReconstructionReport(
            source.Grid.Width,
            source.Grid.Height,
            outputGrid.Width,
            outputGrid.Height,
            checked(outputGrid.Width * outputGrid.Height),
            source.Palette.Count,
            used.Count(value => value),
            Array.AsReadOnly(unused),
            modelSha256.ToUpperInvariant());

        return new OnnxCarpetReconstructionResult(document, report);
    }

    /// <summary>
    /// Transfers semantic region bounds proportionally to the new knot grid. The exact palette,
    /// yarn profiles, and stock ledger remain unchanged because palette indices are preserved.
    /// </summary>
    private static IReadOnlyList<CarpetRegion> ScaleRegions(CarpetDocument source, KnotGrid outputGrid)
    {
        var scaled = new List<CarpetRegion>(source.Regions.Count);
        foreach (var region in source.Regions)
        {
            var x = ScaleStart(region.X, source.Grid.Width, outputGrid.Width);
            var y = ScaleStart(region.Y, source.Grid.Height, outputGrid.Height);
            var right = ScaleEnd(region.RightExclusive, source.Grid.Width, outputGrid.Width);
            var bottom = ScaleEnd(region.BottomExclusive, source.Grid.Height, outputGrid.Height);

            x = Math.Clamp(x, 0, outputGrid.Width - 1);
            y = Math.Clamp(y, 0, outputGrid.Height - 1);
            right = Math.Clamp(right, x + 1, outputGrid.Width);
            bottom = Math.Clamp(bottom, y + 1, outputGrid.Height);

            scaled.Add(new CarpetRegion(
                region.Name, region.Kind, x, y, right - x, bottom - y, region.ResizePolicy));
        }

        return scaled.AsReadOnly();
    }

    private static int ScaleStart(int coordinate, int sourceSize, int targetSize) =>
        (int)((long)coordinate * targetSize / sourceSize);

    private static int ScaleEnd(int exclusiveEnd, int sourceSize, int targetSize) =>
        (int)(((long)exclusiveEnd * targetSize + sourceSize - 1) / sourceSize);
}
