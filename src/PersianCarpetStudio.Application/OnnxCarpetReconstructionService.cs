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
    int PreservedRegionCount,
    int PreservedYarnProfileCount,
    int PreservedStockMovementCount,
    IReadOnlyList<string> PreservationNotes,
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
        CancellationToken cancellationToken = default,
        bool preservePhysicalSize = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        var package = await OnnxModelPackageValidator.ValidateAsync(
            manifestPath, cancellationToken).ConfigureAwait(false);
        if (!package.IsValid || package.ModelPath is null || package.Sha256 is null)
            throw new InvalidDataException(package.Error ?? "The ONNX model package is invalid.");

        cancellationToken.ThrowIfCancellationRequested();
        var outputGrid = _engine.Reconstruct(
            source, package.ModelPath, targetWidth, targetHeight, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return CreateResult(source, outputGrid, package.Sha256, preservePhysicalSize);
    }

    private static CarpetRegion[] ScaleRegions(CarpetDocument source, KnotGrid outputGrid)
    {
        if (source.Regions.Count == 0)
            return Array.Empty<CarpetRegion>();

        var scaleX = (double)outputGrid.Width / source.Grid.Width;
        var scaleY = (double)outputGrid.Height / source.Grid.Height;
        var scaled = new List<CarpetRegion>(source.Regions.Count);

        foreach (var region in source.Regions)
        {
            var left = Math.Clamp((int)Math.Floor(region.X * scaleX), 0, outputGrid.Width - 1);
            var top = Math.Clamp((int)Math.Floor(region.Y * scaleY), 0, outputGrid.Height - 1);
            var right = Math.Clamp(
                (int)Math.Ceiling(region.RightExclusive * scaleX), left + 1, outputGrid.Width);
            var bottom = Math.Clamp(
                (int)Math.Ceiling(region.BottomExclusive * scaleY), top + 1, outputGrid.Height);

            scaled.Add(new CarpetRegion(
                region.Name,
                region.Kind,
                left,
                top,
                right - left,
                bottom - top,
                region.ResizePolicy));
        }

        return scaled.ToArray();
    }

    /// <summary>Builds the output document and verifies every knot references the original palette.</summary>
    public static OnnxCarpetReconstructionResult CreateResult(
        CarpetDocument source,
        KnotGrid outputGrid,
        string modelSha256,
        bool preservePhysicalSize = false)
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
        var scaledRegions = ScaleRegions(source, outputGrid);
        var outputDensity = preservePhysicalSize
            ? new CarpetDensity(
                source.Density.Horizontal * outputGrid.Width / source.Grid.Width,
                source.Density.Vertical * outputGrid.Height / source.Grid.Height)
            : source.Density;
        var preservationNotes = scaledRegions.Length == 0
            ? Array.Empty<string>()
            : new[]
            {
                "Semantic region rectangles were scaled proportionally from the source grid; the AI model did not re-detect or validate their meaning. Review them before using region-specific editing or resizing."
            };
        var document = new CarpetDocument(
            $"{source.Name} - AI resized",
            outputGrid,
            source.Palette,
            outputDensity,
            scaledRegions,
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
            document.Regions.Count,
            document.YarnProfiles.Count,
            document.YarnStockMovements.Count,
            Array.AsReadOnly(preservationNotes),
            modelSha256.ToUpperInvariant());

        return new OnnxCarpetReconstructionResult(document, report);
    }
}
