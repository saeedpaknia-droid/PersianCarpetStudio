using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetVectorizerTests
{
    [Fact]
    public void Vectorize_ProducesOneClosedAndSimplifiedOutlineForSolidRectangle()
    {
        var grid = new KnotGrid(4, 4);
        for (var y = 1; y <= 2; y++)
        for (var x = 1; x <= 2; x++)
            grid.SetColorIndex(x, y, 1);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Outline,
            PaletteIndex = 1
        });

        var path = Assert.Single(result.Paths);
        Assert.Equal(1, result.ComponentCount);
        Assert.True(path.IsClosed);
        Assert.Equal(CarpetVectorPathKind.Outline, path.Kind);
        Assert.Equal(5, path.Points.Count);
        Assert.Equal(4, Math.Abs(path.SignedArea), 6);
    }

    [Fact]
    public void Vectorize_SeparatesDiagonalOnlyContacts()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(0, 0, 1);
        grid.SetColorIndex(1, 1, 1);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Outline,
            PaletteIndex = 1
        });

        Assert.Equal(2, result.ComponentCount);
        Assert.Equal(2, result.Paths.Count);
    }

    [Fact]
    public void Vectorize_HorizontalFillCreatesScanlineStrokesWithoutChangingSource()
    {
        var grid = new KnotGrid(3, 2, 1);
        var original = grid.ToArray();

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            PaletteIndex = 1,
            FillDirection = CarpetVectorFillDirection.Horizontal
        });

        Assert.Equal(1, result.ComponentCount);
        Assert.Equal(2, result.Paths.Count);
        Assert.All(result.Paths, path =>
        {
            Assert.False(path.IsClosed);
            Assert.Equal(CarpetVectorPathKind.Fill, path.Kind);
            Assert.Equal(2, path.Points.Count);
            Assert.Equal(3, path.Length, 6);
        });
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Vectorize_OmitsComponentsSmallerThanConfiguredKnotCount()
    {
        var grid = new KnotGrid(3, 3);
        grid.SetColorIndex(1, 1, 1);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Outline,
            PaletteIndex = 1,
            MinimumComponentKnots = 2
        });

        Assert.Empty(result.Paths);
        Assert.Equal(0, result.ComponentCount);
        Assert.Equal(1, result.OmittedSmallComponentCount);
    }

    [Fact]
    public void Vectorize_RejectsInvalidPaletteIndexFilter()
    {
        var grid = new KnotGrid(2, 2);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions { PaletteIndex = -1 }));
    }
}
