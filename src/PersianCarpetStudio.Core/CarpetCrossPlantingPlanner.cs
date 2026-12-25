namespace PersianCarpetStudio.Core;

public sealed record CarpetPlantSlotAssignment(int PaletteIndex, int PlantSlot);

public sealed record CarpetCrossPlantingPlan(
    int AvailablePlantSlots,
    int RequiredPlantSlots,
    IReadOnlyList<CarpetPlantSlotAssignment> Assignments)
{
    public bool FitsAvailablePlants => RequiredPlantSlots <= AvailablePlantSlots;
}

/// <summary>
/// Assigns palette colors to stable plant slots. Colors that appear in the same frame
/// cannot share a slot. Deterministic DSATUR greedy coloring provides a useful schedule
/// baseline, but does not claim an optimal graph coloring.
/// </summary>
public static class CarpetCrossPlantingPlanner
{
    public static CarpetCrossPlantingPlan Plan(
        CarpetCrossPlantingReport report,
        int availablePlantSlots,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (availablePlantSlots < 1)
            throw new ArgumentOutOfRangeException(nameof(availablePlantSlots));

        var graph = new Dictionary<int, HashSet<int>>();
        foreach (var frame in report.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var colors = frame.Colors.Select(item => item.PaletteIndex).Distinct().Order().ToArray();
            foreach (var color in colors)
                if (!graph.ContainsKey(color)) graph[color] = [];
            for (var i = 0; i < colors.Length; i++)
            for (var j = i + 1; j < colors.Length; j++)
            {
                graph[colors[i]].Add(colors[j]);
                graph[colors[j]].Add(colors[i]);
            }
        }

        var assigned = new Dictionary<int, int>();
        while (assigned.Count < graph.Count)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var next = graph.Keys
                .Where(color => !assigned.ContainsKey(color))
                .Select(color => new
                {
                    Color = color,
                    Saturation = graph[color].Where(assigned.ContainsKey)
                        .Select(neighbor => assigned[neighbor]).Distinct().Count(),
                    Degree = graph[color].Count
                })
                .OrderByDescending(item => item.Saturation)
                .ThenByDescending(item => item.Degree)
                .ThenBy(item => item.Color)
                .First();

            var used = graph[next.Color]
                .Where(assigned.ContainsKey)
                .Select(neighbor => assigned[neighbor])
                .ToHashSet();
            var slot = 1;
            while (used.Contains(slot)) slot++;
            assigned.Add(next.Color, slot);
        }

        var required = assigned.Count == 0 ? 0 : assigned.Values.Max();
        var result = assigned.OrderBy(pair => pair.Value).ThenBy(pair => pair.Key)
            .Select(pair => new CarpetPlantSlotAssignment(pair.Key, pair.Value)).ToArray();
        return new CarpetCrossPlantingPlan(
            availablePlantSlots, required, Array.AsReadOnly(result));
    }
}
