using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetDxfExporterTests
{
    [Fact]
    public void ToDxf_ExportsClosedPolylineInMillimetersWithPaletteTrueColor()
    {
        var path = new CarpetVectorPath(1, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(2, 0),
            new CarpetVectorPoint(2, 1),
            new CarpetVectorPoint(0, 0)
        ]);
        var palette = new CarpetPalette([
            new PaletteColor(0, 0, 0),
            new PaletteColor(255, 64, 16)
        ]);

        var dxf = CarpetDxfExporter.ToDxf([path], palette, 2, 1, new CarpetDensity(70, 35));

        Assert.Contains("AC1015", dxf);
        Assert.Contains("$INSUNITS", dxf);
        Assert.Contains("LWPOLYLINE", dxf);
        Assert.Contains("COLOR_1", dxf);
        Assert.Contains("16728080", dxf); // 0xFF4010
        Assert.Contains("\n90\n3\n70\n1\n", dxf);
        Assert.Contains("\n10\n2\n20\n2\n", dxf);
        Assert.EndsWith("0\nEOF\n", dxf);
    }

    [Fact]
    public void ToDxf_ExportsOpenPathAndUsesIndependentPhysicalAxisScales()
    {
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Fill, false,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(1, 1)
        ]);
        var palette = new CarpetPalette([new PaletteColor(10, 20, 30)]);

        var dxf = CarpetDxfExporter.ToDxf([path], palette, 2, 2, new CarpetDensity(70, 35));

        Assert.Contains("\n90\n2\n70\n0\n", dxf);
        Assert.Contains("\n10\n1\n20\n2\n", dxf);
    }

    [Fact]
    public void ToDxf_RejectsOutOfBoundsPointsAndUnknownPaletteIndices()
    {
        var palette = new CarpetPalette([new PaletteColor(0, 0, 0)]);
        var outside = new CarpetVectorPath(0, CarpetVectorPathKind.Outline, false,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(3, 0)
        ]);
        var badColor = new CarpetVectorPath(1, CarpetVectorPathKind.Outline, false,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(1, 0)
        ]);

        Assert.Throws<ArgumentException>(() =>
            CarpetDxfExporter.ToDxf([outside], palette, 2, 2, new CarpetDensity(35, 35)));
        Assert.Throws<ArgumentException>(() =>
            CarpetDxfExporter.ToDxf([badColor], palette, 2, 2, new CarpetDensity(35, 35)));
    }
}
