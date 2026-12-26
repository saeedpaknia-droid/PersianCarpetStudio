using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPrintLayoutTests
{
    [Fact]
    public void Plan_ProducesSinglePageForMapThatFitsAtActualKnotScale()
    {
        var result = CarpetPrintLayout.Plan(80, 100,
            new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                MarginMillimeters = 10,
                OverlapMillimeters = 5,
                ScalePercent = 100
            });

        Assert.Equal(1, result.Columns);
        Assert.Equal(1, result.Rows);
        Assert.Single(result.Tiles);
        Assert.Equal(80, result.Tiles[0].WidthKnots);
        Assert.Equal(100, result.Tiles[0].HeightKnots);
        Assert.Equal(70d / 35 * 80, result.Tiles[0].PhysicalWidthMillimeters, 6);
    }

    [Fact]
    public void Plan_TilesLargeMapWithConfiguredOverlap()
    {
        var result = CarpetPrintLayout.Plan(300, 400,
            new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                MarginMillimeters = 10,
                OverlapMillimeters = 10,
                ScalePercent = 100
            });

        Assert.True(result.Columns > 1);
        Assert.True(result.Rows > 1);
        Assert.Equal(result.Columns * result.Rows, result.Tiles.Count);
        Assert.Equal(1, result.Tiles[0].PageNumber);
        Assert.Equal(2, result.Tiles[1].PageNumber);
        Assert.True(result.Tiles[1].StartX < result.Tiles[0].WidthKnots);
        Assert.True(result.Tiles[result.Columns].StartY < result.Tiles[0].HeightKnots);
    }

    [Fact]
    public void Plan_LandscapeChangesAvailableKnotCapacity()
    {
        var density = new CarpetDensity(35, 35);
        var portrait = CarpetPrintLayout.Plan(200, 200, density,
            new CarpetPrintLayoutOptions { Landscape = false });
        var landscape = CarpetPrintLayout.Plan(200, 200, density,
            new CarpetPrintLayoutOptions { Landscape = true });

        Assert.Equal(portrait.Columns, landscape.Rows);
        Assert.Equal(portrait.Rows, landscape.Columns);
    }

    [Fact]
    public void Plan_UsesIndependentBooraStylePageMargins()
    {
        var result = CarpetPrintLayout.Plan(100, 126,
            new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                TopMarginMillimeters = 10.2,
                BottomMarginMillimeters = 5,
                LeftMarginMillimeters = 5,
                RightMarginMillimeters = 5,
                OverlapMillimeters = 5,
                ScalePercent = 100
            });

        Assert.Single(result.Tiles);
        Assert.Equal(100, result.Tiles[0].WidthKnots);
        Assert.Equal(126, result.Tiles[0].HeightKnots);
    }

    [Fact]
    public void Plan_ReservesVerticalSpaceForPageFurniture()
    {
        var result = CarpetPrintLayout.Plan(100, 400,
            new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                TopMarginMillimeters = 10.2,
                BottomMarginMillimeters = 5,
                OverlapMillimeters = 5,
                ScalePercent = 100
            });

        Assert.All(result.Tiles, tile => Assert.True(
            tile.PhysicalHeightMillimeters <= 297 - 10.2 - 5 - 28));
    }

    [Fact]
    public void Plan_RejectsMarginsThatConsumePrintableArea()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions
            {
                LeftMarginMillimeters = 110,
                RightMarginMillimeters = 100
            }));
    }

    [Fact]
    public void Plan_RejectsInvalidScaleAndOverlap()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions { ScalePercent = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions { OverlapMillimeters = 500 }));
    }

    [Fact]
    public void Plan_RejectsScaleWhereEvenOneKnotCannotFitOnPaper()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            1, 1, new CarpetDensity(1, 1),
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 100,
                PaperHeightMillimeters = 100,
                MarginMillimeters = 10,
                ScalePercent = 100
            }));
    }

    [Fact]
    public void Plan_ActualOverlapNeverFallsBelowConfiguredMillimeters()
    {
        const double requestedOverlap = 5;
        var density = new CarpetDensity(35, 35);
        var result = CarpetPrintLayout.Plan(300, 400, density,
            new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                MarginMillimeters = 10,
                OverlapMillimeters = requestedOverlap,
                ScalePercent = 100
            });

        var horizontalOverlap = (result.Tiles[0].WidthKnots - result.Tiles[1].StartX)
            * result.KnotWidthMillimeters;
        var verticalOverlap = (result.Tiles[0].HeightKnots - result.Tiles[result.Columns].StartY)
            * result.KnotHeightMillimeters;

        Assert.True(horizontalOverlap >= requestedOverlap);
        Assert.True(verticalOverlap >= requestedOverlap);
    }

    [Fact]
    public void Plan_RejectsDensityOutsideSupportedPageCoordinateRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(1e308, 1e308),
            new CarpetPrintLayoutOptions()));
    }

    [Fact]
    public void Plan_CoversEveryKnotAcrossTilesWithoutLeavingMapBounds()
    {
        var options = new CarpetPrintLayoutOptions
        {
            PaperWidthMillimeters = 100,
            PaperHeightMillimeters = 120,
            MarginMillimeters = 5,
            OverlapMillimeters = 3,
            ScalePercent = 100
        };

        for (var width = 1; width <= 90; width += 7)
        for (var height = 1; height <= 75; height += 9)
        {
            var result = CarpetPrintLayout.Plan(width, height,
                new CarpetDensity(35, 35), options);
            var covered = new bool[height, width];

            foreach (var tile in result.Tiles)
            {
                Assert.True(tile.StartX >= 0 && tile.StartY >= 0);
                Assert.True(tile.WidthKnots > 0 && tile.HeightKnots > 0);
                Assert.True(tile.StartX + tile.WidthKnots <= width);
                Assert.True(tile.StartY + tile.HeightKnots <= height);

                for (var y = tile.StartY; y < tile.StartY + tile.HeightKnots; y++)
                for (var x = tile.StartX; x < tile.StartX + tile.WidthKnots; x++)
                    covered[y, x] = true;
            }

            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                Assert.True(covered[y, x],
                    $"Knot ({x}, {y}) is missing from the print plan for {width}x{height}.");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Plan_ReservesPointPaperPaddingInsidePrintableBounds(bool landscape)
    {
        const double leftPadding = 4.4;
        const double topPadding = 2.2;
        var options = new CarpetPrintLayoutOptions
        {
            PaperWidthMillimeters = 210,
            PaperHeightMillimeters = 297,
            TopMarginMillimeters = 10.2,
            BottomMarginMillimeters = 5,
            LeftMarginMillimeters = 5,
            RightMarginMillimeters = 5,
            OverlapMillimeters = 5,
            ScalePercent = 100,
            Landscape = landscape,
            MapLeftPaddingMillimeters = leftPadding,
            MapTopPaddingMillimeters = topPadding
        };

        var result = CarpetPrintLayout.Plan(400, 500,
            new CarpetDensity(35, 35), options);
        var orientedWidth = landscape ? options.PaperHeightMillimeters : options.PaperWidthMillimeters;
        var orientedHeight = landscape ? options.PaperWidthMillimeters : options.PaperHeightMillimeters;
        var printableWidth = orientedWidth - options.EffectiveLeftMarginMillimeters -
            options.EffectiveRightMarginMillimeters;
        var printableHeight = orientedHeight - options.EffectiveTopMarginMillimeters -
            options.EffectiveBottomMarginMillimeters - 28;

        Assert.All(result.Tiles, tile =>
        {
            Assert.True(tile.PhysicalWidthMillimeters + leftPadding <= printableWidth + 1e-9);
            Assert.True(tile.PhysicalHeightMillimeters + topPadding <= printableHeight + 1e-9);
        });
    }

    [Fact]
    public void Plan_RejectsNegativePointPaperPadding()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions { MapLeftPaddingMillimeters = -0.1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPrintLayout.Plan(
            10, 10, new CarpetDensity(35, 35),
            new CarpetPrintLayoutOptions { MapTopPaddingMillimeters = double.NaN }));
    }

}
