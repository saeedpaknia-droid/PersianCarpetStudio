using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPreviewSizerTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(1000, 1000)]
    [InlineData(4000, 2000)]
    public void Calculate_LeavesSmallMapsAtSourceSize(int width, int height)
    {
        var result = CarpetPreviewSizer.Calculate(width, height);

        Assert.Equal(width, result.Width);
        Assert.Equal(height, result.Height);
    }

    [Theory]
    [InlineData(40_000_000, 1)]
    [InlineData(1, 40_000_000)]
    [InlineData(40_000_000, 2)]
    [InlineData(2, 40_000_000)]
    public void Calculate_BoundsVeryThinLargeMaps(int width, int height)
    {
        var result = CarpetPreviewSizer.Calculate(width, height);

        Assert.InRange(result.Width, 1, CarpetPreviewSizer.MaximumPreviewDimension);
        Assert.InRange(result.Height, 1, CarpetPreviewSizer.MaximumPreviewDimension);
        Assert.True((long)result.Width * result.Height <= CarpetPreviewSizer.MaximumPreviewPixels);
    }

    [Fact]
    public void Calculate_BoundsLargeSquareMapsByPixelBudget()
    {
        var result = CarpetPreviewSizer.Calculate(40_000, 40_000);

        Assert.Equal(4_000, result.Width);
        Assert.Equal(4_000, result.Height);
        Assert.Equal(CarpetPreviewSizer.MaximumPreviewPixels,
            result.Width * result.Height);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void Calculate_RejectsInvalidSourceDimensions(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPreviewSizer.Calculate(width, height));
    }

    [Fact]
    public void Calculate_HonorsSmallerSecondaryWindowLimits()
    {
        var result = CarpetPreviewSizer.Calculate(8_000, 4_000, 1_000_000, 2_048);

        Assert.Equal(1_414, result.Width);
        Assert.Equal(707, result.Height);
        Assert.True((long)result.Width * result.Height <= 1_000_000);
        Assert.Equal(2d, result.Width / (double)result.Height, precision: 2);
    }

    [Fact]
    public void Calculate_RejectsCustomLimitsAboveGlobalSafetyBounds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPreviewSizer.Calculate(100, 100,
                CarpetPreviewSizer.MaximumPreviewPixels + 1,
                CarpetPreviewSizer.MaximumPreviewDimension));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetPreviewSizer.Calculate(100, 100,
                CarpetPreviewSizer.MaximumPreviewPixels,
                CarpetPreviewSizer.MaximumPreviewDimension + 1));
    }
}
