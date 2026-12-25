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
