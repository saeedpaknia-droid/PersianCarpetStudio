using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class PaletteIndexRasterizerTests
{
    [Fact]
    public void ToBgra32_PreservesColorsAboveEightBitPaletteIndex()
    {
        var colors = Enumerable.Range(0, 257)
            .Select(index => new PaletteColor((byte)index, (byte)(index / 2), (byte)(255 - index)))
            .ToArray();
        colors[0] = new PaletteColor(1, 2, 3, 4);
        colors[1] = new PaletteColor(5, 6, 7, 8);
        colors[256] = new PaletteColor(12, 34, 56, 78);
        var palette = new CarpetPalette(colors);

        var pixels = PaletteIndexRasterizer.ToBgra32([0, 256, 1], palette);

        Assert.Equal(
            new byte[]
            {
                3, 2, 1, 4,
                56, 34, 12, 78,
                7, 6, 5, 8
            },
            pixels);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void ToBgra32_RejectsPaletteIndicesOutsideThePalette(int paletteIndex)
    {
        var palette = new CarpetPalette(
        [
            new PaletteColor(1, 2, 3),
            new PaletteColor(4, 5, 6)
        ]);

        Assert.Throws<InvalidDataException>(() =>
            PaletteIndexRasterizer.ToBgra32([paletteIndex], palette));
    }

    [Fact]
    public void ToBgra32_HonorsCancellation()
    {
        var palette = new CarpetPalette([new PaletteColor(1, 2, 3)]);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            PaletteIndexRasterizer.ToBgra32([0], palette, cancellation.Token));
    }

    [Fact]
    public void WriteBgra32_WritesHighPaletteIndexWithoutTruncation()
    {
        var colors = Enumerable.Range(0, 257)
            .Select(index => new PaletteColor((byte)index, (byte)(index / 2), (byte)(255 - index)))
            .ToArray();
        colors[256] = new PaletteColor(12, 34, 56, 78);
        var palette = new CarpetPalette(colors);
        Span<byte> destination = stackalloc byte[4];

        PaletteIndexRasterizer.WriteBgra32(256, palette, destination);

        Assert.Equal(new byte[] { 56, 34, 12, 78 }, destination.ToArray());
    }

    [Fact]
    public void WriteBgra32_RejectsInvalidIndexAndShortDestination()
    {
        var palette = new CarpetPalette([new PaletteColor(1, 2, 3)]);
        var destination = new byte[4];

        Assert.Throws<InvalidDataException>(() =>
            PaletteIndexRasterizer.WriteBgra32(256, palette, destination.AsSpan()));
        Assert.Throws<ArgumentException>(() =>
            PaletteIndexRasterizer.WriteBgra32(0, palette, destination.AsSpan(0, 3)));
    }

    [Fact]
    public void ToIndexed8_CopiesGridWithoutTruncatingValidPaletteIndices()
    {
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 255);
        grid.SetColorIndex(2, 0, 17);

        var pixels = PaletteIndexRasterizer.ToIndexed8(grid, 256);

        Assert.Equal(new byte[] { 0, 255, 17 }, pixels);
    }

    [Fact]
    public void ToIndexed8_RejectsPaletteIndicesOutsideIndexedPalette()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 2);

        var exception = Assert.Throws<InvalidDataException>(() =>
            PaletteIndexRasterizer.ToIndexed8(grid, 2));

        Assert.Contains("Indexed8 palette contains 2 colors", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(257)]
    public void ToIndexed8_RejectsPaletteSizesOutsideIndexed8Range(int paletteCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PaletteIndexRasterizer.ToIndexed8(new KnotGrid(1, 1), paletteCount));
    }

    [Fact]
    public void ToIndexed8_RejectsBitmapDimensionsBeforeAllocatingPixelBuffer()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PaletteIndexRasterizer.ToIndexed8(new KnotGrid(65_536, 1), 1));
    }
}
