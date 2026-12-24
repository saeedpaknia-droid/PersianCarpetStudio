using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetDocumentTests
{
    [Fact]
    public void Document_AcceptsGridWhoseIndicesExistInPalette()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 1);
        var palette = new CarpetPalette(new[]
        {
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255)
        });

        var document = new CarpetDocument("Test rug", grid, palette, new CarpetDensity(30, 28));

        Assert.Equal("Test rug", document.Name);
        Assert.Equal(2, document.Palette.Count);
        Assert.Equal(1, document.Grid.GetColorIndex(1, 0));
        Assert.Equal(30, document.Density.Horizontal);
        Assert.Equal(28, document.Density.Vertical);
    }

    [Fact]
    public void Document_RejectsGridIndexMissingFromPalette()
    {
        var grid = new KnotGrid(1, 1, initialColorIndex: 2);
        var palette = new CarpetPalette(new[] { new PaletteColor(10, 20, 30) });

        Assert.Throws<ArgumentException>(() =>
            new CarpetDocument("Invalid", grid, palette, new CarpetDensity(30, 30)));
    }

    [Fact]
    public void Palette_ReturnsDefensiveCopy()
    {
        var palette = new CarpetPalette(new[] { new PaletteColor(1, 2, 3) });
        var copy = palette.ToArray();
        copy[0] = new PaletteColor(9, 9, 9);

        Assert.Equal(new PaletteColor(1, 2, 3), palette[0]);
    }

    [Fact]
    public void Palette_AcceptsMoreThan256ColorsForSourceImages()
    {
        var colors = Enumerable.Range(0, CarpetPalette.MaximumWeavingColorCount + 1)
            .Select(index => new PaletteColor((byte)(index % 256), (byte)(index / 256), 0));
        var palette = new CarpetPalette(colors);

        Assert.Equal(CarpetPalette.MaximumWeavingColorCount + 1, palette.Count);
    }

    [Fact]
    public void Document_RejectsInvalidYarnProfileCalibrationAndPackageWeight()
    {
        var grid = new KnotGrid(1, 1);
        var palette = new CarpetPalette(new[] { new PaletteColor(10, 20, 30) });

        Assert.Throws<ArgumentException>(() => new CarpetDocument(
            "Invalid calibration", grid, palette, new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new("Wool", -1, 0, 0, 0)
            }));

        Assert.Throws<ArgumentException>(() => new CarpetDocument(
            "Invalid package weight", grid, palette, new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new("Wool", 2, 0, 0, -1)
            }));
    }

    [Fact]
    public void PaletteColor_RoundTripsArgbExactly()
    {
        var original = new PaletteColor(12, 34, 56, 78);

        Assert.Equal(original, PaletteColor.FromArgb32(original.ToArgb32()));
    }
}
