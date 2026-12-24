using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxModelPackageLocatorTests
{
    [Fact]
    public void FindBundledManifest_ReturnsManifestFromApplicationModelsDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var models = Path.Combine(root, OnnxModelPackageLocator.BundledDirectoryName);
        Directory.CreateDirectory(models);
        try
        {
            var expected = Path.Combine(models, OnnxModelPackageLocator.ManifestFileName);
            File.WriteAllText(expected, "{}");

            var actual = OnnxModelPackageLocator.FindBundledManifest(root);

            Assert.Equal(expected, actual);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void FindBundledManifest_ReturnsNullWhenModelIsNotBundled()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Assert.Null(OnnxModelPackageLocator.FindBundledManifest(root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void FindBundledManifest_RejectsAnExplicitEmptyBaseDirectory(string baseDirectory)
    {
        Assert.Throws<ArgumentException>(() =>
            OnnxModelPackageLocator.FindBundledManifest(baseDirectory));
    }
}
