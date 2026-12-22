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
    public void Suggest_CornerConfidenceUsesKnotArrangementNotOnlyColorHistogram()
    {
        var grid = new KnotGrid(100, 80);
        const int cornerWidth = 20;
        const int cornerHeight = 16;

        // Checkerboard corners and vertical-stripe corners have the same 50/50
        // color histogram, but their knot arrangements are materially different.
        for (var y = 0; y < cornerHeight; y++)
        for (var x = 0; x < cornerWidth; x++)
        {
            var checker = (x + y) % 2;
            var stripes = x % 2;
            grid.SetColorIndex(x, y, checker);
            grid.SetColorIndex(80 + x, y, stripes);
            grid.SetColorIndex(x, 64 + y, stripes);
            grid.SetColorIndex(80 + x, 64 + y, checker);
        }

        var document = new CarpetDocument("corner-patterns", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30));

        var cornerSuggestions = CarpetRegionDetector.Suggest(document)
            .Where(item => item.Region.Kind == CarpetRegionKind.Corner)
            .ToArray();

        Assert.Equal(4, cornerSuggestions.Length);
        Assert.All(cornerSuggestions, item => Assert.True(item.Confidence < 0.8,
            $"Unexpectedly high corner confidence: {item.Confidence:P0}"));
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
