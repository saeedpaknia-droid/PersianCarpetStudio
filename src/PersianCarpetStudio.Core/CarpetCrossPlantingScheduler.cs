namespace PersianCarpetStudio.Core;

public sealed record CarpetCrossPlantingScheduledColor(
    int PaletteIndex,
    int PlantSlot,
    long KnotCount);

public sealed record CarpetCrossPlantingFrameSchedule(
    int FrameNumber,
    int StartRow,
    int EndRowExclusive,
    bool WithinColorLimit,
    bool FitsAvailablePlantSlots,
    IReadOnlyList<CarpetCrossPlantingScheduledColor> Colors);

public sealed record CarpetCrossPlantingSchedule(
    int AvailablePlantSlots,
    int RequiredPlantSlots,
    IReadOnlyList<CarpetCrossPlantingFrameSchedule> Frames)
{
    public int FramesOverPlantCapacity => Frames.Count(frame => !frame.FitsAvailablePlantSlots);
    public int FramesOverColorLimit => Frames.Count(frame => !frame.WithinColorLimit);
}

/// <summary>
/// Expands stable color-to-plant assignments into a per-frame production schedule.
/// It validates that no two colors in the same frame are assigned to the same slot.
/// </summary>
public static class CarpetCrossPlantingScheduler
{
    public static CarpetCrossPlantingSchedule Build(
        CarpetCrossPlantingReport report,
        CarpetCrossPlantingPlan plan,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.AvailablePlantSlots < 1)
            throw new ArgumentOutOfRangeException(nameof(plan));
        if (plan.RequiredPlantSlots < 0)
            throw new ArgumentOutOfRangeException(nameof(plan));

        var slots = new Dictionary<int, int>();
        foreach (var assignment in plan.Assignments)
        {
            if (assignment.PaletteIndex < 0 || assignment.PlantSlot < 1)
                throw new ArgumentException("Plant assignments must contain non-negative colors and positive slots.", nameof(plan));
            if (!slots.TryAdd(assignment.PaletteIndex, assignment.PlantSlot))
                throw new ArgumentException($"Palette color {assignment.PaletteIndex} has multiple plant assignments.", nameof(plan));
        }

        var frames = new List<CarpetCrossPlantingFrameSchedule>(report.Frames.Count);
        var frameNumbers = new HashSet<int>();
        foreach (var frame in report.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (frame.FrameNumber < 1 || !frameNumbers.Add(frame.FrameNumber))
                throw new ArgumentException("Frame numbers must be positive and unique.", nameof(report));
            if (frame.StartRow < 0 || frame.EndRowExclusive <= frame.StartRow)
                throw new ArgumentException("Frame row bounds must be non-negative and non-empty.", nameof(report));
            var scheduled = new List<CarpetCrossPlantingScheduledColor>(frame.Colors.Count);
            var usedSlots = new HashSet<int>();
            var framePaletteIndexes = new HashSet<int>();
            foreach (var color in frame.Colors)
            {
                if (color.PaletteIndex < 0 || !framePaletteIndexes.Add(color.PaletteIndex))
                    throw new ArgumentException("Frame palette indices must be non-negative and unique.", nameof(report));
                if (color.KnotCount < 0)
                    throw new ArgumentException("Frame knot counts cannot be negative.", nameof(report));
                if (!slots.TryGetValue(color.PaletteIndex, out var slot))
                    throw new ArgumentException($"Palette color {color.PaletteIndex} has no plant-slot assignment.", nameof(plan));
                if (!usedSlots.Add(slot))
                    throw new ArgumentException($"Frame {frame.FrameNumber} assigns multiple colors to Plant {slot}.", nameof(plan));
                scheduled.Add(new CarpetCrossPlantingScheduledColor(color.PaletteIndex, slot, color.KnotCount));
            }

            frames.Add(new CarpetCrossPlantingFrameSchedule(
                frame.FrameNumber,
                frame.StartRow,
                frame.EndRowExclusive,
                frame.WithinColorLimit,
                scheduled.All(item => item.PlantSlot <= plan.AvailablePlantSlots),
                Array.AsReadOnly(scheduled.OrderBy(item => item.PlantSlot).ToArray())));
        }

        return new CarpetCrossPlantingSchedule(
            plan.AvailablePlantSlots,
            plan.RequiredPlantSlots,
            Array.AsReadOnly(frames.ToArray()));
    }
}
