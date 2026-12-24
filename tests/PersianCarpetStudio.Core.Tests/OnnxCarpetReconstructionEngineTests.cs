using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class OnnxCarpetReconstructionEngineTests
{
    [Fact]
    public void ValidateOutputSize_AcceptsOutputWithinBothCpuLimits()
    {
        OnnxCarpetReconstructionEngine.ValidateOutputSize(
            targetWidth: 1000, targetHeight: 1000, paletteSize: 16);
    }

    [Fact]
    public void ValidateOutputSize_RejectsOutputWithTooManyKnots()
    {
        Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetReconstructionEngine.ValidateOutputSize(
                targetWidth: 2001, targetHeight: 1000, paletteSize: 2));
    }

    [Fact]
    public void ValidateOutputSize_RejectsOutputAbove128MiBLogitBuffer()
    {
        Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetReconstructionEngine.ValidateOutputSize(
                targetWidth: 1000, targetHeight: 1000, paletteSize: 34));
    }

    [Fact]
    public void ValidateOutputSize_RejectsOutputWithTooManyPaletteLogits()
    {
        Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetReconstructionEngine.ValidateOutputSize(
                targetWidth: 500, targetHeight: 400, paletteSize: 256));
    }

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
    public void ConvertLogitsToGrid_RejectsOutputAboveCpuKnotLimitBeforeAllocation()
    {
        Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
                ReadOnlySpan<float>.Empty,
                targetWidth: 2001,
                targetHeight: 1000,
                paletteSize: 2));
    }

    [Fact]
    public void ConvertLogitsToGrid_RejectsOutputAboveCpuLogitLimitBeforeAllocation()
    {
        Assert.Throws<InvalidOperationException>(() =>
            OnnxCarpetReconstructionEngine.ConvertLogitsToGrid(
                ReadOnlySpan<float>.Empty,
                targetWidth: 500,
                targetHeight: 400,
                paletteSize: 256));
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
}
