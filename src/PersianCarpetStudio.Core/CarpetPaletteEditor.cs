namespace PersianCarpetStudio.Core;
public static class CarpetPaletteEditor
{
    public static CarpetDocument ReplaceColor(CarpetDocument source, int index, PaletteColor color)
    {
        ArgumentNullException.ThrowIfNull(source);
        if ((uint)index >= (uint)source.Palette.Count) throw new ArgumentOutOfRangeException(nameof(index));
        var colors = source.Palette.ToArray();
        colors[index] = color;
        return new CarpetDocument(source.Name, source.Grid, new CarpetPalette(colors), source.Density, source.Regions, source.YarnProfiles, source.YarnStockMovements);
    }

    public static (CarpetDocument Document, int Index) AddColor(CarpetDocument source, PaletteColor color)
    {
        ArgumentNullException.ThrowIfNull(source);
        var existing = source.Palette.Find(color);
        if (existing >= 0) return (source, existing);
        if (source.Palette.Count >= CarpetPalette.MaximumWeavingColorCount)
            throw new InvalidOperationException($"The palette already contains the maximum of {CarpetPalette.MaximumWeavingColorCount} colors.");
        var colors = source.Palette.ToArray().Append(color).ToArray();
        return (new CarpetDocument(source.Name, source.Grid, new CarpetPalette(colors), source.Density, source.Regions, source.YarnProfiles, source.YarnStockMovements), colors.Length - 1);
    }

    public static CarpetDocument RemoveUnusedColor(CarpetDocument source, int index)
    {
        ArgumentNullException.ThrowIfNull(source);
        if ((uint)index >= (uint)source.Palette.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (source.Palette.Count == 1) throw new InvalidOperationException("The last palette color cannot be removed.");
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
            if (source.Grid.GetColorIndex(x, y) == index)
                throw new InvalidOperationException("This color is used by at least one knot. Recolor those knots before removing it.");

        if (source.YarnStockMovements.Any(movement => movement.PaletteIndex == index))
            throw new InvalidOperationException("This color has yarn stock history. Keep the palette entry so its purchase and consumption records remain traceable.");

        var colors = source.Palette.ToArray().Where((_, colorIndex) => colorIndex != index).ToArray();
        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var oldIndex = source.Grid.GetColorIndex(x, y);
            grid.SetColorIndex(x, y, oldIndex > index ? oldIndex - 1 : oldIndex);
        }
        var profiles = new Dictionary<int, YarnMaterialProfile>();
        foreach (var pair in source.YarnProfiles)
        {
            if (pair.Key == index) continue;
            profiles[pair.Key > index ? pair.Key - 1 : pair.Key] = pair.Value;
        }
        var movements = source.YarnStockMovements
            .Select(movement => movement with
            {
                PaletteIndex = movement.PaletteIndex > index ? movement.PaletteIndex - 1 : movement.PaletteIndex
            })
            .ToArray();
        return new CarpetDocument(source.Name, grid, new CarpetPalette(colors), source.Density,
            source.Regions, profiles, movements);
    }
}
