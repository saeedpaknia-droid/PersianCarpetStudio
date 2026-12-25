using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSvgExporterTests
{
    [Fact]
    public void ToSvg_ExportsPaletteColorsClosedContoursAndPhysicalDimensions()
    {
        var palette = new CarpetPalette([new PaletteColor(255, 0, 0)]);
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(4, 0),
            new CarpetVectorPoint(4, 3),
            new CarpetVectorPoint(0, 3),
            new CarpetVectorPoint(0, 0)
        ]);

        var svg = CarpetSvgExporter.ToSvg([path], palette, 10, 10,
            new CarpetDensity(10, 10));

        Assert.Contains("width=\"70mm\"", svg);
        Assert.Contains("height=\"70mm\"", svg);
        Assert.Contains("stroke=\"#FF0000\"", svg);
        Assert.Contains("data-path-kind=\"outline\"", svg);
        Assert.Contains("Z", svg);
    }

    [Fact]
    public void ToSvg_RejectsPathsOutsideCarpetBounds()
    {
        var palette = new CarpetPalette([new PaletteColor(10, 20, 30)]);
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(0, 0), new CarpetVectorPoint(5, 0)]);

        Assert.Throws<ArgumentException>(() =>
            CarpetSvgExporter.ToSvg([path], palette, 4, 4, new CarpetDensity(30, 30)));
    }
}
