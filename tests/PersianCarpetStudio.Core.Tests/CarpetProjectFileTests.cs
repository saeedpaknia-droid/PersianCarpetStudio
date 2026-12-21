using Xunit;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetProjectFileTests
{
    [Fact]
    public async Task SaveAndLoad_PreservesGridPaletteAndDensity()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 1);
        var source = new CarpetDocument("sample",
            grid,
            new CarpetPalette([new PaletteColor(10, 20, 30), new PaletteColor(200, 150, 100, 128)]),
            new CarpetDensity(31, 29));
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");

        try
        {
            await CarpetProjectFile.SaveAsync(source, path);
            var loaded = await CarpetProjectFile.LoadAsync(path);
            Assert.Equal(source.Name, loaded.Name);
            Assert.Equal(source.Grid.ToArray(), loaded.Grid.ToArray());
            Assert.Equal(source.Palette.ToArray(), loaded.Palette.ToArray());
            Assert.Equal(31, loaded.Density.Horizontal);
            Assert.Equal(29, loaded.Density.Vertical);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
