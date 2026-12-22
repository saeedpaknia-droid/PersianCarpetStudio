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
    public void Suggest_BorderConfidenceRewardsEdgeBandsDistinctFromCarpetField()
    {
        var grid = new KnotGrid(100, 80);
        const int edge = 4;
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            if (x < edge || x >= grid.Width - edge || y < edge || y >= grid.Height - edge)
                grid.SetColorIndex(x, y, 1);
        }

        var document = new CarpetDocument("border-test", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30));

        var borders = CarpetRegionDetector.Suggest(document)
            .Where(item => item.Region.Kind == CarpetRegionKind.Border)
            .ToArray();

        Assert.Equal(4, borders.Length);
        Assert.All(borders, item => Assert.True(item.Confidence > 0.9,
            $"Expected a strong edge-band score, got {item.Confidence:P0}: {item.Evidence}"));
        Assert.All(borders, item => Assert.Contains("contrast against inner band", item.Evidence));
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
    public void Suggest_MedallionConfidenceRewardsSymmetricDistinctCenter()
    {
        var symmetric = CreateMedallionFixture(asymmetric: false);
        var asymmetric = CreateMedallionFixture(asymmetric: true);

        var symmetricScore = CarpetRegionDetector.Suggest(symmetric)
            .Single(item => item.Region.Kind == CarpetRegionKind.Medallion).Confidence;
        var asymmetricScore = CarpetRegionDetector.Suggest(asymmetric)
            .Single(item => item.Region.Kind == CarpetRegionKind.Medallion).Confidence;

        Assert.True(symmetricScore > asymmetricScore,
            $"Expected symmetric center score {symmetricScore:P0} to exceed asymmetric score {asymmetricScore:P0}.");
    }

    [Fact]
    public void Suggest_RefinesMedallionBoundsAroundConnectedForegroundMotif()
    {
        var document = CreateMedallionFixture(asymmetric: false);

        var region = CarpetRegionDetector.Suggest(document)
            .Single(item => item.Region.Kind == CarpetRegionKind.Medallion).Region;

        Assert.True(region.Width < 40, $"Expected a tighter width than the fixed center window, got {region.Width}.");
        Assert.True(region.Height < 32, $"Expected a tighter height than the fixed center window, got {region.Height}.");
        Assert.True(region.X > 0 && region.Y > 0);
        region.ValidateAgainst(document.Grid);
    }

    [Fact]
    public void Suggest_ConnectsDiagonalMedallionKnotsWhenRefiningBounds()
    {
        var grid = new KnotGrid(100, 80);
        // A diagonal chain inside the central search window represents a common
        // stylized carpet motif whose knots touch at their corners.
        for (var offset = 0; offset < 20; offset++)
        {
            grid.SetColorIndex(40 + offset, 29 + offset, 1);
            grid.SetColorIndex(41 + offset, 29 + offset, 1);
        }

        var document = new CarpetDocument("diagonal-medallion", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30));

        var suggestion = CarpetRegionDetector.Suggest(document)
            .Single(item => item.Region.Kind == CarpetRegionKind.Medallion);

        Assert.Contains("connected motif coherence: 100%", suggestion.Evidence);
        Assert.True(suggestion.Region.Width < 40);
        Assert.True(suggestion.Region.Height < 32);
        suggestion.Region.ValidateAgainst(grid);
    }

    [Fact]
    public void Suggest_MedallionEvidenceIncludesConnectedMotifShapeCue()
    {
        var document = CreateMedallionFixture(asymmetric: false);

        var suggestion = CarpetRegionDetector.Suggest(document)
            .Single(item => item.Region.Kind == CarpetRegionKind.Medallion);

        Assert.Contains("connected motif coherence", suggestion.Evidence);
        Assert.InRange(suggestion.Confidence, 0, 1);
    }

    private static CarpetDocument CreateMedallionFixture(bool asymmetric)
    {
        var grid = new KnotGrid(100, 80);
        const int left = 30;
        const int top = 24;
        const int width = 40;
        const int height = 32;

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var dx = Math.Abs(2 * x - (width - 1));
            var dy = Math.Abs(2 * y - (height - 1));
            var inside = dx + dy <= 18;
            if (inside) grid.SetColorIndex(left + x, top + y, 1);
        }

        if (asymmetric)
        {
            // Keep the same number of accent knots but move them into one quadrant.
            var moved = 0;
            for (var y = 0; y < height && moved < 190; y++)
            for (var x = 0; x < width && moved < 190; x++)
            {
                if (grid.GetColorIndex(left + x, top + y) != 1) continue;
                grid.SetColorIndex(left + x, top + y, 0);
                moved++;
            }
            for (var y = 0; y < height && moved > 0; y++)
            for (var x = 0; x < width && moved > 0; x++)
            {
                if (grid.GetColorIndex(left + x, top + y) != 0) continue;
                if (x < width / 2 || y < height / 2) continue;
                grid.SetColorIndex(left + x, top + y, 1);
                moved--;
            }
        }

        return new CarpetDocument("medallion-test", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30));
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
