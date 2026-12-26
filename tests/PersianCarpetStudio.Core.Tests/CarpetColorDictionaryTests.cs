using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetColorDictionaryTests
{
    [Fact]
    public void ParseBooriaText_ImportsNamedColorEntries()
    {
        const string text = "BOORIA_COLOR_DICTIONARY\n3\n255 0 0 Red\n0 255 0 Green\n0 0 255 Blue\n";

        var dictionary = CarpetColorDictionary.ParseBooriaText(text);

        Assert.Equal(3, dictionary.Entries.Count);
        Assert.Equal("Green", dictionary.Entries[1].Name);
        Assert.Equal(new PaletteColor(0, 0, 255), dictionary.Entries[2].Color);
    }

    [Fact]
    public void FindNearest_UsesPerceptualColorDistance()
    {
        var dictionary = CarpetColorDictionary.ParseBooriaText(
            "BOORIA_COLOR_DICTIONARY\n2\n255 0 0 Red\n0 0 255 Blue\n");

        var match = dictionary.FindNearest(new PaletteColor(245, 20, 10));

        Assert.Equal("Red", match.Name);
    }

    [Fact]
    public void ToBooriaText_RoundTripsNamesAndRgbColors()
    {
        var source = new CarpetColorDictionary(
        [
            new CarpetNamedColor("Persian Red", new PaletteColor(190, 25, 45)),
            new CarpetNamedColor("Deep Blue", new PaletteColor(20, 40, 100))
        ]);

        var parsed = CarpetColorDictionary.ParseBooriaText(source.ToBooriaText());

        Assert.Equal(source.Entries.ToArray(), parsed.Entries.ToArray());
    }

    [Fact]
    public void ParseBooriaText_RejectsMismatchedEntryCount()
    {
        Assert.Throws<FormatException>(() =>
            CarpetColorDictionary.ParseBooriaText("BOORIA_COLOR_DICTIONARY\n2\n0 0 0 Black\n"));
    }
}
