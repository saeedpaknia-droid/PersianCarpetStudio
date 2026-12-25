namespace PersianCarpetStudio.Core;

[Flags]
public enum CarpetBorderSides
{
    None = 0,
    Top = 1,
    Bottom = 2,
    Left = 4,
    Right = 8,
    All = Top | Bottom | Left | Right
}

/// <summary>One inward-growing border band. Width is measured in knots.</summary>
public sealed record CarpetBorderWizardLayer(int WidthKnots, int PaletteIndex);

/// <summary>Validated instructions for building a multi-band frame on an indexed carpet map.</summary>
public sealed record CarpetBorderWizardOptions(
    CarpetBorderSides Sides,
    IReadOnlyList<CarpetBorderWizardLayer> Layers,
    bool PreserveCornerMotifs = true);

/// <summary>
/// Creates a multi-band rectangular frame on a copy of the indexed knot map.
/// The outermost layer is applied first; later layers are placed inward.
/// No source cells outside selected sides are changed.
/// </summary>
public static class CarpetBorderWizard
{
    public static KnotGrid Apply(KnotGrid source, int paletteCount, CarpetBorderWizardOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount < 1) throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if ((options.Sides & ~CarpetBorderSides.All) != 0)
            throw new ArgumentOutOfRangeException(nameof(options), "Border side flags are invalid.");
        if (options.Sides == CarpetBorderSides.None)
            throw new ArgumentException("Select at least one border side.", nameof(options));
        if (options.Layers is null || options.Layers.Count is < 1 or > 32)
            throw new ArgumentException("A border must contain between 1 and 32 layers.", nameof(options));

        long totalWidth = 0;
        foreach (var layer in options.Layers)
        {
            if (layer is null || layer.WidthKnots < 1 ||
                (uint)layer.PaletteIndex >= (uint)paletteCount)
                throw new ArgumentException("Every border layer needs a positive width and a valid palette color.", nameof(options));
            totalWidth += layer.WidthKnots;
        }

        if ((options.Sides.HasFlag(CarpetBorderSides.Left) || options.Sides.HasFlag(CarpetBorderSides.Right)) &&
            totalWidth * (options.Sides.HasFlag(CarpetBorderSides.Left) && options.Sides.HasFlag(CarpetBorderSides.Right) ? 2 : 1) >= source.Width)
            throw new ArgumentException("Border layers would consume the map's full width.", nameof(options));
        if ((options.Sides.HasFlag(CarpetBorderSides.Top) || options.Sides.HasFlag(CarpetBorderSides.Bottom)) &&
            totalWidth * (options.Sides.HasFlag(CarpetBorderSides.Top) && options.Sides.HasFlag(CarpetBorderSides.Bottom) ? 2 : 1) >= source.Height)
            throw new ArgumentException("Border layers would consume the map's full height.", nameof(options));

        var result = new KnotGrid(source.Width, source.Height);
        var original = source.ToArray();
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var distance = int.MaxValue;
            if (options.Sides.HasFlag(CarpetBorderSides.Left)) distance = Math.Min(distance, x);
            if (options.Sides.HasFlag(CarpetBorderSides.Right)) distance = Math.Min(distance, source.Width - 1 - x);
            if (options.Sides.HasFlag(CarpetBorderSides.Top)) distance = Math.Min(distance, y);
            if (options.Sides.HasFlag(CarpetBorderSides.Bottom)) distance = Math.Min(distance, source.Height - 1 - y);

            var layerStart = 0;
            var selected = -1;
            for (var index = 0; index < options.Layers.Count; index++)
            {
                var layerEnd = layerStart + options.Layers[index].WidthKnots;
                if (distance >= layerStart && distance < layerEnd)
                {
                    selected = index;
                    break;
                }
                layerStart = layerEnd;
            }

            var isCorner = (x < totalWidth || x >= source.Width - totalWidth) &&
                           (y < totalWidth || y >= source.Height - totalWidth);
            if (selected >= 0 && !(options.PreserveCornerMotifs && isCorner &&
                options.Sides != CarpetBorderSides.All))
                result.SetColorIndex(x, y, options.Layers[selected].PaletteIndex);
            else
                result.SetColorIndex(x, y, original[y * source.Width + x]);
        }
        return result;
    }
}
