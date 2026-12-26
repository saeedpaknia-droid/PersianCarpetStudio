namespace PersianCarpetStudio.Core;

public readonly record struct CarpetCreelAssignment(int PaletteIndex, int CreelNumber);

public sealed record CarpetCreelMapResult(
    CarpetDocument Document,
    IReadOnlyList<CarpetCreelAssignment> AssignmentsByCreel,
    IReadOnlyDictionary<int, int> NewPaletteIndexByOldIndex);

/// <summary>
/// Reorders palette indices into creel-machine order while remapping every knot,
/// yarn profile and stock transaction. Unassigned colors are retained after assigned slots.
/// </summary>
public static class CarpetCreelMap
{
    public static CarpetCreelMapResult Apply(
        CarpetDocument source,
        IEnumerable<CarpetCreelAssignment> assignments)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(assignments);

        var requested = assignments.ToArray();
        var seenPaletteIndices = new HashSet<int>();
        var seenCreelNumbers = new HashSet<int>();
        foreach (var assignment in requested)
        {
            if ((uint)assignment.PaletteIndex >= (uint)source.Palette.Count)
                throw new ArgumentOutOfRangeException(nameof(assignments),
                    $"Palette index {assignment.PaletteIndex} is outside the source palette.");
            if (assignment.CreelNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(assignments),
                    "Creel numbers are one-based positive integers.");
            if (!seenPaletteIndices.Add(assignment.PaletteIndex))
                throw new ArgumentException("A palette color cannot be assigned to more than one creel.", nameof(assignments));
            if (!seenCreelNumbers.Add(assignment.CreelNumber))
                throw new ArgumentException("A creel position cannot be assigned to more than one palette color.", nameof(assignments));
        }

        var orderedOldIndices = requested
            .OrderBy(item => item.CreelNumber)
            .ThenBy(item => item.PaletteIndex)
            .Select(item => item.PaletteIndex)
            .Concat(Enumerable.Range(0, source.Palette.Count).Where(index => !seenPaletteIndices.Contains(index)))
            .ToArray();

        var remap = new int[source.Palette.Count];
        var colors = new PaletteColor[source.Palette.Count];
        for (var newIndex = 0; newIndex < orderedOldIndices.Length; newIndex++)
        {
            var oldIndex = orderedOldIndices[newIndex];
            remap[oldIndex] = newIndex;
            colors[newIndex] = source.Palette[oldIndex];
        }

        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
            grid.SetColorIndex(x, y, remap[source.Grid.GetColorIndex(x, y)]);

        var profiles = source.YarnProfiles.ToDictionary(
            pair => remap[pair.Key],
            pair => pair.Value);
        var movements = source.YarnStockMovements
            .Select(movement => movement with { PaletteIndex = remap[movement.PaletteIndex] })
            .ToArray();

        var document = new CarpetDocument(source.Name, grid, new CarpetPalette(colors),
            source.Density, source.Regions, profiles, movements);
        var orderedAssignments = requested
            .OrderBy(item => item.CreelNumber)
            .ThenBy(item => item.PaletteIndex)
            .ToArray();
        var mapping = Enumerable.Range(0, remap.Length)
            .ToDictionary(index => index, index => remap[index]);

        return new CarpetCreelMapResult(document, Array.AsReadOnly(orderedAssignments),
            new System.Collections.ObjectModel.ReadOnlyDictionary<int, int>(mapping));
    }
}
