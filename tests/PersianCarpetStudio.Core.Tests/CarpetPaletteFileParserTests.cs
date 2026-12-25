using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPaletteFileParserTests
{
    [Fact]
    public void ParseBooriaText_ImportsRgbRowsInOriginalIndexOrder()
    {
        const string text = "BOORIA_Palette\n3\n255 0 0\n0 255 0\n0 0 255\n";

        var palette = CarpetPaletteFileParser.ParseBooriaText(text);

        Assert.Equal(3, palette.Count);
        Assert.Equal(new PaletteColor(255, 0, 0), palette[0]);
        Assert.Equal(new PaletteColor(0, 255, 0), palette[1]);
        Assert.Equal(new PaletteColor(0, 0, 255), palette[2]);
    }

    [Fact]
    public void ParseBooriaText_RejectsDeclaredCountMismatch()
    {
        Assert.Throws<FormatException>(() =>
            CarpetPaletteFileParser.ParseBooriaText("BOORIA_Palette\n2\n10 20 30\n"));
    }

    [Fact]
    public void ParseBooriaText_RejectsMoreThanWeavingColorLimit()
    {
        Assert.Throws<FormatException>(() =>
            CarpetPaletteFileParser.ParseBooriaText("BOORIA_Palette\n257\n"));
    }
}
