namespace PersianCarpetStudio.Application;

/// <summary>Outcome of validating a complete, versioned ONNX model package.</summary>
public sealed record OnnxModelPackageValidationResult(
    bool IsValid,
    string? Error,
    string? ModelPath,
    string? Sha256);

/// <summary>
/// Validates the manifest and checksum first, then inspects the referenced ONNX graph.
/// No inference is performed and no claim is made that the model has been trained.
/// </summary>
public static class OnnxModelPackageValidator
{
    public static async Task<OnnxModelPackageValidationResult> ValidateAsync(
        string manifestPath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var manifest = await OnnxModelManifestValidator.ValidateAsync(
            manifestPath, cancellationToken).ConfigureAwait(false);

        if (!manifest.IsValid || manifest.ModelPath is null)
            return Invalid(manifest.Error ?? "The model manifest is invalid.");

        cancellationToken.ThrowIfCancellationRequested();

        var graph = OnnxRuntimeGraphValidator.ValidateModel(manifest.ModelPath);
        if (!graph.IsValid)
            return Invalid(graph.Error ?? "The ONNX graph does not match the model contract.");

        return new OnnxModelPackageValidationResult(
            true, null, manifest.ModelPath, manifest.Sha256);
    }

    private static OnnxModelPackageValidationResult Invalid(string error) =>
        new(false, error, null, null);
}
