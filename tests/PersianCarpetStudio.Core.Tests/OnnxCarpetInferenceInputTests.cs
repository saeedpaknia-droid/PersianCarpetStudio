using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxCarpetInferenceInputTests
{
    [Fact]
    public void ValidateSourceSize_AcceptsInputAtMemoryLimit()
    {
        OnnxCarpetInferenceInput.ValidateSourceSize(
            sourceWidth: 4000, sourceHeight: 2000, paletteSize: 256);
    }

    [Fact]
    public void ValidateSourceSize_RejectsInputAboveMemoryLimitBeforeAllocation()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetInferenceInput.ValidateSourceSize(
                sourceWidth: 4001, sourceHeight: 2000, paletteSize: 16));

        Assert.Contains("limited to", exception.Message);
    }

    [Theory]
    [InlineData(0, 10, 4)]
    [InlineData(10, 0, 4)]
    [InlineData(10, 10, 0)]
    public void ValidateSourceSize_RejectsNonPositiveDimensionsOrPalette(
        int width, int height, int paletteSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OnnxCarpetInferenceInput.ValidateSourceSize(width, height, paletteSize));
    }

    [Fact]
    public void Create_PreservesKnotIndicesAndNormalizesPaletteRgba()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 0, 0);
        var palette = new CarpetPalette(
        [
            new PaletteColor(255, 0, 128, 255),
            new PaletteColor(0, 128, 255, 128)
        ]);
        var document = new CarpetDocument(
            "Input test", grid, palette, new CarpetDensity(7, 7));

        var input = OnnxCarpetInferenceInput.Create(document, targetWidth: 4, targetHeight: 3);

        Assert.Equal(2, input.SourceWidth);
        Assert.Equal(1, input.SourceHeight);
        Assert.Equal(2, input.PaletteSize);
        Assert.Equal(new long[] { 1, 0 }, input.PaletteIndices.ToArray());
        Assert.Equal(new long[] { 3, 4 }, input.TargetSize.ToArray());
        Assert.Equal(
            new float[] { 1f, 0f, 128f / 255f, 1f, 0f, 128f / 255f, 1f, 128f / 255f },
            input.PaletteRgba.ToArray());
    }

    [Fact]
    public void Create_ThrowsWhenCancellationWasRequestedBeforeInputPreparation()
    {
        var document = new CarpetDocument(
            "Input test",
            new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            OnnxCarpetInferenceInput.Create(document, 4, 4, cancellation.Token));
    }

    [Fact]
    public void Create_RejectsNonPositiveTargetDimensions()
    {
        var document = new CarpetDocument(
            "Input test",
            new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(7, 7));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OnnxCarpetInferenceInput.Create(document, targetWidth: 0, targetHeight: 1));
    }

    [Fact]
    public void ToNamedOnnxValues_UsesTheVersionedTensorNamesAndShapes()
    {
        var document = new CarpetDocument(
            "Input test",
            new KnotGrid(3, 2),
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(7, 7));

        var values = OnnxCarpetInferenceInput.Create(document, 5, 4).ToNamedOnnxValues();

        Assert.Equal(
            new[] { "palette_indices", "palette_rgba", "target_size" },
            values.Select(value => value.Name));
        Assert.Equal(new[] { 1, 2, 3 }, values[0].AsTensor<long>().Dimensions.ToArray());
        Assert.Equal(new[] { 1, 2, 4 }, values[1].AsTensor<float>().Dimensions.ToArray());
        Assert.Equal(new[] { 1, 2 }, values[2].AsTensor<long>().Dimensions.ToArray());
    }
}
