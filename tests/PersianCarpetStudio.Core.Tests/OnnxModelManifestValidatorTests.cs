using System.Security.Cryptography;
using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxModelManifestValidatorTests
{
    [Fact]
    public async Task ValidateAsync_AcceptsSupportedContractAndMatchingChecksum()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var modelPath = Path.Combine(directory, "model.onnx");
            var bytes = new byte[] { 1, 3, 3, 7, 9 };
            await File.WriteAllBytesAsync(modelPath, bytes);
            var hash = Convert.ToHexString(SHA256.HashData(bytes));
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            await File.WriteAllTextAsync(manifestPath, CreateManifest(hash));

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.True(result.IsValid, result.Error);
            Assert.Equal(modelPath, result.ModelPath);
            Assert.Equal(hash, result.Sha256);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ValidateAsync_RejectsChecksumMismatch()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "model.onnx"), [1, 2, 3]);
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            await File.WriteAllTextAsync(manifestPath, CreateManifest(new string('0', 64)));

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("SHA-256", result.Error);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ValidateAsync_RejectsTensorShapeDrift()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(directory, "model.onnx"), [1, 2, 3]);
            var manifest = CreateManifest(Convert.ToHexString(SHA256.HashData([1, 2, 3])))
                .Replace("\"source_width\"", "\"width\"");
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            await File.WriteAllTextAsync(manifestPath, manifest);

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("inputs", result.Error);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public async Task ValidateAsync_RejectsModelPathTraversal()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            await File.WriteAllTextAsync(manifestPath, CreateManifest(new string('A', 64))
                .Replace("\"model.onnx\"", "\"../outside.onnx\""));

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("single .onnx filename", result.Error);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }


    [Theory]
    [InlineData("nested/model.onnx")]
    [InlineData(@"nested\model.onnx")]
    public async Task ValidateAsync_RejectsModelFileInSubdirectory(string modelFile)
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var manifestPath = Path.Combine(directory, "model.manifest.json");
            var manifest = CreateManifest(new string('A', 64))
                .Replace("\"model.onnx\"",
                    System.Text.Json.JsonSerializer.Serialize(modelFile));
            await File.WriteAllTextAsync(manifestPath, manifest);

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("single .onnx filename", result.Error);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }


    [Fact]
    public async Task ValidateAsync_RejectsModelSymlinkThatTargetsOutsideManifestDirectory()
    {
        if (OperatingSystem.IsWindows())
            return;

        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var packageDirectory = Path.Combine(root, "package");
        var outsideDirectory = Path.Combine(root, "outside");
        Directory.CreateDirectory(packageDirectory);
        Directory.CreateDirectory(outsideDirectory);
        try
        {
            var modelBytes = new byte[] { 1, 2, 3, 4 };
            var outsideModelPath = Path.Combine(outsideDirectory, "model.onnx");
            await File.WriteAllBytesAsync(outsideModelPath, modelBytes);
            File.CreateSymbolicLink(
                Path.Combine(packageDirectory, "model.onnx"), outsideModelPath);

            var manifestPath = Path.Combine(packageDirectory, "model.manifest.json");
            var hash = Convert.ToHexString(SHA256.HashData(modelBytes));
            await File.WriteAllTextAsync(manifestPath, CreateManifest(hash));

            var result = await OnnxModelManifestValidator.ValidateAsync(manifestPath);

            Assert.False(result.IsValid);
            Assert.Contains("link target", result.Error);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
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
