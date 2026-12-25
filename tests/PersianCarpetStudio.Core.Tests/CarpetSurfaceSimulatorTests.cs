using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSurfaceSimulatorTests
{
    [Fact]
    public void Simulate_MapsPileLoopAndDoublePileToPhysicalHeights()
    {
        var document = CreateDocument();
        var profiles = new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        };

        var result = CarpetSurfaceSimulator.Simulate(document, profiles, backingHeightMillimeters: 1);

        Assert.Equal(9, result.GetHeight(0, 0), 6);
        Assert.Equal(4, result.GetHeight(1, 0), 6);
        Assert.Equal(16, result.GetHeight(0, 1), 6);
        Assert.Equal(CarpetSurfaceKind.Pile, result.GetKind(0, 0));
        Assert.Equal(CarpetSurfaceKind.Loop, result.GetKind(1, 0));
        Assert.Equal(CarpetSurfaceKind.DoublePile, result.GetKind(0, 1));
        Assert.Equal(3, result.MaterialUsage.Count);
        Assert.Equal(4, result.MaterialUsage.Sum(item => item.KnotCount));
    }

    [Fact]
    public void Simulate_ReportsCoverageAndHeightRange()
    {
        var result = CarpetSurfaceSimulator.Simulate(CreateDocument(), new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        });

        Assert.Equal(4, result.MinimumHeightMillimeters, 6);
        Assert.Equal(16, result.MaximumHeightMillimeters, 6);
        Assert.Equal(100, result.MaterialUsage.Sum(item => item.CoveragePercent), 6);
    }

    [Fact]
    public void Simulate_RejectsMissingPaletteProfile()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CarpetSurfaceSimulator.Simulate(CreateDocument(), new Dictionary<int, CarpetSurfaceProfile>
            {
                [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12)
            }));
        Assert.Contains("No surface profile", exception.Message);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(31)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Simulate_RejectsInvalidSurfaceHeights(double height)
    {
        Assert.Throws<ArgumentException>(() =>
            CarpetSurfaceSimulator.Simulate(CreateDocument(), new Dictionary<int, CarpetSurfaceProfile>
            {
                [0] = new(0, CarpetSurfaceKind.Pile, height, 2, 12),
                [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
                [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
            }));
    }

    [Fact]
    public void Simulate_AppliesPressureCompressionToPileAndExposesMaterialProperties()
    {
        var document = CreateDocument();
        var profiles = new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 10, 2, 12,
                CarpetYarnMaterialKind.Silk, 0.18, 0.2, 0.85, 100, 0.5, 35),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        };

        var unloaded = CarpetSurfaceSimulator.Simulate(document, profiles);
        var loaded = CarpetSurfaceSimulator.Simulate(document, profiles, appliedPressureKPa: 100);

        Assert.Equal(11, unloaded.GetHeight(0, 0), 6);
        Assert.Equal(11 - 10 * 0.25, loaded.GetHeight(0, 0), 6);
        Assert.Equal(100, loaded.AppliedPressureKPa, 6);
        Assert.Equal(CarpetYarnMaterialKind.Silk, loaded.MaterialProfiles[0].Material);
        Assert.Equal(0.85, loaded.MaterialProfiles[0].Sheen, 6);
        Assert.Equal(35, loaded.MaterialProfiles[0].PileDirectionDegrees, 6);
    }

    [Fact]
    public void Simulate_RejectsInvalidYarnMaterialProperties()
    {
        var profiles = new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12, Roughness: 1.5),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        };

        Assert.Throws<ArgumentException>(() => CarpetSurfaceSimulator.Simulate(CreateDocument(), profiles));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5001)]
    [InlineData(double.NaN)]
    public void Simulate_RejectsInvalidAppliedPressure(double pressure)
    {
        var profiles = new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSurfaceSimulator.Simulate(CreateDocument(), profiles, appliedPressureKPa: pressure));
    }

    [Fact]
    public void Simulate_DoesNotMutateSourceKnotGrid()
    {
        var document = CreateDocument();
        var before = document.Grid.ToArray();
        var profiles = new Dictionary<int, CarpetSurfaceProfile>
        {
            [0] = new(0, CarpetSurfaceKind.Pile, 8, 2, 12),
            [1] = new(1, CarpetSurfaceKind.Loop, 8, 3, 12),
            [2] = new(2, CarpetSurfaceKind.DoublePile, 8, 2, 15)
        };

        _ = CarpetSurfaceSimulator.Simulate(document, profiles);

        Assert.Equal(before, document.Grid.ToArray());
    }

    private static CarpetDocument CreateDocument()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(1, 0, 1);
        grid.SetColorIndex(0, 1, 2);
        grid.SetColorIndex(1, 1, 1);
        return new CarpetDocument("Surface test", grid,
            new CarpetPalette([
                new PaletteColor(20, 20, 20),
                new PaletteColor(120, 80, 40),
                new PaletteColor(220, 180, 120)
            ]),
            new CarpetDensity(35, 35));
    }
}
