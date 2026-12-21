using Xunit;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnConsumptionEstimatorTests
{
    [Fact]
    public void Estimate_CalculatesConsumptionByPaletteColorAndWaste()
    {
        var grid = new KnotGrid(2, 2);
        grid.SetColorIndex(1, 0, 1);
        var document = new CarpetDocument("yarn", grid,
            new CarpetPalette([new PaletteColor(0, 0, 0), new PaletteColor(255, 255, 255)]),
            new CarpetDensity(14, 7));

        var result = YarnConsumptionEstimator.Estimate(document, 25, 10);

        Assert.Equal(4, result.TotalKnots);
        Assert.Equal(0.1, result.BaseGrams, 10);
        Assert.Equal(0.01, result.WasteGrams, 10);
        Assert.Equal(0.11, result.TotalGrams, 10);
        Assert.Equal(0.075, result.Colors[0].Grams, 10);
        Assert.Equal(0.025, result.Colors[1].Grams, 10);
    }

    [Fact]
    public void Estimate_RejectsMissingOrInvalidCalibration()
    {
        var document = new CarpetDocument("yarn", new KnotGrid(1, 1),
            new CarpetPalette([new PaletteColor(0, 0, 0)]), new CarpetDensity(7, 7));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnConsumptionEstimator.Estimate(document, 10, -1));
    }
}
