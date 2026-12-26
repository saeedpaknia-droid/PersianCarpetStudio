using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetVintageEffectTests
{
    [Fact]
    public void Apply_PreservesKnotIndicesGeometryRegionsAndYarnData()
    {
        var grid = new KnotGrid(3, 2);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(2, 0, 0);
        grid.SetColorIndex(0, 1, 1);
        grid.SetColorIndex(1, 1, 1);
        grid.SetColorIndex(2, 1, 0);
        var palette = new CarpetPalette([
            new PaletteColor(30, 70, 120, 255),
            new PaletteColor(190, 160, 90, 180)
        ]);
        var region = new CarpetRegion("Medallion", CarpetRegionKind.Medallion,
            1, 0, 2, 2, RegionResizePolicy.PreserveAspect);
        var profile = new YarnMaterialProfile("Wool", 2.5, 1200, 10, 0);
        var source = new CarpetDocument("vintage", grid, palette,
            new CarpetDensity(30, 28), [region],
            new Dictionary<int, YarnMaterialProfile> { [0] = profile });

        var result = CarpetVintageEffect.Apply(source,
            new CarpetVintageOptions(Intensity: 0.8, Warmth: 0.5, Fade: 0.1));

        Assert.Equal(source.Grid.ToArray(), result.Document.Grid.ToArray());
        Assert.Same(source.Grid, result.Document.Grid);
        Assert.Equal(source.Palette.Count, result.Document.Palette.Count);
        Assert.Equal(source.Regions, result.Document.Regions);
        Assert.Equal(source.Density, result.Document.Density);
        Assert.Equal(source.YarnProfiles[0], result.Document.YarnProfiles[0]);
        Assert.Equal(30, source.Palette[0].Red);
        Assert.Equal(2, result.ChangedPaletteColors);
        Assert.Equal(6, result.AffectedKnotCount);
        Assert.All(Enumerable.Range(0, source.Palette.Count), index =>
            Assert.Equal(source.Palette[index].Alpha, result.Document.Palette[index].Alpha));
    }

    [Fact]
    public void Apply_ZeroSettingsReturnOriginalPaletteColors()
    {
        var palette = new CarpetPalette([
            new PaletteColor(10, 80, 200, 77),
            new PaletteColor(250, 240, 230)
        ]);
        var source = new CarpetDocument("identity", new KnotGrid(2, 1, 0),
            palette, new CarpetDensity(30, 30));

        var result = CarpetVintageEffect.Apply(source,
            new CarpetVintageOptions(0, 0, 0));

        Assert.Equal(palette.ToArray(), result.Document.Palette.ToArray());
        Assert.Equal(0, result.ChangedPaletteColors);
        Assert.Equal(0, result.AffectedKnotCount);
    }

    [Fact]
    public void Apply_WarmthMovesNeutralColorTowardAmber()
    {
        var source = new CarpetDocument("warmth", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(100, 100, 100)]),
            new CarpetDensity(30, 30));

        var result = CarpetVintageEffect.Apply(source,
            new CarpetVintageOptions(0, 1, 0));
        var color = result.Document.Palette[0];

        Assert.True(color.Red > 100);
        Assert.True(color.Green > 100);
        Assert.True(color.Blue < 100);
    }

    [Theory]
    [InlineData(-0.01, 0, 0)]
    [InlineData(1.01, 0, 0)]
    [InlineData(0, -1.01, 0)]
    [InlineData(0, 1.01, 0)]
    [InlineData(0, 0, -0.01)]
    [InlineData(0, 0, 0.51)]
    public void Apply_RejectsOutOfRangeOptions(double intensity, double warmth, double fade)
    {
        var source = new CarpetDocument("invalid", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 30));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetVintageEffect.Apply(source,
                new CarpetVintageOptions(intensity, warmth, fade)));
    }

    [Fact]
    public void Apply_RejectsNonFiniteOptions()
    {
        var source = new CarpetDocument("invalid", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]),
            new CarpetDensity(30, 30));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetVintageEffect.Apply(source,
                new CarpetVintageOptions(double.NaN, 0, 0)));
    }
}
