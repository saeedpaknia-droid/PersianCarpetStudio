using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPrintUnitsTests
{
    [Fact]
    public void MillimetersToDip_UsesWpfNinetySixDipPerInchScale()
    {
        Assert.Equal(96d, CarpetPrintUnits.MillimetersToDip(25.4), 10);
        Assert.Equal(188.9763779528d, CarpetPrintUnits.MillimetersToDip(50), 8);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.MaxValue)]
    public void MillimetersToDip_RejectsNegativeOrNonFiniteOrOverflowingValues(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintUnits.MillimetersToDip(value));
    }
}
