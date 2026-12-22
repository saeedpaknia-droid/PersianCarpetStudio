using System.Security.Cryptography;
using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxModelPackageValidatorTests
{
    [Fact]
    public async Task ValidateAsync_RejectsPackageWhenChecksumPassesButGraphIsInvalid()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var modelPath = Path.Combine(directory, "model.onnx");
            var modelBytes = new byte[] { 1, 3, 3, 7 };
            await File.WriteAllBytesAsync(modelPath, modelBytes);
            var hash = Convert.ToHexString(SHA256.HashData(modelBytes));
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            await File.WriteAllTextAsync(manifestPath, CreateManifest(hash));

            var result = await OnnxModelPackageValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("ONNX graph", result.Error);
            Assert.Null(result.ModelPath);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ValidateAsync_RejectsManifestBeforeAttemptingGraphInspection()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var manifestPath = Path.Combine(directory, "invalid.json");
            await File.WriteAllTextAsync(manifestPath, "{}");

            var result = await OnnxModelPackageValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("schema version", result.Error);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ValidateAsync_PropagatesCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => OnnxModelPackageValidator.ValidateAsync("unused.json", cancellation.Token));
    }

    private static string CreateManifest(string hash) => $$"""
    {
      "schemaVersion": 1,
      "task": "paired-knot-map-reconstruction",
      "modelFile": "model.onnx",
      "sha256": "{{hash}}",
      "inputs": [
        { "name": "palette_indices", "type": "int64", "shape": ["1", "source_height", "source_width"] },
        { "name": "palette_rgba", "type": "float32", "shape": ["1", "palette_size", "4"] },
        { "name": "target_size", "type": "int64", "shape": ["1", "2"] }
      ],
      "outputs": [
        { "name": "palette_logits", "type": "float32", "shape": ["1", "target_height", "target_width", "palette_size"] }
      ]
    }
    """;
}
