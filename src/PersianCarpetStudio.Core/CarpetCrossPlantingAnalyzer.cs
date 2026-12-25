namespace PersianCarpetStudio.Core;

public sealed record CarpetCrossPlantingColorUsage(int PaletteIndex, long KnotCount);

public sealed record CarpetCrossPlantingFrameUsage(
    int FrameNumber,
    int StartRow,
    int EndRowExclusive,
    IReadOnlyList<CarpetCrossPlantingColorUsage> Colors,
    bool WithinColorLimit);

public sealed record CarpetCrossPlantingReport(
    int PlantHeightKnots,
    int MaximumColorsPerFrame,
    IReadOnlyList<CarpetCrossPlantingFrameUsage> Frames)
{
    public int FrameCount => Frames.Count;
    public int FramesOverColorLimit => Frames.Count(frame => !frame.WithinColorLimit);
    public bool IsWithinColorLimit => FramesOverColorLimit == 0;
}

/// <summary>
/// Builds the row-frame color-usage report used when planning multi-frame color
/// arrangements. The report does not alter the design or infer machine wiring.
/// </summary>
public static class CarpetCrossPlantingAnalyzer
{
    public static CarpetCrossPlantingReport Analyze(
        CarpetDocument document,
        int plantHeightKnots,
        int maximumColorsPerFrame,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (plantHeightKnots < 1) throw new ArgumentOutOfRangeException(nameof(plantHeightKnots));
        if (maximumColorsPerFrame < 1) throw new ArgumentOutOfRangeException(nameof(maximumColorsPerFrame));

        var grid = document.Grid;
        var frames = new List<CarpetCrossPlantingFrameUsage>();
        var frameNumber = 1;
        for (var startY = 0; startY < grid.Height; startY += plantHeightKnots, frameNumber++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var endY = (int)Math.Min(grid.Height, (long)startY + plantHeightKnots);
            var counts = new long[document.Palette.Count];
            for (var y = startY; y < endY; y++)
            for (var x = 0; x < grid.Width; x++)
            {
                if ((x & 0x3FFF) == 0) cancellationToken.ThrowIfCancellationRequested();
                var paletteIndex = grid.GetColorIndex(x, y);
                if ((uint)paletteIndex >= (uint)counts.Length)
                    throw new InvalidDataException($"Knot ({x}, {y}) references palette index {paletteIndex}, outside the document palette.");
                counts[paletteIndex]++;
            }

            var colors = Enumerable.Range(0, counts.Length)
                .Where(index => counts[index] > 0)
                .Select(index => new CarpetCrossPlantingColorUsage(index, counts[index]))
                .ToArray();
            frames.Add(new CarpetCrossPlantingFrameUsage(
                frameNumber,
                startY,
                endY,
                Array.AsReadOnly(colors),
                colors.Length <= maximumColorsPerFrame));
        }

        return new CarpetCrossPlantingReport(
            plantHeightKnots,
            maximumColorsPerFrame,
            frames.AsReadOnly());
    }
}
