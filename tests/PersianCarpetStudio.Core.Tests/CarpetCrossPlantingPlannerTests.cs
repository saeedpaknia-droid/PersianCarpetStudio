using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCrossPlantingPlannerTests
{
    [Fact]
    public void Plan_ReusesPlantSlotForColorsThatNeverCoOccur()
    {
        var report = new CarpetCrossPlantingReport(10, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 10,
                [new CarpetCrossPlantingColorUsage(0, 20), new CarpetCrossPlantingColorUsage(1, 10)], true),
            new CarpetCrossPlantingFrameUsage(2, 10, 20,
                [new CarpetCrossPlantingColorUsage(1, 15), new CarpetCrossPlantingColorUsage(2, 15)], true)
        ]);

        var plan = CarpetCrossPlantingPlanner.Plan(report, 2);

        Assert.True(plan.FitsAvailablePlants);
        Assert.Equal(2, plan.RequiredPlantSlots);
        Assert.Equal(3, plan.Assignments.Count);
        Assert.Equal(plan.Assignments.Single(item => item.PaletteIndex == 0).PlantSlot,
            plan.Assignments.Single(item => item.PaletteIndex == 2).PlantSlot);
        Assert.NotEqual(plan.Assignments.Single(item => item.PaletteIndex == 1).PlantSlot,
            plan.Assignments.Single(item => item.PaletteIndex == 0).PlantSlot);
    }

    [Fact]
    public void Plan_ReportsWhenFrameNeedsMoreDistinctPlantsThanAvailable()
    {
        var report = new CarpetCrossPlantingReport(10, 3,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 10,
            [
                new CarpetCrossPlantingColorUsage(0, 1),
                new CarpetCrossPlantingColorUsage(1, 1),
                new CarpetCrossPlantingColorUsage(2, 1)
            ], true)
        ]);

        var plan = CarpetCrossPlantingPlanner.Plan(report, 2);

        Assert.False(plan.FitsAvailablePlants);
        Assert.Equal(3, plan.RequiredPlantSlots);
    }

    [Fact]
    public void Plan_RejectsZeroPlantSlots()
    {
        var report = new CarpetCrossPlantingReport(10, 2, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => CarpetCrossPlantingPlanner.Plan(report, 0));
    }
}
