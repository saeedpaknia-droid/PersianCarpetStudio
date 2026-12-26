using System.Globalization;
using System.Text;

namespace PersianCarpetStudio.Core;

/// <summary>
/// Exports a deterministic, spreadsheet-friendly Cross Planting production table.
/// Each row represents one palette color used by one frame, joined with its
/// assigned plant slot and whole-carpet usage statistics.
/// </summary>
public static class CarpetCrossPlantingCsvExporter
{
    private static readonly string[] Headers =
    [
        "frame_number",
        "start_row",
        "end_row_exclusive",
        "palette_index",
        "knot_count",
        "within_color_limit",
        "plant_slot",
        "fits_available_plant_slots",
        "color_total_knots",
        "color_frame_count",
        "color_percentage",
        "color_average_knots_per_frame"
    ];

    public static string ToCsv(
        CarpetCrossPlantingReport report,
        CarpetCrossPlantingColorHistogram histogram,
        CarpetCrossPlantingSchedule schedule,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(histogram);
        ArgumentNullException.ThrowIfNull(schedule);

        if (schedule.Frames.Count != report.Frames.Count)
            throw new ArgumentException("The schedule must contain exactly the report frames.", nameof(schedule));

        var histogramByColor = new Dictionary<int, CarpetCrossPlantingColorHistogramEntry>();
        foreach (var item in histogram.Colors)
        {
            if (item.PaletteIndex < 0 || item.TotalKnots < 0 || item.FrameCount < 1 ||
                !double.IsFinite(item.PercentageOfCarpet) || item.PercentageOfCarpet < 0 ||
                !double.IsFinite(item.AverageKnotsPerFrame) || item.AverageKnotsPerFrame < 0 ||
                !histogramByColor.TryAdd(item.PaletteIndex, item))
                throw new ArgumentException("The color histogram contains invalid or duplicate entries.", nameof(histogram));
        }

        var expectedUsage = new Dictionary<int, (long Knots, int Frames)>();
        long expectedTotalKnots = 0;
        foreach (var frame in report.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var seenColors = new HashSet<int>();
            foreach (var color in frame.Colors)
            {
                if (color.PaletteIndex < 0 || color.KnotCount <= 0 || !seenColors.Add(color.PaletteIndex))
                    throw new ArgumentException("Report frames must contain unique palette colors with positive knot counts.", nameof(report));
                var current = expectedUsage.GetValueOrDefault(color.PaletteIndex);
                expectedUsage[color.PaletteIndex] = (checked(current.Knots + color.KnotCount), checked(current.Frames + 1));
                expectedTotalKnots = checked(expectedTotalKnots + color.KnotCount);
            }
        }

        if (histogram.TotalKnots != expectedTotalKnots || histogramByColor.Count != expectedUsage.Count)
            throw new ArgumentException("The color histogram does not match the report totals.", nameof(histogram));

        foreach (var (paletteIndex, expected) in expectedUsage)
        {
            if (!histogramByColor.TryGetValue(paletteIndex, out var actual))
                throw new ArgumentException($"The histogram is missing palette color {paletteIndex}.", nameof(histogram));
            var expectedPercentage = expectedTotalKnots == 0 ? 0 : (double)expected.Knots / expectedTotalKnots;
            var expectedAverage = (double)expected.Knots / expected.Frames;
            if (actual.TotalKnots != expected.Knots ||
                actual.FrameCount != expected.Frames ||
                Math.Abs(actual.PercentageOfCarpet - expectedPercentage) > 1e-12 ||
                Math.Abs(actual.AverageKnotsPerFrame - expectedAverage) > 1e-12)
                throw new ArgumentException($"The histogram statistics for palette color {paletteIndex} do not match the report.", nameof(histogram));
        }

        var scheduleByFrame = new Dictionary<int, CarpetCrossPlantingFrameSchedule>();
        foreach (var frame in schedule.Frames)
        {
            if (!scheduleByFrame.TryAdd(frame.FrameNumber, frame))
                throw new ArgumentException("The schedule contains duplicate frame numbers.", nameof(schedule));
        }

        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', Headers));

        foreach (var frame in report.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!scheduleByFrame.TryGetValue(frame.FrameNumber, out var scheduledFrame) ||
                scheduledFrame.StartRow != frame.StartRow ||
                scheduledFrame.EndRowExclusive != frame.EndRowExclusive)
                throw new ArgumentException($"The schedule does not match report frame {frame.FrameNumber}.", nameof(schedule));

            var scheduledByColor = scheduledFrame.Colors.ToDictionary(item => item.PaletteIndex);
            foreach (var color in frame.Colors.OrderBy(item => item.PaletteIndex))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!scheduledByColor.TryGetValue(color.PaletteIndex, out var assignment) ||
                    assignment.KnotCount != color.KnotCount)
                    throw new ArgumentException(
                        $"The schedule does not match color {color.PaletteIndex} in frame {frame.FrameNumber}.",
                        nameof(schedule));
                if (!histogramByColor.TryGetValue(color.PaletteIndex, out var usage))
                    throw new ArgumentException($"The histogram is missing palette color {color.PaletteIndex}.", nameof(histogram));

                builder.Append(frame.FrameNumber.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(frame.StartRow.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(frame.EndRowExclusive.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(color.PaletteIndex.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(color.KnotCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(frame.WithinColorLimit ? "true" : "false").Append(',');
                builder.Append(assignment.PlantSlot.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(scheduledFrame.FitsAvailablePlantSlots ? "true" : "false").Append(',');
                builder.Append(usage.TotalKnots.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(usage.FrameCount.ToString(CultureInfo.InvariantCulture)).Append(',');
                builder.Append(usage.PercentageOfCarpet.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                builder.Append(usage.AverageKnotsPerFrame.ToString("R", CultureInfo.InvariantCulture));
                builder.AppendLine();
            }

            if (scheduledByColor.Count != frame.Colors.Count)
                throw new ArgumentException($"The schedule has extra colors in frame {frame.FrameNumber}.", nameof(schedule));
        }

        return builder.ToString();
    }
}
