using PersianCarpetStudio.Application;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetImageImportLimitsTests
{
    [Fact]
    public void ValidateDimensions_AcceptsImageAtPixelLimit()
    {
        CarpetImageImportLimits.ValidateDimensions(4_000, 2_000);
    }

    [Fact]
    public void ValidateDimensions_RejectsImageAbovePixelLimit()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            CarpetImageImportLimits.ValidateDimensions(4_001, 2_000));

        Assert.Contains("8,000,000", exception.Message);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 2)]
    [InlineData(2, -1)]
    public void ValidateDimensions_RejectsNonPositiveDimensions(int width, int height)
    {
        Assert.Throws<InvalidDataException>(() =>
            CarpetImageImportLimits.ValidateDimensions(width, height));
    }

    [Fact]
    public void ValidateDimensions_UsesLongMultiplicationToAvoidIntegerOverflow()
    {
        Assert.Throws<InvalidDataException>(() =>
            CarpetImageImportLimits.ValidateDimensions(int.MaxValue, int.MaxValue));
    }
    [Fact]
    public void ValidateDimensions_RejectsSingleSideAboveBitmapLimit()
    {
        var exception = Assert.Throws<InvalidDataException>(() =>
            CarpetImageImportLimits.ValidateDimensions(CarpetBitmapLimits.MaximumDimension + 1, 1));

        Assert.Contains("65,535 pixels per side", exception.Message);
    }
}
