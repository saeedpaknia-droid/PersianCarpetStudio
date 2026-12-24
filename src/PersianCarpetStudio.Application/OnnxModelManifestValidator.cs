using System.Security.Cryptography;
using System.Text.Json;

namespace PersianCarpetStudio.Application;

/// <summary>Outcome of validating an ONNX model manifest and its model-file checksum.</summary>
public sealed record OnnxModelManifestValidationResult(
    bool IsValid,
    string? Error,
    string? ModelPath,
    string? Sha256);

/// <summary>
/// Validates the versioned model contract and verifies the referenced ONNX file's SHA-256.
/// This deliberately does not load or execute ONNX graphs; runtime tensor metadata is checked
/// when a compatible inference runtime is integrated.
/// </summary>
public static class OnnxModelManifestValidator
{
    public const int CurrentSchemaVersion = 1;
    public const string SupportedTask = "paired-knot-map-reconstruction";

    private static readonly (string Name, string Type, string[] Shape)[] ExpectedInputs =
    [
        ("palette_indices", "int64", ["1", "source_height", "source_width"]),
        ("palette_rgba", "float32", ["1", "palette_size", "4"]),
        ("target_size", "int64", ["1", "2"])
    ];

    private static readonly (string Name, string Type, string[] Shape)[] ExpectedOutputs =
    [
        ("palette_logits", "float32", ["1", "target_height", "target_width", "palette_size"])
    ];

    public static async Task<OnnxModelManifestValidationResult> ValidateAsync(
        string manifestPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(manifestPath))
            return Invalid("A model manifest path is required.");

        try
        {
            var fullManifestPath = Path.GetFullPath(manifestPath);
            await using var manifestStream = new FileStream(
                fullManifestPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
            using var document = await JsonDocument.ParseAsync(
                manifestStream, cancellationToken: cancellationToken).ConfigureAwait(false);

            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return Invalid("The model manifest root must be a JSON object.");

            if (!TryReadInt(root, "schemaVersion", out var version) || version != CurrentSchemaVersion)
                return Invalid($"Unsupported manifest schema version. Expected {CurrentSchemaVersion}.");

            if (!TryReadString(root, "task", out var task) || task != SupportedTask)
                return Invalid($"Unsupported model task. Expected '{SupportedTask}'.");

            if (!TryReadString(root, "modelFile", out var modelFile) ||
                Path.IsPathRooted(modelFile) ||
                modelFile.Contains('/') ||
                modelFile.Contains('\\') ||
                !modelFile.EndsWith(".onnx", StringComparison.OrdinalIgnoreCase))
                return Invalid("modelFile must be a single .onnx filename located inside the manifest directory.");

            var manifestDirectory = Path.GetDirectoryName(fullManifestPath)!;
            var modelPath = Path.GetFullPath(Path.Combine(manifestDirectory, modelFile));
            var directoryPrefix = Path.TrimEndingDirectorySeparator(manifestDirectory);
            if (!Path.EndsInDirectorySeparator(directoryPrefix))
                directoryPrefix += Path.DirectorySeparatorChar;
            var pathComparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            if (!modelPath.StartsWith(directoryPrefix, pathComparison))
                return Invalid("modelFile must stay inside the manifest directory.");

            if (!TryReadString(root, "sha256", out var expectedHash) ||
                expectedHash.Length != 64 || !expectedHash.All(Uri.IsHexDigit))
                return Invalid("sha256 must contain exactly 64 hexadecimal characters.");

            if (!ValidateTensorList(root, "inputs", ExpectedInputs, out var tensorError))
                return Invalid(tensorError);
            if (!ValidateTensorList(root, "outputs", ExpectedOutputs, out tensorError))
                return Invalid(tensorError);

            if (!File.Exists(modelPath))
                return Invalid("The ONNX model file referenced by the manifest was not found.");

            var linkTarget = new FileInfo(modelPath).ResolveLinkTarget(returnFinalTarget: true);
            if (linkTarget is not null)
            {
                modelPath = Path.GetFullPath(linkTarget.FullName);
                if (!modelPath.StartsWith(directoryPrefix, pathComparison))
                    return Invalid("The ONNX model link target must stay inside the manifest directory.");
            }

            await using var modelStream = new FileStream(
                modelPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, true);
            var actualHash = Convert.ToHexString(
                await SHA256.HashDataAsync(modelStream, cancellationToken).ConfigureAwait(false));

            if (!actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                return Invalid("The ONNX model SHA-256 does not match the manifest.");

            return new OnnxModelManifestValidationResult(true, null, modelPath, actualHash);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                           JsonException or ArgumentException or NotSupportedException)
        {
            return Invalid($"Could not validate model manifest: {exception.Message}");
        }
    }

    private static bool ValidateTensorList(
        JsonElement root,
        string propertyName,
        (string Name, string Type, string[] Shape)[] expected,
        out string error)
    {
        error = $"Manifest {propertyName} do not match the supported model contract.";
        if (!root.TryGetProperty(propertyName, out var tensors) ||
            tensors.ValueKind != JsonValueKind.Array || tensors.GetArrayLength() != expected.Length)
            return false;

        var actual = tensors.EnumerateArray().ToArray();
        for (var index = 0; index < expected.Length; index++)
        {
            var contract = expected[index];
            var tensor = actual[index];
            if (tensor.ValueKind != JsonValueKind.Object ||
                !TryReadString(tensor, "name", out var name) || name != contract.Name ||
                !TryReadString(tensor, "type", out var type) || type != contract.Type ||
                !tensor.TryGetProperty("shape", out var shape) || shape.ValueKind != JsonValueKind.Array)
                return false;

            var dimensions = shape.EnumerateArray().ToArray();
            if (dimensions.Length != contract.Shape.Length)
                return false;
            for (var dimension = 0; dimension < dimensions.Length; dimension++)
            {
                if (dimensions[dimension].ValueKind != JsonValueKind.String ||
                    dimensions[dimension].GetString() != contract.Shape[dimension])
                    return false;
            }
        }

        error = string.Empty;
        return true;
    }

    private static bool TryReadString(JsonElement element, string property, out string value)
    {
        value = string.Empty;
        if (!element.TryGetProperty(property, out var item) || item.ValueKind != JsonValueKind.String)
            return false;
        value = item.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryReadInt(JsonElement element, string property, out int value)
    {
        value = 0;
        return element.TryGetProperty(property, out var item) &&
               item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out value);
    }

    private static OnnxModelManifestValidationResult Invalid(string error) =>
        new(false, error, null, null);
}
