namespace PersianCarpetStudio.Core;

public sealed record CarpetCrossPlantingColorHistogramEntry(
    int PaletteIndex,
    long TotalKnots,
    int FrameCount,
    double PercentageOfCarpet,
    double AverageKnotsPerFrame);

public sealed record CarpetCrossPlantingColorHistogram(
    long TotalKnots,
    IReadOnlyList<CarpetCrossPlantingColorHistogramEntry> Colors)
{
    /// <summary>
    /// Aggregates the frame report into a plant-guide histogram. Percentages use
    /// all knots in the report; average usage is calculated only across frames
    /// in which the color actually appears.
    /// </summary>
    public static CarpetCrossPlantingColorHistogram Analyze(
        CarpetCrossPlantingReport report,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);

        var totals = new Dictionary<int, (long Knots, int Frames)>();
        long totalKnots = 0;
        foreach (var frame in report.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var color in frame.Colors)
            {
                if (color.PaletteIndex < 0)
                    throw new ArgumentException("Palette indices cannot be negative.", nameof(report));
                if (color.KnotCount < 0)
                    throw new ArgumentException("Knot counts cannot be negative.", nameof(report));
                if (color.KnotCount == 0)
                    continue;

                var current = totals.GetValueOrDefault(color.PaletteIndex);
                totals[color.PaletteIndex] = (checked(current.Knots + color.KnotCount), checked(current.Frames + 1));
                totalKnots = checked(totalKnots + color.KnotCount);
            }
        }

        var entries = totals
            .OrderByDescending(pair => pair.Value.Knots)
            .ThenBy(pair => pair.Key)
            .Select(pair => new CarpetCrossPlantingColorHistogramEntry(
                pair.Key,
                pair.Value.Knots,
                pair.Value.Frames,
                totalKnots == 0 ? 0 : (double)pair.Value.Knots / totalKnots,
                (double)pair.Value.Knots / pair.Value.Frames))
            .ToArray();

        return new CarpetCrossPlantingColorHistogram(totalKnots, Array.AsReadOnly(entries));
    }
}
