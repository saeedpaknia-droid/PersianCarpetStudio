using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPatternRepeaterTests
{
    [Fact]
    public void Repeat_CopiesMotifExactlyAcrossRequestedRowsAndColumns()
    {
        var motif = new KnotGrid(3, 2);
        var values = new[] { 0, 1, 2, 2, 1, 0 };
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            motif.SetColorIndex(x, y, values[y * 3 + x]);

        var original = motif.ToArray();
        var result = CarpetPatternRepeater.Repeat(motif, 3,
            new CarpetPatternRepeatOptions(2, 3));

        Assert.Equal(6, result.Width);
        Assert.Equal(6, result.Height);
        for (var y = 0; y < result.Height; y++)
        for (var x = 0; x < result.Width; x++)
            Assert.Equal(values[(y % 2) * 3 + (x % 3)], result.GetColorIndex(x, y));
        Assert.Equal(original, motif.ToArray());
    }

    [Fact]
    public void Repeat_MirrorsAlternateColumnsAndRowsWithoutChangingPaletteIndices()
    {
        var motif = new KnotGrid(3, 2);
        var values = new[] { 0, 1, 2, 3, 4, 5 };
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 3; x++)
            motif.SetColorIndex(x, y, values[y * 3 + x]);

        var result = CarpetPatternRepeater.Repeat(motif, 6,
            new CarpetPatternRepeatOptions(2, 2,
                MirrorAlternateColumns: true, MirrorAlternateRows: true));

        Assert.Equal(2, result.GetColorIndex(3, 0));
        Assert.Equal(1, result.GetColorIndex(4, 0));
        Assert.Equal(0, result.GetColorIndex(5, 0));
        Assert.Equal(5, result.GetColorIndex(0, 2));
        Assert.Equal(4, result.GetColorIndex(1, 2));
        Assert.Equal(3, result.GetColorIndex(2, 2));
        Assert.Equal(5, result.GetColorIndex(3, 2));
        Assert.Equal(4, result.GetColorIndex(4, 2));
        Assert.Equal(3, result.GetColorIndex(5, 2));
    }

    [Fact]
    public void Repeat_FillsExplicitGapsWithSelectedPaletteColor()
    {
        var motif = new KnotGrid(2, 2, 1);
        var result = CarpetPatternRepeater.Repeat(motif, 3,
            new CarpetPatternRepeatOptions(2, 2, 1, 2, GapPaletteIndex: 2));

        Assert.Equal(5, result.Width);
        Assert.Equal(6, result.Height);
        for (var y = 0; y < result.Height; y++)
            Assert.Equal(2, result.GetColorIndex(2, y));
        for (var x = 0; x < result.Width; x++)
        {
            Assert.Equal(2, result.GetColorIndex(x, 2));
            Assert.Equal(2, result.GetColorIndex(x, 3));
        }
        Assert.Equal(1, result.GetColorIndex(0, 0));
        Assert.Equal(1, result.GetColorIndex(3, 4));
    }

    [Fact]
    public void Repeat_StaggersAlternateRowsByHalfMotifWidth()
    {
        var motif = new KnotGrid(4, 1);
        for (var x = 0; x < 4; x++) motif.SetColorIndex(x, 0, x + 1);

        var result = CarpetPatternRepeater.Repeat(motif, 5,
            new CarpetPatternRepeatOptions(2, 2, StaggerAlternateRows: true));

        Assert.Equal(new[] { 1, 2, 3, 4, 1, 2, 3, 4 },
            Enumerable.Range(0, result.Width).Select(x => result.GetColorIndex(x, 0)));
        Assert.Equal(new[] { 3, 4, 1, 2, 3, 4, 1, 2 },
            Enumerable.Range(0, result.Width).Select(x => result.GetColorIndex(x, 1)));
    }

    [Fact]
    public void Repeat_RejectsInvalidCountsAndPaletteIndices()
    {
        var motif = new KnotGrid(2, 2, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPatternRepeater.Repeat(
            motif, 1, new CarpetPatternRepeatOptions(0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPatternRepeater.Repeat(
            motif, 1, new CarpetPatternRepeatOptions(1, 65)));
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetPatternRepeater.Repeat(
            motif, 1, new CarpetPatternRepeatOptions(1, 1, GapPaletteIndex: 1)));
        Assert.Throws<ArgumentException>(() => CarpetPatternRepeater.Repeat(
            new KnotGrid(2, 2, 1), 1, new CarpetPatternRepeatOptions(1, 1)));
    }
}
