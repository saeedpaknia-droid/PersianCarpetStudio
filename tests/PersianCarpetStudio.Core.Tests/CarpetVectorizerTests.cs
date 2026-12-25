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
    public void Vectorize_AngledFillCreatesDiagonalStrokes()
    {
        var grid = new KnotGrid(6, 6, 1);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            PaletteIndex = 1,
            FillDirection = CarpetVectorFillDirection.Angled,
            FillAngleDegrees = 45
        });

        Assert.NotEmpty(result.Paths);
        Assert.Contains(result.Paths, path =>
            Math.Abs(path.Points[^1].X - path.Points[0].X) > 0.5 &&
            Math.Abs(path.Points[^1].Y - path.Points[0].Y) > 0.5);
        Assert.All(result.Paths, path =>
        {
            Assert.InRange(path.Points[0].X, 0, grid.Width);
            Assert.InRange(path.Points[0].Y, 0, grid.Height);
            Assert.InRange(path.Points[^1].X, 0, grid.Width);
            Assert.InRange(path.Points[^1].Y, 0, grid.Height);
        });
    }

    [Fact]
    public void Vectorize_ContinuousSpiralConnectsNestedContoursIntoOnePath()
    {
        var grid = new KnotGrid(9, 9, 0);
        var original = grid.ToArray();

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            FillDirection = CarpetVectorFillDirection.ContinuousSpiral
        });

        var path = Assert.Single(result.Paths);
        Assert.Equal(CarpetVectorPathKind.Fill, path.Kind);
        Assert.False(path.IsClosed);
        Assert.True(path.Points.Count > 10);
        Assert.All(path.Points, point =>
        {
            Assert.InRange(point.X, 0, grid.Width);
            Assert.InRange(point.Y, 0, grid.Height);
        });
        Assert.Equal(original, grid.ToArray());
    }

    [Fact]
    public void Vectorize_ContinuousSpiralRoutesConnectorsInsideConcaveRegion()
    {
        var grid = new KnotGrid(11, 11, 1);
        var region = new HashSet<(int X, int Y)>();
        for (var y = 0; y <= 2; y++)
            for (var x = 0; x < 11; x++)
                region.Add((x, y));
        for (var y = 0; y < 11; y++)
        {
            for (var x = 0; x <= 2; x++) region.Add((x, y));
            for (var x = 8; x < 11; x++) region.Add((x, y));
        }
        foreach (var (x, y) in region) grid.SetColorIndex(x, y, 0);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            PaletteIndex = 0,
            FillDirection = CarpetVectorFillDirection.ContinuousSpiral
        });

        var path = Assert.Single(result.Paths);
        Assert.True(path.Points.Count > 20);
        for (var index = 1; index < path.Points.Count; index++)
        {
            var first = path.Points[index - 1];
            var second = path.Points[index];
            foreach (var t in new[] { 0.1, 0.5, 0.9 })
            {
                var x = first.X + (second.X - first.X) * t;
                var y = first.Y + (second.Y - first.Y) * t;
                var minX = (int)Math.Floor(x - 1e-8);
                var maxX = (int)Math.Floor(x + 1e-8);
                var minY = (int)Math.Floor(y - 1e-8);
                var maxY = (int)Math.Floor(y + 1e-8);
                var touchesRegion = false;
                for (var cellY = minY; cellY <= maxY; cellY++)
                for (var cellX = minX; cellX <= maxX; cellX++)
                    if (region.Contains((cellX, cellY))) touchesRegion = true;
                Assert.True(touchesRegion,
                    $"Path segment {index - 1} leaves the selected region near ({x}, {y}).");
            }
        }
    }

    [Fact]
    public void Vectorize_ContinuousSpiralKeepsSingleContourClosed()
    {
        var grid = new KnotGrid(1, 1, 0);

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            FillDirection = CarpetVectorFillDirection.ContinuousSpiral
        });

        var path = Assert.Single(result.Paths);
        Assert.True(path.IsClosed);
        Assert.Equal(path.Points[0], path.Points[^1]);
    }

    [Fact]
    public void Vectorize_NestedContourFillCreatesSeparateClosedPathsWithoutChangingSource()
    {
        var grid = new KnotGrid(7, 7, 1);
        var original = grid.ToArray();

        var result = CarpetVectorizer.Vectorize(grid, new CarpetVectorizationOptions
        {
            Mode = CarpetVectorizationMode.Fill,
            PaletteIndex = 1,
            FillDirection = CarpetVectorFillDirection.NestedContours
        });

        Assert.True(result.Paths.Count >= 3);
        Assert.All(result.Paths, path =>
        {
            Assert.True(path.IsClosed);
            Assert.Equal(CarpetVectorPathKind.Fill, path.Kind);
            Assert.Equal(path.Points[0], path.Points[^1]);
            Assert.True(path.Points.Count >= 5);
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
