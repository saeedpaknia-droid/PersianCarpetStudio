using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetGridLimitsTests
{
    [Fact]
    public void ValidateDimensions_AcceptsExactlyTheSharedKnotLimit()
    {
        CarpetGridLimits.ValidateDimensions(8_000, 5_000);
    }

    [Fact]
    public void ValidateDimensions_RejectsDimensionsAboveTheSharedKnotLimit()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetGridLimits.ValidateDimensions(8_001, 5_000));

        Assert.Contains("40,000,000", exception.Message);
    }

    [Fact]
    public void ValidateDimensions_UsesLongMultiplicationForExtremeDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetGridLimits.ValidateDimensions(int.MaxValue, int.MaxValue));
    }
}
