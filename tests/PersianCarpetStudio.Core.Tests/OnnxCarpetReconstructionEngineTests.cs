using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxCarpetReconstructionEngineTests
{
    [Fact]
    public void ConvertLogitsToGrid_SelectsHighestScorePaletteIndexPerKnot()
    {
        var logits = new float[]
        {
            0.1f, 0.8f, 0.2f,
            0.9f, 0.3f, 0.1f,
            0.1f, 0.2f, 0.7f,
            0.2f, 0.6f, 0.4f
        };

        var grid = OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
            logits, targetWidth: 2, targetHeight: 2, paletteSize: 3);

        Assert.Equal(2, grid.Width);
        Assert.Equal(2, grid.Height);
        Assert.Equal(new[] { 1, 0, 2, 1 }, grid.ToArray());
        Assert.All(grid.ToArray(), index => Assert.InRange(index, 0, 2));
    }

    [Fact]
    public void ConvertLogitsToGrid_UsesLowestIndexForEqualScores()
    {
        var grid = OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
            [5f, 5f, 1f], targetWidth: 1, targetHeight: 1, paletteSize: 3);

        Assert.Equal(0, grid.GetColorIndex(0, 0));
    }

    [Fact]
    public void ConvertLogitsToGrid_RejectsWrongLogitCount()
    {
        Assert.Throws<ArgumentException>(() =>
            OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
                [1f, 2f], targetWidth: 1, targetHeight: 1, paletteSize: 3));
    }

    [Fact]
    public void ConvertLogitsToGrid_RejectsNonFiniteScores()
    {
        Assert.Throws<InvalidDataException>(() =>
            OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
                [1f, float.NaN], targetWidth: 1, targetHeight: 1, paletteSize: 2));
    }

    [Fact]
    public void ValidateInferenceBudget_AllowsTypicalMapWithModeratePalette()
    {
        var bytes = OnnxCarpetReconstructionEngine.ValidateInferenceBudget(
            targetWidth: 1000, targetHeight: 1500, paletteSize: 16);

        Assert.Equal(1000L * 1500 * 16 * sizeof(float), bytes);
        Assert.True(bytes <= OnnxCarpetReconstructionEngine.MaximumLogitBufferBytes);
    }

    [Fact]
    public void ValidateInferenceBudget_RejectsLargePaletteTensorBeforeInference()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            OnnxCarpetReconstructionEngine.ValidateInferenceBudget(
                targetWidth: 1000, targetHeight: 1500, paletteSize: 256));

        Assert.Contains("safety limit", exception.Message);
    }

    [Theory]
    [InlineData(0, 10, 2)]
    [InlineData(10, 0, 2)]
    [InlineData(10, 10, 0)]
    public void ValidateInferenceBudget_RejectsNonPositiveDimensionsOrPalette(
        int width, int height, int paletteSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OnnxCarpetReconstructionEngine.ValidateInferenceBudget(width, height, paletteSize));
    }
}
