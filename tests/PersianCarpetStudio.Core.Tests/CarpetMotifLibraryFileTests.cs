using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetMotifLibraryFileTests
{
    [Fact]
    public void SerializeAndParse_RoundTripsNameDimensionsPaletteAndIndexedCells()
    {
        var palette = new CarpetPalette([
            new PaletteColor(12, 34, 56, 255),
            new PaletteColor(210, 180, 90, 128),
            new PaletteColor(1, 2, 3, 0)
        ]);
        var grid = new KnotGrid(3, 2);
        var cells = new[] { 0, 1, 2, 2, 1, 0 };
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            grid.SetColorIndex(x, y, cells[y * 3 + x]);

        var json = CarpetMotifLibraryFile.Serialize("گل و ترنج", grid, palette);
        var loaded = CarpetMotifLibraryFile.Parse(json);

        Assert.Equal("گل و ترنج", loaded.Name);
        Assert.Equal(3, loaded.Grid.Width);
        Assert.Equal(2, loaded.Grid.Height);
        Assert.Equal(cells, loaded.Grid.ToArray());
        Assert.Equal(palette.ToArray(), loaded.Palette.ToArray());
    }

    [Fact]
    public void Serialize_RejectsInvalidNameAndCellsOutsidePalette()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Serialize("  ", new KnotGrid(1, 1), palette));
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Serialize("bad/name", new KnotGrid(1, 1), palette));
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Serialize("valid", new KnotGrid(1, 1, 1), palette));
    }

    [Fact]
    public void Parse_RejectsUnsupportedVersionMalformedJsonAndInvalidCellIndex()
    {
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Parse("{"));
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Parse(
            """{"Format":"PersianCarpetStudio.Motif","Version":2,"Name":"x","Width":1,"Height":1,"PaletteArgb":[4278190080],"Cells":[0]}"""));
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Parse(
            """{"Format":"PersianCarpetStudio.Motif","Version":1,"Name":"x","Width":1,"Height":1,"PaletteArgb":[4278190080],"Cells":[2]}"""));
    }

    [Fact]
    public void Parse_RejectsDimensionCellCountMismatchAndUnknownFields()
    {
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Parse(
            """{"Format":"PersianCarpetStudio.Motif","Version":1,"Name":"x","Width":2,"Height":2,"PaletteArgb":[4278190080],"Cells":[0]}"""));
        Assert.Throws<ArgumentException>(() => CarpetMotifLibraryFile.Parse(
            """{"Format":"PersianCarpetStudio.Motif","Version":1,"Name":"x","Width":1,"Height":1,"PaletteArgb":[4278190080],"Cells":[0],"Extra":1}"""));
    }
}
