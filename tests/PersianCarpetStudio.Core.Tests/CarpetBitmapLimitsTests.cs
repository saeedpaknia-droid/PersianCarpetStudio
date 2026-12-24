using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetBitmapLimitsTests
{
    [Fact]
    public void ValidateDimensions_AcceptsMaximumBitmapSide()
    {
        CarpetBitmapLimits.ValidateDimensions(CarpetBitmapLimits.MaximumDimension, 1);
        CarpetBitmapLimits.ValidateDimensions(1, CarpetBitmapLimits.MaximumDimension);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    [InlineData(65_536, 1)]
    [InlineData(1, 65_536)]
    public void ValidateDimensions_RejectsUnsupportedBitmapDimensions(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetBitmapLimits.ValidateDimensions(width, height));
    }
}
