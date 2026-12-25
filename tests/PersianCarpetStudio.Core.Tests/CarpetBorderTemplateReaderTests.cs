using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetBorderTemplateReaderTests
{
    [Fact]
    public void ParseBooriaText_ImportsIndexedBorderMetadata()
    {
        const string text = """
            [Count]
            Count=2
            [0]
            ColorIndex=0
            Width=10
            Height=12
            Rest=1
            Transparency=0
            TransIdx=0
            TransColor=0
            [1]
            ColorIndex=99
            Width=8
            Height=9
            Rest=0
            Transparency=1
            TransIdx=7
            TransColor=8438004
            """;

        var result = CarpetBorderTemplateReader.ParseBooriaText(text);

        Assert.Equal(2, result.Entries.Count);
        Assert.Equal(99, result.Entries[1].ColorIndex);
        Assert.True(result.Entries[1].TransparencyEnabled);
        Assert.Equal(8438004u, result.Entries[1].TransparencyColor);
    }

    [Fact]
    public void ToBooriaText_RoundTripsBorderMetadata()
    {
        var template = new CarpetBorderTemplate(
        [
            new CarpetBorderTemplateEntry(0, 10, 10, 0, false, 0, 0),
            new CarpetBorderTemplateEntry(99, 8, 9, 2, true, 7, 8438004)
        ]);

        var parsed = CarpetBorderTemplateReader.ParseBooriaText(
            CarpetBorderTemplateReader.ToBooriaText(template));

        Assert.Equal(template, parsed);
        Assert.Equal(template.Entries, parsed.Entries);
    }

    [Fact]
    public void ParseBooriaText_RejectsMissingEntrySections()
    {
        const string text = """
            [Count]
            Count=1
            """;

        Assert.Throws<FormatException>(() => CarpetBorderTemplateReader.ParseBooriaText(text));
    }
}
