using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetCrossPlantingCsvExporterTests
{
    [Fact]
    public void ToCsv_ExportsFrameColorsPlantAssignmentsAndHistogram()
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
        var histogram = CarpetCrossPlantingColorHistogram.Analyze(report);
        var plan = new CarpetCrossPlantingPlan(2, 2,
        [
            new CarpetPlantSlotAssignment(0, 1),
            new CarpetPlantSlotAssignment(1, 2),
            new CarpetPlantSlotAssignment(2, 1)
        ]);
        var schedule = CarpetCrossPlantingScheduler.Build(report, plan);

        var csv = CarpetCrossPlantingCsvExporter.ToCsv(report, histogram, schedule);
        var lines = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(5, lines.Length);
        Assert.Equal(
            "frame_number,start_row,end_row_exclusive,palette_index,knot_count,within_color_limit,plant_slot,fits_available_plant_slots,color_total_knots,color_frame_count,color_percentage,color_average_knots_per_frame",
            lines[0]);
        Assert.Contains("1,0,10,0,25,true,1,true,25,1,0.3125,25", lines);
        Assert.Contains("2,10,20,1,30,true,2,true,45,2,0.5625,22.5", lines);
        Assert.Contains("2,10,20,2,10,true,1,true,10,1,0.125,10", lines);
    }

    [Fact]
    public void ToCsv_RejectsHistogramThatDoesNotMatchReport()
    {
        var report = new CarpetCrossPlantingReport(5, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5,
                [new CarpetCrossPlantingColorUsage(0, 4)], true)
        ]);
        var staleHistogram = new CarpetCrossPlantingColorHistogram(5,
        [
            new CarpetCrossPlantingColorHistogramEntry(0, 5, 1, 1, 5)
        ]);
        var plan = new CarpetCrossPlantingPlan(1, 1, [new CarpetPlantSlotAssignment(0, 1)]);
        var schedule = CarpetCrossPlantingScheduler.Build(report, plan);

        Assert.Throws<ArgumentException>(() =>
            CarpetCrossPlantingCsvExporter.ToCsv(report, staleHistogram, schedule));
    }

    [Fact]
    public void ToCsv_RejectsScheduleThatDoesNotMatchReport()
    {
        var report = new CarpetCrossPlantingReport(5, 2,
        [
            new CarpetCrossPlantingFrameUsage(1, 0, 5,
                [new CarpetCrossPlantingColorUsage(0, 4)], true)
        ]);
        var histogram = CarpetCrossPlantingColorHistogram.Analyze(report);
        var mismatched = new CarpetCrossPlantingSchedule(1, 1,
        [
            new CarpetCrossPlantingFrameSchedule(1, 1, 5, true, true,
                [new CarpetCrossPlantingScheduledColor(0, 1, 4)])
        ]);

        Assert.Throws<ArgumentException>(() =>
            CarpetCrossPlantingCsvExporter.ToCsv(report, histogram, mismatched));
    }
}
