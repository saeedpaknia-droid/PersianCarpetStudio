using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetGCodeExporterTests
{
    [Fact]
    public void ToGCode_ExportsMetricAbsoluteMovesAndPalettePause()
    {
        var path = new CarpetVectorPath(3, CarpetVectorPathKind.Centerline, false,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(2, 1)
        ]);

        var result = CarpetGCodeExporter.ToGCode([path], 4, 4,
            new CarpetDensity(35, 35),
            new CarpetGCodeExportOptions { PauseForPaletteChanges = true });

        Assert.Contains("G21", result);
        Assert.Contains("G90", result);
        Assert.Contains("; PALETTE_INDEX 3", result);
        Assert.Contains("M0 ; Change yarn/color as required", result);
        Assert.Contains("G0 X0 Y0", result);
        Assert.Contains("G1 X4 Y2 F7200", result);
        Assert.EndsWith("M2" + Environment.NewLine, result);
    }

    [Fact]
    public void ToGCode_RejectsPointsOutsideCarpetBounds()
    {
        var path = new CarpetVectorPath(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(0, 0), new CarpetVectorPoint(5, 0)]);

        Assert.Throws<ArgumentException>(() => CarpetGCodeExporter.ToGCode(
            [path], 4, 4, new CarpetDensity(30, 30)));
    }
}
