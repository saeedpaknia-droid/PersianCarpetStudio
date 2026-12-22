using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class SmartCarpetResizerTests
{
    private static CarpetDocument CreateDocument(KnotGrid grid, params CarpetRegion[] regions) =>
        new("smart-resize-test", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(30, 28), regions);

    [Fact]
    public void Resize_RepeatPatternTilesTheOriginalRegion()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Border", CarpetRegionKind.Border, 0, 0, 2, 1, RegionResizePolicy.RepeatPattern));
        var result = SmartCarpetResizer.Resize(document, 4, 1);
        Assert.Equal(new[] { 0, 1, 0, 1 }, result.Grid.ToArray());
    }

    [Fact]
    public void Resize_RepeatAlongLongAxis_RepeatsHorizontalBorderWithoutTilingThickness()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1); grid.SetColorIndex(2, 0, 0);
        grid.SetColorIndex(0, 1, 1); grid.SetColorIndex(1, 1, 1); grid.SetColorIndex(2, 1, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Top border", CarpetRegionKind.Border, 0, 0, 3, 2, RegionResizePolicy.RepeatAlongLongAxis));

        var result = SmartCarpetResizer.Resize(document, 6, 4);

        Assert.Equal(new[]
        {
            0, 1, 0, 0, 1, 0,
            0, 1, 0, 0, 1, 0,
            1, 1, 0, 1, 1, 0,
            1, 1, 0, 1, 1, 0
        }, result.Grid.ToArray());
    }

    [Fact]
    public void Resize_RepeatAlongLongAxis_RepeatsVerticalBorderAlongHeight()
    {
        var grid = new KnotGrid(2, 3);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1); grid.SetColorIndex(1, 1, 0);
        grid.SetColorIndex(0, 2, 0); grid.SetColorIndex(1, 2, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Left border", CarpetRegionKind.Border, 0, 0, 2, 3, RegionResizePolicy.RepeatAlongLongAxis));

        var result = SmartCarpetResizer.Resize(document, 4, 6);

        Assert.Equal(new[]
        {
            0, 0, 1, 1,
            1, 1, 0, 0,
            0, 0, 0, 0,
            0, 0, 1, 1,
            1, 1, 0, 0,
            0, 0, 0, 0
        }, result.Grid.ToArray());
    }

    [Fact]
    public void Resize_PreserveAspectKeepsBaseMapAroundCenteredMotif()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1); grid.SetColorIndex(1, 1, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 2, 2, RegionResizePolicy.PreserveAspect));

        var result = SmartCarpetResizer.Resize(document, 4, 2);

        // The two unused side columns retain their nearest-neighbor base-map colors.
        Assert.Equal(new[] { 0, 0, 1, 1, 1, 1, 0, 0 }, result.Grid.ToArray());
    }

    [Fact]
    public void Resize_LeavesIndependentRegionOnStandardResizeMapping()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Custom", CarpetRegionKind.Custom, 0, 0, 2, 1, RegionResizePolicy.Independent));
        var result = SmartCarpetResizer.Resize(document, 4, 1);
        Assert.Equal(new[] { 0, 0, 1, 1 }, result.Grid.ToArray());
    }

    [Fact]
    public void FindResizeConflicts_ReportsOverlappingActiveRegions()
    {
        var first = new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 6, 6, RegionResizePolicy.PreserveAspect);
        var second = new CarpetRegion("Motif", CarpetRegionKind.Motif, 5, 5, 4, 4, RegionResizePolicy.FitToBounds);
        var independent = new CarpetRegion("Guide", CarpetRegionKind.Custom, 1, 1, 2, 2, RegionResizePolicy.Independent);
        var conflict = Assert.Single(SmartCarpetResizer.FindResizeConflicts([first, second, independent]));
        Assert.Same(first, conflict.First);
        Assert.Same(second, conflict.Second);
    }

    [Fact]
    public void Resize_RejectsDisjointRegionsThatCollapseOntoSameTargetKnot()
    {
        var grid = new KnotGrid(10, 2);
        var document = CreateDocument(grid,
            new CarpetRegion("First border", CarpetRegionKind.Border, 0, 0, 1, 2, RegionResizePolicy.FitToBounds),
            new CarpetRegion("Second border", CarpetRegionKind.Border, 1, 0, 1, 2, RegionResizePolicy.FitToBounds));

        var error = Assert.Throws<InvalidOperationException>(() => SmartCarpetResizer.Resize(document, 1, 2));

        Assert.Contains("First border", error.Message);
        Assert.Contains("Second border", error.Message);
    }


    [Fact]
    public void Resize_FieldCanContainMedallionAndDoesNotOverwriteProtectedRegion()
    {
        var grid = new KnotGrid(4, 4);
        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++)
            grid.SetColorIndex(x, y, 0);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(2, 1, 1);
        grid.SetColorIndex(1, 2, 1);
        grid.SetColorIndex(2, 2, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Whole field", CarpetRegionKind.Field, 0, 0, 4, 4, RegionResizePolicy.FitToBounds),
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 1, 1, 2, 2, RegionResizePolicy.PreserveAspect));

        var conflicts = SmartCarpetResizer.FindResizeConflicts(document.Regions);
        var result = SmartCarpetResizer.Resize(document, 8, 8);

        Assert.Empty(conflicts);
        // The foreground medallion is still applied, and its region metadata remains.
        Assert.Equal(1, result.Grid.GetColorIndex(2, 2));
        Assert.Equal(1, result.Grid.GetColorIndex(5, 5));
        Assert.Equal(2, result.Regions.Count);
    }

    [Fact]
    public void Resize_OverlappingFieldAndMotifDoesNotReportForegroundBackgroundConflict()
    {
        var grid = new KnotGrid(6, 6);
        var field = new CarpetRegion("Field", CarpetRegionKind.Field, 0, 0, 6, 6, RegionResizePolicy.FitToBounds);
        var motif = new CarpetRegion("Motif", CarpetRegionKind.Motif, 2, 2, 2, 2, RegionResizePolicy.PreserveAspect);

        Assert.Empty(SmartCarpetResizer.FindResizeConflicts([field, motif]));
    }

    [Fact]
    public void Resize_RejectsOverlappingActiveRegionsInsteadOfSilentlyOverwriting()
    {
        var grid = new KnotGrid(8, 8);
        var document = CreateDocument(grid,
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 6, 6, RegionResizePolicy.PreserveAspect),
            new CarpetRegion("Motif", CarpetRegionKind.Motif, 5, 5, 3, 3, RegionResizePolicy.FitToBounds));
        var error = Assert.Throws<InvalidOperationException>(() => SmartCarpetResizer.Resize(document, 16, 16));
        Assert.Contains("Medallion", error.Message);
        Assert.Contains("Motif", error.Message);
    }

    [Fact]
    public void Resize_FitToBoundsScalesRegionAcrossBothAxesWithoutCreatingPaletteColors()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(1, 0, 0); grid.SetColorIndex(2, 0, 1);
        grid.SetColorIndex(1, 1, 1); grid.SetColorIndex(2, 1, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Motif", CarpetRegionKind.Motif, 1, 0, 2, 2, RegionResizePolicy.FitToBounds));

        var result = SmartCarpetResizer.Resize(document, 8, 4);

        Assert.Equal(new[]
        {
            0, 0, 0, 0, 1, 1, 0, 0,
            0, 0, 0, 0, 1, 1, 0, 0,
            0, 0, 1, 1, 0, 0, 0, 0,
            0, 0, 1, 1, 0, 0, 0, 0
        }, result.Grid.ToArray());
        Assert.All(result.Grid.ToArray(), index => Assert.InRange(index, 0, 1));
        var resizedRegion = Assert.Single(result.Regions);
        Assert.Equal((2, 0, 4, 4),
            (resizedRegion.X, resizedRegion.Y, resizedRegion.Width, resizedRegion.Height));
    }
    
    [Fact]
    public void Resize_RepeatAlongLongAxis_HandlesWideAndShallowTarget()
    {
        var grid = new KnotGrid(4, 2);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 1); grid.SetColorIndex(3, 0, 0);
        grid.SetColorIndex(0, 1, 1); grid.SetColorIndex(1, 1, 0);
        grid.SetColorIndex(2, 1, 0); grid.SetColorIndex(3, 1, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Top border", CarpetRegionKind.Border, 0, 0, 4, 2, RegionResizePolicy.RepeatAlongLongAxis));

        var result = SmartCarpetResizer.Resize(document, 8, 1);

        Assert.Equal(new[] { 0, 1, 1, 0, 0, 1, 1, 0 }, result.Grid.ToArray());
        Assert.Single(result.Regions).ValidateAgainst(result.Grid);
    }

    [Fact]
    public void Resize_RepeatAlongLongAxis_HandlesNarrowAndTallTarget()
    {
        var grid = new KnotGrid(2, 4);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1); grid.SetColorIndex(1, 1, 0);
        grid.SetColorIndex(0, 2, 1); grid.SetColorIndex(1, 2, 1);
        grid.SetColorIndex(0, 3, 0); grid.SetColorIndex(1, 3, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Left border", CarpetRegionKind.Border, 0, 0, 2, 4, RegionResizePolicy.RepeatAlongLongAxis));

        var result = SmartCarpetResizer.Resize(document, 1, 8);

        Assert.Equal(new[] { 0, 1, 1, 0, 0, 1, 1, 0 }, result.Grid.ToArray());
        Assert.Single(result.Regions).ValidateAgainst(result.Grid);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(4, 0)]
    [InlineData(-1, 4)]
    [InlineData(4, -1)]
    public void Resize_RejectsNonPositiveTargetDimensions(int width, int height)
    {
        var grid = new KnotGrid(2, 2);
        var document = CreateDocument(grid);

        Assert.Throws<ArgumentOutOfRangeException>(() => SmartCarpetResizer.Resize(document, width, height));
    }

    [Fact]
    public void Resize_PreservesPhysicalSizeAndPaletteIndicesWhenRequested()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(1, 1, 0);
        var document = CreateDocument(grid,
            new CarpetRegion("Medallion", CarpetRegionKind.Medallion, 0, 0, 2, 2, RegionResizePolicy.PreserveAspect));

        var result = SmartCarpetResizer.Resize(document, 4, 6, preservePhysicalSize: true);

        Assert.Equal(60, result.Density.Horizontal);
        Assert.Equal(84, result.Density.Vertical);
        Assert.All(result.Grid.ToArray(), index => Assert.InRange(index, 0, 1));
        Assert.Single(result.Regions).ValidateAgainst(result.Grid);
    }

    [Fact]
    public void Resize_FieldDoesNotOverwriteIndependentForegroundRegion()
    {
        var grid = new KnotGrid(4, 4);
        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++)
            grid.SetColorIndex(x, y, 0);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(2, 1, 1);
        grid.SetColorIndex(1, 2, 1);
        grid.SetColorIndex(2, 2, 1);
        var document = CreateDocument(grid,
            new CarpetRegion("Whole field", CarpetRegionKind.Field, 0, 0, 4, 4, RegionResizePolicy.FitToBounds),
            new CarpetRegion("Independent detail", CarpetRegionKind.Custom, 1, 1, 2, 2, RegionResizePolicy.Independent));

        var result = SmartCarpetResizer.Resize(document, 8, 8);

        Assert.Equal(1, result.Grid.GetColorIndex(2, 2));
        Assert.Equal(1, result.Grid.GetColorIndex(5, 5));
        Assert.Equal(2, result.Regions.Count);
        Assert.All(result.Regions, region => region.ValidateAgainst(result.Grid));
    }


    [Fact]
    public void Resize_OddTargetDimensionsKeepRegionMetadataAlignedWithScaledBounds()
    {
        var grid = new KnotGrid(7, 5);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, (x + y) % 2);
        var document = CreateDocument(grid,
            new CarpetRegion("Central motif", CarpetRegionKind.Motif, 2, 1, 3, 2,
                RegionResizePolicy.FitToBounds));

        var result = SmartCarpetResizer.Resize(document, 11, 8);

        var region = Assert.Single(result.Regions);
        Assert.Equal((3, 2, 5, 3), (region.X, region.Y, region.Width, region.Height));
        region.ValidateAgainst(result.Grid);
        Assert.All(result.Grid.ToArray(), index => Assert.InRange(index, 0, 1));
    }

}
