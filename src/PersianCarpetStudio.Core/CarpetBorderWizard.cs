namespace PersianCarpetStudio.Core;

/// <summary>One inward-growing border band. Width is measured in knots.</summary>
public sealed record CarpetBorderWizardLayer(int WidthKnots, int PaletteIndex);

/// <summary>Geometry used for the outer boundary of a border.</summary>
public enum CarpetBorderShape
{
    Rectangle,
    Oval,
    Ellipse,
    Circle,
    Octagon
}

/// <summary>Validated instructions for building a multi-band border on an indexed carpet map.</summary>
public sealed record CarpetBorderWizardOptions(
    CarpetBorderSides Sides,
    IReadOnlyList<CarpetBorderWizardLayer> Layers,
    bool PreserveCornerMotifs = true,
    CarpetBorderShape Shape = CarpetBorderShape.Rectangle);

/// <summary>
/// Creates a multi-band border on a copy of the indexed knot map.
/// Rectangle mode retains side-selective behavior. Geometric modes use a centered
/// closed shape and require all sides to be selected.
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
        if (!Enum.IsDefined(options.Shape))
            throw new ArgumentOutOfRangeException(nameof(options), "Border shape is invalid.");
        if (options.Shape != CarpetBorderShape.Rectangle && options.Sides != CarpetBorderSides.All)
            throw new ArgumentException("Geometric border shapes require all four sides.", nameof(options));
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

        if (options.Shape == CarpetBorderShape.Rectangle)
        {
            if ((options.Sides.HasFlag(CarpetBorderSides.Left) || options.Sides.HasFlag(CarpetBorderSides.Right)) &&
                totalWidth * (options.Sides.HasFlag(CarpetBorderSides.Left) && options.Sides.HasFlag(CarpetBorderSides.Right) ? 2 : 1) >= source.Width)
                throw new ArgumentException("Border layers would consume the map's full width.", nameof(options));
            if ((options.Sides.HasFlag(CarpetBorderSides.Top) || options.Sides.HasFlag(CarpetBorderSides.Bottom)) &&
                totalWidth * (options.Sides.HasFlag(CarpetBorderSides.Top) && options.Sides.HasFlag(CarpetBorderSides.Bottom) ? 2 : 1) >= source.Height)
                throw new ArgumentException("Border layers would consume the map's full height.", nameof(options));
        }
        else if (totalWidth * 2 >= Math.Min(source.Width, source.Height))
        {
            throw new ArgumentException("Border layers would consume the geometric shape's interior.", nameof(options));
        }

        var result = new KnotGrid(source.Width, source.Height);
        var original = source.ToArray();
        var radiusX = (source.Width - 1) / 2d;
        var radiusY = (source.Height - 1) / 2d;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var distance = options.Shape == CarpetBorderShape.Rectangle
                ? RectangularDistance(x, y, source.Width, source.Height, options.Sides)
                : GeometricInwardDistance(x, y, radiusX, radiusY, options.Shape);

            var layerStart = 0d;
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
            if (selected >= 0 && !(options.Shape == CarpetBorderShape.Rectangle &&
                options.PreserveCornerMotifs && isCorner && options.Sides != CarpetBorderSides.All))
                result.SetColorIndex(x, y, options.Layers[selected].PaletteIndex);
            else
                result.SetColorIndex(x, y, original[y * source.Width + x]);
        }
        return result;
    }

    private static int RectangularDistance(int x, int y, int width, int height, CarpetBorderSides sides)
    {
        var distance = int.MaxValue;
        if (sides.HasFlag(CarpetBorderSides.Left)) distance = Math.Min(distance, x);
        if (sides.HasFlag(CarpetBorderSides.Right)) distance = Math.Min(distance, width - 1 - x);
        if (sides.HasFlag(CarpetBorderSides.Top)) distance = Math.Min(distance, y);
        if (sides.HasFlag(CarpetBorderSides.Bottom)) distance = Math.Min(distance, height - 1 - y);
        return distance;
    }

    private static double GeometricInwardDistance(
        int x, int y, double radiusX, double radiusY, CarpetBorderShape shape)
    {
        var nx = radiusX <= 0 ? 0 : (x - radiusX) / radiusX;
        var ny = radiusY <= 0 ? 0 : (y - radiusY) / radiusY;
        if (shape == CarpetBorderShape.Circle)
        {
            var radius = Math.Min(radiusX, radiusY);
            var dx = x - radiusX;
            var dy = y - radiusY;
            return radius - Math.Sqrt(dx * dx + dy * dy);
        }

        if (shape == CarpetBorderShape.Octagon)
        {
            var normalizedBoundary = Math.Max(Math.Max(Math.Abs(nx), Math.Abs(ny)),
                (Math.Abs(nx) + Math.Abs(ny)) * 0.7071067811865476);
            return (1 - normalizedBoundary) * Math.Min(radiusX, radiusY);
        }

        var rho = Math.Sqrt(nx * nx + ny * ny);
        if (rho <= 1e-12) return Math.Min(radiusX, radiusY);
        var radialBoundary = 1 / Math.Sqrt(
            nx * nx / (radiusX * radiusX) + ny * ny / (radiusY * radiusY));
        return (1 - rho) * radialBoundary;
    }
}
