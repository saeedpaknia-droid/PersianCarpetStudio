using PersianCarpetStudio.Core;
using Xunit;
namespace PersianCarpetStudio.Core.Tests;
public sealed class CarpetPaletteEditorTests
{
    [Fact]
    public void ReplaceColor_ChangesOnlyPaletteAndPreservesGridAndProfiles()
    {
        var grid = new KnotGrid(2, 1); grid.SetColorIndex(1, 0, 1);
        var profile = new YarnMaterialProfile("Wool", 10);
        var source = new CarpetDocument("palette", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]),
            new CarpetDensity(30, 30), yarnProfiles: new Dictionary<int, YarnMaterialProfile> { [1] = profile });
        var result = CarpetPaletteEditor.ReplaceColor(source, 1, new PaletteColor(10,20,30));
        Assert.Equal(1, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(new PaletteColor(10,20,30), result.Palette[1]);
        Assert.Equal(profile, result.YarnProfiles[1]);
    }
    [Fact]
    public void AddColor_ReturnsExistingIndexOrAppendsNewColor()
    {
        var source = new CarpetDocument("palette", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0,0,0)]), new CarpetDensity(30, 30));
        var duplicate = CarpetPaletteEditor.AddColor(source, new PaletteColor(0,0,0));
        Assert.Same(source, duplicate.Document); Assert.Equal(0, duplicate.Index);
        var added = CarpetPaletteEditor.AddColor(source, new PaletteColor(255,255,255));
        Assert.Equal(1, added.Index); Assert.Equal(2, added.Document.Palette.Count);
    }
    [Fact]
    public void AddColor_RejectsColorsBeyondMaximumPaletteSize()
    {
        var colors = Enumerable.Range(0, CarpetPalette.MaximumWeavingColorCount)
            .Select(index => new PaletteColor((byte)index, (byte)index, (byte)index));
        var source = new CarpetDocument("full palette", new KnotGrid(1, 1),
            new CarpetPalette(colors), new CarpetDensity(30, 30));

        Assert.Throws<InvalidOperationException>(() =>
            CarpetPaletteEditor.AddColor(source, new PaletteColor(255, 0, 0)));
        Assert.Equal(CarpetPalette.MaximumWeavingColorCount, source.Palette.Count);
    }

    [Fact]
    public void RemoveUnusedColor_ShiftsIndicesAndYarnProfiles()
    {
        var grid = new KnotGrid(2, 1); grid.SetColorIndex(1, 0, 2);
        var profile = new YarnMaterialProfile("Silk", 15);
        var source = new CarpetDocument("palette", grid,
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(1,1,1), new PaletteColor(2,2,2)]),
            new CarpetDensity(30, 30), yarnProfiles: new Dictionary<int, YarnMaterialProfile> { [2] = profile });
        var result = CarpetPaletteEditor.RemoveUnusedColor(source, 1);
        Assert.Equal(new[] { 0, 1 }, result.Grid.ToArray());
        Assert.Equal(profile, result.YarnProfiles[1]); Assert.Equal(2, result.Palette.Count);
    }
    [Fact]
    public void RemoveUnusedColor_RejectsUsedColorWithoutMutation()
    {
        var source = new CarpetDocument("palette", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0,0,0), new PaletteColor(255,255,255)]), new CarpetDensity(30, 30));
        Assert.Throws<InvalidOperationException>(() => CarpetPaletteEditor.RemoveUnusedColor(source, 0));
        Assert.Equal(2, source.Palette.Count);
    }
    [Theory]
    [InlineData(CarpetPaletteSortMode.RedGreenBlue)]
    [InlineData(CarpetPaletteSortMode.PerceptualBrightness)]
    [InlineData(CarpetPaletteSortMode.Hue)]
    public void Sort_ReordersPaletteAndRemapsGridProfilesAndStockMovements(CarpetPaletteSortMode mode)
    {
        var colors = new[] { new PaletteColor(255, 0, 0), new PaletteColor(0, 0, 255), new PaletteColor(0, 255, 0) };
        var grid = new KnotGrid(3, 1);
        grid.SetColorIndex(0, 0, 0); grid.SetColorIndex(1, 0, 1); grid.SetColorIndex(2, 0, 2);
        var profile = new YarnMaterialProfile("Blue wool", 12, InventoryGrams: 250);
        var movement = YarnStockLedger.Purchase(1, 50, 0, DateTimeOffset.UtcNow, "receipt");
        var source = new CarpetDocument("sort", grid, new CarpetPalette(colors), new CarpetDensity(30, 30),
            yarnProfiles: new Dictionary<int, YarnMaterialProfile> { [1] = profile }, yarnStockMovements: [movement]);

        var result = CarpetPaletteEditor.Sort(source, mode);

        Assert.Equal(3, result.Palette.Count);
        Assert.Equal(profile, result.YarnProfiles.Values.Single());
        Assert.Equal(50, result.YarnStockMovements.Single().DeltaGrams);
        Assert.Equal(result.YarnStockMovements.Single().PaletteIndex,
            Enumerable.Range(0, result.Palette.Count).Single(i => result.Palette[i] == colors[1]));
        for (var x = 0; x < 3; x++)
            Assert.Equal(colors[grid.GetColorIndex(x, 0)], result.Palette[result.Grid.GetColorIndex(x, 0)]);
        Assert.Equal(new[] { 0, 1, 2 }, source.Grid.ToArray());
    }

    [Fact]
    public void Sort_RejectsUnknownMode()
    {
        var source = new CarpetDocument("sort", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(30, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPaletteEditor.Sort(source, (CarpetPaletteSortMode)999));
    }

}
