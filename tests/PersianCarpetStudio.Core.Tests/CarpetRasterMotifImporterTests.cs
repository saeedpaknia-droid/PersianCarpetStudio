using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetRasterMotifImporterTests
{
    [Fact]
    public void ImportRgba_MapsExactPaletteColorsWithoutDithering()
    {
        var palette = new CarpetPalette([
            new PaletteColor(255, 0, 0),
            new PaletteColor(0, 0, 255)
        ]);
        byte[] rgba = [255, 0, 0, 255, 0, 0, 255, 255];

        var result = CarpetRasterMotifImporter.ImportRgba(2, 1, rgba, palette,
            new CarpetRasterMotifImportOptions { UseFloydSteinbergDithering = false });

        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(0, result.MeanDeltaE76, 8);
        Assert.Equal(2, result.OpaquePixelCount);
        Assert.Equal(0, result.TransparentPixelCount);
    }

    [Fact]
    public void ImportRgba_CompositesTransparencyAgainstSelectedBackground()
    {
        var palette = new CarpetPalette([
            new PaletteColor(255, 255, 255),
            new PaletteColor(0, 0, 0)
        ]);
        byte[] rgba = [0, 0, 0, 0];

        var result = CarpetRasterMotifImporter.ImportRgba(1, 1, rgba, palette,
            new CarpetRasterMotifImportOptions { UseFloydSteinbergDithering = false });

        Assert.Equal(0, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(1, result.TransparentPixelCount);
    }

    [Fact]
    public void ImportRgba_DitheringIsDeterministicAndKeepsPaletteIndicesValid()
    {
        var palette = new CarpetPalette([
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 255, 255)
        ]);
        var rgba = Enumerable.Range(0, 32)
            .SelectMany(index => new byte[] { (byte)(index * 8), (byte)(index * 8), (byte)(index * 8), 255 })
            .ToArray();

        var first = CarpetRasterMotifImporter.ImportRgba(32, 1, rgba, palette);
        var second = CarpetRasterMotifImporter.ImportRgba(32, 1, rgba, palette);

        Assert.Equal(first.Grid.ToArray(), second.Grid.ToArray());
        Assert.All(first.Grid.ToArray(), index => Assert.InRange(index, 0, 1));
    }

    [Fact]
    public void ImportRgba_KdTreeMatchesLinearCieLabNearestColorSearch()
    {
        var colors = new[]
        {
            new PaletteColor(230, 30, 40), new PaletteColor(20, 180, 70),
            new PaletteColor(30, 60, 220), new PaletteColor(240, 210, 35),
            new PaletteColor(130, 45, 170), new PaletteColor(25, 180, 190),
            new PaletteColor(210, 110, 40), new PaletteColor(80, 90, 100)
        };
        var palette = new CarpetPalette(colors);
        var dictionary = new CarpetColorDictionary(colors.Select((color, index) =>
            new CarpetNamedColor(index.ToString(), color)));
        var rgba = new byte[64 * 4];
        for (var index = 0; index < 64; index++)
        {
            rgba[index * 4] = (byte)((index * 37) % 256);
            rgba[index * 4 + 1] = (byte)((index * 71 + 13) % 256);
            rgba[index * 4 + 2] = (byte)((index * 97 + 29) % 256);
            rgba[index * 4 + 3] = 255;
        }

        var result = CarpetRasterMotifImporter.ImportRgba(64, 1, rgba, palette,
            new CarpetRasterMotifImportOptions { UseFloydSteinbergDithering = false });
        for (var index = 0; index < 64; index++)
        {
            var sourceColor = new PaletteColor(
                rgba[index * 4], rgba[index * 4 + 1], rgba[index * 4 + 2]);
            var expected = Array.IndexOf(colors, dictionary.FindNearest(sourceColor).Color);
            Assert.Equal(expected, result.Grid.GetColorIndex(index, 0));
        }
    }

    [Fact]
    public void ImportRgba_RejectsInvalidBufferAndDimensions()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);

        Assert.Throws<ArgumentException>(() =>
            CarpetRasterMotifImporter.ImportRgba(2, 2, new byte[4], palette));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetRasterMotifImporter.ImportRgba(5000, 1, new byte[5000 * 4], palette));
    }

    [Fact]
    public void ImportRgba_HonorsCancellation()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);

        Assert.Throws<OperationCanceledException>(() =>
            CarpetRasterMotifImporter.ImportRgba(1, 1, [0, 0, 0, 255], palette,
                cancellationToken: source.Token));
    }
}
