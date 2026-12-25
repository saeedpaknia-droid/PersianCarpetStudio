using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCrossPlantingSchedulerTests
{
    [Fact]
    public void Build_CreatesFrameByFramePlantScheduleWithKnotCounts()
    {
        var report = new CarpetCrossPlantingReport(10, 3,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 10,
            [
                new CarpetCrossPlantingColorUsage(0, 25),
                new CarpetCrossPlantingColorUsage(1, 15)
            ], true),
            new CarpetCrossPlantingFrameUsage(2, 10, 20,
            [
                new CarpetCrossPlantingColorUsage(1, 30),
                new CarpetCrossPlantingColorUsage(2, 10)
            ], true)
        ]);
        var plan = new CarpetCrossPlantingPlan(2, 2,
        [
            new CarpetPlantSlotAssignment(0, 1),
            new CarpetPlantSlotAssignment(1, 2),
            new CarpetPlantSlotAssignment(2, 1)
        ]);

        var schedule = CarpetCrossPlantingScheduler.Build(report, plan);

        Assert.Equal(2, schedule.Frames.Count);
        Assert.Equal(new[] { 0, 1 }, schedule.Frames[0].Colors.Select(item => item.PaletteIndex));
        Assert.Equal(new[] { 1, 2 }, schedule.Frames[0].Colors.Select(item => item.PlantSlot));
        Assert.Equal(25, schedule.Frames[0].Colors[0].KnotCount);
        Assert.Equal(new[] { 2, 1 }, schedule.Frames[1].Colors.Select(item => item.PaletteIndex));
        Assert.Equal(0, schedule.FramesOverPlantCapacity);
    }

    [Fact]
    public void Build_ReportsFramesThatExceedAvailablePlantSlots()
    {
        var report = new CarpetCrossPlantingReport(5, 5,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5,
                [new CarpetCrossPlantingColorUsage(0, 2)], true)
        ]);
        var plan = new CarpetCrossPlantingPlan(1, 2,
            [new CarpetPlantSlotAssignment(0, 2)]);

        var schedule = CarpetCrossPlantingScheduler.Build(report, plan);

        Assert.Equal(1, schedule.FramesOverPlantCapacity);
        Assert.False(schedule.Frames[0].FitsAvailablePlantSlots);
    }

    [Fact]
    public void Build_RejectsMissingOrConflictingAssignments()
    {
        var report = new CarpetCrossPlantingReport(5, 5,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5,
            [
                new CarpetCrossPlantingColorUsage(0, 2),
                new CarpetCrossPlantingColorUsage(1, 3)
            ], true)
        ]);

        Assert.Throws<ArgumentException>(() =>
            CarpetCrossPlantingScheduler.Build(report,
                new CarpetCrossPlantingPlan(2, 1, [new CarpetPlantSlotAssignment(0, 1)])));
        Assert.Throws<ArgumentException>(() =>
            CarpetCrossPlantingScheduler.Build(report,
                new CarpetCrossPlantingPlan(2, 1,
                [
                    new CarpetPlantSlotAssignment(0, 1),
                    new CarpetPlantSlotAssignment(1, 1)
                ])));
    }

    [Fact]
    public void Build_RejectsInvalidOrDuplicateFrameMetadata()
    {
        var plan = new CarpetCrossPlantingPlan(1, 1, [new CarpetPlantSlotAssignment(0, 1)]);
        var duplicateFrames = new CarpetCrossPlantingReport(5, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5, [new CarpetCrossPlantingColorUsage(0, 1)], true),
            new CarpetCrossPlantingFrameUsage(1, 5, 10, [new CarpetCrossPlantingColorUsage(0, 1)], true)
        ]);
        var invalidRows = new CarpetCrossPlantingReport(5, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 5, 5, [new CarpetCrossPlantingColorUsage(0, 1)], true)
        ]);

        Assert.Throws<ArgumentException>(() => CarpetCrossPlantingScheduler.Build(duplicateFrames, plan));
        Assert.Throws<ArgumentException>(() => CarpetCrossPlantingScheduler.Build(invalidRows, plan));
    }

    [Fact]
    public void Build_RejectsDuplicatePaletteEntriesWithinAFrame()
    {
        var report = new CarpetCrossPlantingReport(5, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5,
            [
                new CarpetCrossPlantingColorUsage(0, 1),
                new CarpetCrossPlantingColorUsage(0, 2)
            ], true)
        ]);
        var plan = new CarpetCrossPlantingPlan(1, 1, [new CarpetPlantSlotAssignment(0, 1)]);

        Assert.Throws<ArgumentException>(() => CarpetCrossPlantingScheduler.Build(report, plan));
    }
}
