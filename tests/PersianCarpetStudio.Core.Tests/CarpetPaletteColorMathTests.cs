using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPaletteColorMathTests
{
    [Fact]
    public void Average_BlackAndWhiteUsesLinearLightMidpoint()
    {
        var average = CarpetPaletteColorMath.Average(
            [new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]);
        Assert.Equal(new PaletteColor(188, 188, 188), average);
    }

    [Fact]
    public void Average_PreservesIdenticalColorAndAveragesAlpha()
    {
        var color = new PaletteColor(20, 100, 240, 80);
        Assert.Equal(color, CarpetPaletteColorMath.Average([color, color]));
        Assert.Equal((byte)150, CarpetPaletteColorMath.Average(
            [new PaletteColor(0, 0, 0, 100), new PaletteColor(0, 0, 0, 200)]).Alpha);
    }

    [Fact]
    public void Average_RejectsEmptyInput()
    {
        Assert.Throws<ArgumentException>(() => CarpetPaletteColorMath.Average([]));
    }
}
