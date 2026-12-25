using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetColorHarmonyGeneratorTests
{
    [Fact]
    public void Generate_ComplementaryHarmonyProducesBaseAndComplement()
    {
        var result = CarpetColorHarmonyGenerator.Generate(
            new PaletteColor(255, 0, 0), CarpetColorHarmonyKind.Complementary);

        Assert.Equal(2, result.Count);
        Assert.Equal(new PaletteColor(255, 0, 0), result[0]);
        Assert.Equal(new PaletteColor(0, 255, 255), result[1]);
    }

    [Fact]
    public void Generate_TriadicHarmonyProducesThreeHues()
    {
        var result = CarpetColorHarmonyGenerator.Generate(
            new PaletteColor(255, 0, 0), CarpetColorHarmonyKind.Triadic);

        Assert.Equal(3, result.Count);
        Assert.Equal(new PaletteColor(0, 255, 0), result[1]);
        Assert.Equal(new PaletteColor(0, 0, 255), result[2]);
    }

    [Fact]
    public void Generate_MultipleShadesPreserveRequestedAlphaAndColorCount()
    {
        var result = CarpetColorHarmonyGenerator.Generate(
            new PaletteColor(220, 40, 40, 120), CarpetColorHarmonyKind.Analogous, shadesPerHue: 3);

        Assert.Equal(15, result.Count);
        Assert.All(result, color => Assert.Equal((byte)120, color.Alpha));
        Assert.Equal(result[0].Red, result[0].Red);
        Assert.NotEqual(result[0], result[1]);
    }
}
