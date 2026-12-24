using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMapConverterTests
{
    [Fact]
    public void Convert_ReducesColorsToRequestedPaletteLimit()
    {
        var colors = Enumerable.Range(0, 16)
            .Select(i => new PaletteColor((byte)(i * 16), (byte)(255 - i * 16), (byte)(i * 8)))
            .ToArray();
        var grid = new KnotGrid(16, 1);
        for (var x = 0; x < 16; x++) grid.SetColorIndex(x, 0, x);
        var source = new CarpetDocument("photo", grid, new CarpetPalette(colors), new CarpetDensity(30, 30));

        var result = CarpetMapConverter.Convert(source, 32, 2, 4);

        Assert.Equal(32, result.Grid.Width);
        Assert.Equal(2, result.Grid.Height);
        Assert.InRange(result.Palette.Count, 1, 4);
        Assert.All(result.Grid.ToArray(), index => Assert.InRange(index, 0, result.Palette.Count - 1));
    }

    [Fact]
    public void Convert_ReducesSourceImagePaletteAbove256ColorsWithoutRejectingImport()
    {
        var colors = Enumerable.Range(0, 300)
            .Select(index => new PaletteColor((byte)(index % 256), (byte)(index / 256), 17))
            .ToArray();
        var grid = new KnotGrid(300, 1);
        for (var x = 0; x < 300; x++) grid.SetColorIndex(x, 0, x);
        var source = new CarpetDocument("high-color source image", grid,
            new CarpetPalette(colors), new CarpetDensity(30, 30));

        var result = CarpetMapConverter.Convert(source, 300, 1, 16);

        Assert.Equal(300, source.Palette.Count);
        Assert.InRange(result.Palette.Count, 1, 16);
        Assert.All(result.Grid.ToArray(),
            index => Assert.InRange(index, 0, result.Palette.Count - 1));
    }

    [Fact]
    public void Convert_PreservesExactColorsWhenAlreadyWithinLimit()
    {
        var palette = new CarpetPalette([new PaletteColor(10,20,30), new PaletteColor(200,210,220)]);
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(0, 0, 0);
        grid.SetColorIndex(1, 0, 1);
        var source = new CarpetDocument("exact", grid, palette, new CarpetDensity(30, 30));

        var result = CarpetMapConverter.Convert(source, 2, 1, 2);

        Assert.Equal(palette.ToArray(), result.Palette.ToArray());
        Assert.Equal(new[] { 0, 1 }, result.Grid.ToArray());
    }

    [Fact]
    public void Convert_RejectsInvalidPaletteLimitAndDimensions()
    {
        var source = new CarpetDocument("small", new KnotGrid(2, 2),
            new CarpetPalette([new PaletteColor(0,0,0)]), new CarpetDensity(30, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMapConverter.Convert(source, 2, 2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetMapConverter.Convert(source, 0, 2, 8));
    }

    [Fact]
    public void Convert_ResetsPerColorProfilesWhenSourceColorsAreMerged()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 1);
        var source = new CarpetDocument("merged", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [0] = new YarnMaterialProfile("Wool", 10),
                [1] = new YarnMaterialProfile("Silk", 12)
            });

        var result = CarpetMapConverter.Convert(source, 2, 1, 1);

        Assert.Single(result.Palette.ToArray());
        Assert.Empty(result.YarnProfiles);
    }


    [Fact]
    public void Convert_RemapsProfilesWhenUnusedPaletteEntriesAreCompacted()
    {
        var grid = new KnotGrid(2, 1);
        grid.SetColorIndex(1, 0, 2);
        var profile = new YarnMaterialProfile("Silk", 20);
        var source = new CarpetDocument("sparse", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(10,10,10), new PaletteColor(20,20,20)]),
            new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile>
            {
                [1] = new YarnMaterialProfile("Unused", 5),
                [2] = profile
            });

        var result = CarpetMapConverter.Convert(source, 2, 1, 4);

        Assert.Equal(2, result.Palette.Count);
        Assert.Single(result.YarnProfiles);
        Assert.Equal(profile, result.YarnProfiles[1]);
    }

}
