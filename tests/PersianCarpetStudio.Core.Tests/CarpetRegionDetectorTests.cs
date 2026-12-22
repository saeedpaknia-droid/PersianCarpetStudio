using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetRegionDetectorTests
{
    [Fact]
    public void Suggest_ReturnsBoundedMedallionCornerAndBorderCandidates()
    {
        var grid = new KnotGrid(100, 80);
        grid.SetColorIndex(50, 40, 1);
        var document = new CarpetDocument("test", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]), new CarpetDensity(30, 30));

        var suggestions = CarpetRegionDetector.Suggest(document);

        Assert.Equal(9, suggestions.Count);
        Assert.Contains(suggestions, item => item.Region.Kind == CarpetRegionKind.Medallion);
        Assert.Equal(4, suggestions.Count(item => item.Region.Kind == CarpetRegionKind.Corner));
        Assert.Equal(4, suggestions.Count(item => item.Region.Kind == CarpetRegionKind.Border));
        Assert.All(suggestions, item =>
        {
            item.Region.ValidateAgainst(grid);
            Assert.InRange(item.Confidence, 0, 1);
        });
    }

    [Fact]
    public void Suggest_ProposesNonOverlappingRegionsThatCanBeEnabledTogether()
    {
        var grid = new KnotGrid(100, 80);
        grid.SetColorIndex(50, 40, 1);
        var document = new CarpetDocument("test", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]), new CarpetDensity(30, 30));

        var suggestions = CarpetRegionDetector.Suggest(document);

        for (var i = 0; i < suggestions.Count; i++)
        for (var j = i + 1; j < suggestions.Count; j++)
            Assert.False(suggestions[i].Region.Intersects(suggestions[j].Region),
                $"{suggestions[i].Region.Name} overlaps {suggestions[j].Region.Name}");
    }

    [Fact]
    public void Suggest_IsEmptyWhenMapHasOnlyOneColor()
    {
        var grid = new KnotGrid(80, 60);
        var document = new CarpetDocument("blank", grid,
            new CarpetPalette([new PaletteColor(0,0,0)]), new CarpetDensity(30, 30));
        Assert.Empty(CarpetRegionDetector.Suggest(document));
    }

    [Fact]
    public void Suggest_IsEmptyForMapsTooSmallForReliableRegions()
    {
        var grid = new KnotGrid(8, 8);
        var document = new CarpetDocument("small", grid,
            new CarpetPalette([new PaletteColor(0,0,0)]), new CarpetDensity(30, 30));
        Assert.Empty(CarpetRegionDetector.Suggest(document));
    }
}
