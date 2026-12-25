namespace PersianCarpetStudio.Core;

public enum CarpetPaletteSortMode
{
    RedGreenBlue,
    PerceptualBrightness,
    Hue
}
public static class CarpetPaletteEditor
{

    /// <summary>Sorts palette entries deterministically and remaps every palette-indexed production record.</summary>
    public static CarpetDocument Sort(CarpetDocument source, CarpetPaletteSortMode mode)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));

        var colors = source.Palette.ToArray();
        var orderedOldIndices = Enumerable.Range(0, colors.Length).ToArray();
        Array.Sort(orderedOldIndices, (left, right) =>
        {
            var a = colors[left];
            var b = colors[right];
            var comparison = mode switch
            {
                CarpetPaletteSortMode.RedGreenBlue => CompareRgb(a, b),
                CarpetPaletteSortMode.PerceptualBrightness => Luminance(a).CompareTo(Luminance(b)),
                CarpetPaletteSortMode.Hue => CompareHue(a, b),
                _ => 0
            };
            return comparison != 0 ? comparison : left.CompareTo(right);
        });

        var oldToNew = new int[colors.Length];
        var sortedColors = new PaletteColor[colors.Length];
        for (var newIndex = 0; newIndex < orderedOldIndices.Length; newIndex++)
        {
            var oldIndex = orderedOldIndices[newIndex];
            oldToNew[oldIndex] = newIndex;
            sortedColors[newIndex] = colors[oldIndex];
        }

        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            grid.SetColorIndex(x, y, oldToNew[source.Grid.GetColorIndex(x, y)]);

        var profiles = source.YarnProfiles.ToDictionary(pair => oldToNew[pair.Key], pair => pair.Value);
        var movements = source.YarnStockMovements
            .Select(movement => movement with { PaletteIndex = oldToNew[movement.PaletteIndex] })
            .ToArray();
        return new CarpetDocument(source.Name, grid, new CarpetPalette(sortedColors), source.Density,
            source.Regions, profiles, movements);
    }

    private static int CompareRgb(PaletteColor a, PaletteColor b)
    {
        var result = a.Red.CompareTo(b.Red);
        if (result != 0) return result;
        result = a.Green.CompareTo(b.Green);
        if (result != 0) return result;
        result = a.Blue.CompareTo(b.Blue);
        return result != 0 ? result : a.Alpha.CompareTo(b.Alpha);
    }

    private static double Luminance(PaletteColor color)
    {
        static double Linear(byte value)
        {
            var channel = value / 255d;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(color.Red) + 0.7152 * Linear(color.Green) + 0.0722 * Linear(color.Blue);
    }

    private static int CompareHue(PaletteColor a, PaletteColor b)
    {
        var ah = Hsv(a);
        var bh = Hsv(b);
        var result = ah.Hue.CompareTo(bh.Hue);
        if (result != 0) return result;
        result = ah.Saturation.CompareTo(bh.Saturation);
        return result != 0 ? result : ah.Value.CompareTo(bh.Value);
    }

    private static (double Hue, double Saturation, double Value) Hsv(PaletteColor color)
    {
        var red = color.Red / 255d;
        var green = color.Green / 255d;
        var blue = color.Blue / 255d;
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var delta = max - min;
        var hue = delta == 0 ? 0 : max == red ? 60 * (((green - blue) / delta) % 6)
            : max == green ? 60 * (((blue - red) / delta) + 2)
            : 60 * (((red - green) / delta) + 4);
        if (hue < 0) hue += 360;
        return (hue, max == 0 ? 0 : delta / max, max);
    }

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
