namespace PersianCarpetStudio.Core;

public enum CarpetGradientDirection
{
    Horizontal,
    Vertical,
    Diagonal,
    Radial,
    Contour
}

public sealed record CarpetGradientResult(
    CarpetDocument Document,
    IReadOnlyList<int> GradientPaletteIndices,
    int ChangedKnotCount);

/// <summary>
/// Fills a knot-aligned region with a quantized color gradient. New colors are appended
/// to the palette, preserving every pre-existing palette index and the exact colors of
/// all knots outside the requested region.
/// </summary>
public static class CarpetGradientGenerator
{
    public static CarpetGradientResult Apply(
        CarpetDocument source,
        CarpetRegion region,
        int startPaletteIndex,
        int endPaletteIndex,
        int steps,
        CarpetGradientDirection direction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(region);
        if ((uint)startPaletteIndex >= (uint)source.Palette.Count)
            throw new ArgumentOutOfRangeException(nameof(startPaletteIndex));
        if ((uint)endPaletteIndex >= (uint)source.Palette.Count)
            throw new ArgumentOutOfRangeException(nameof(endPaletteIndex));
        if (steps is < 2 or > 256) throw new ArgumentOutOfRangeException(nameof(steps));
        if (!Enum.IsDefined(direction)) throw new ArgumentOutOfRangeException(nameof(direction));
        region.ValidateAgainst(source.Grid);

        var start = source.Palette[startPaletteIndex];
        var end = source.Palette[endPaletteIndex];
        var colors = source.Palette.ToArray().ToList();
        var paletteLookup = new Dictionary<PaletteColor, int>();
        for (var index = 0; index < colors.Count; index++)
            paletteLookup.TryAdd(colors[index], index);
        var gradientIndices = new int[steps];

        for (var index = 0; index < steps; index++)
        {
            var t = index / (steps - 1d);
            var color = InterpolateLinearSrgb(start, end, t);
            if (!paletteLookup.TryGetValue(color, out var paletteIndex))
            {
                if (colors.Count >= CarpetPalette.MaximumWeavingColorCount)
                    throw new InvalidOperationException(
                        $"The gradient would exceed the {CarpetPalette.MaximumWeavingColorCount}-color weaving palette limit.");
                paletteIndex = colors.Count;
                colors.Add(color);
                paletteLookup.Add(color, paletteIndex);
            }
            gradientIndices[index] = paletteIndex;
        }

        var palette = new CarpetPalette(colors);
        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
            grid.SetColorIndex(x, y, source.Grid.GetColorIndex(x, y));

        var changed = 0;
        var maximumContourDepth = Math.Max(0, (Math.Min(region.Width, region.Height) - 1) / 2);
        var centerX = region.X + (region.Width - 1) / 2d;
        var centerY = region.Y + (region.Height - 1) / 2d;
        var maximumRadius = Math.Sqrt(
            Math.Pow(Math.Max(centerX - region.X, region.RightExclusive - 1 - centerX), 2) +
            Math.Pow(Math.Max(centerY - region.Y, region.BottomExclusive - 1 - centerY), 2));

        for (var y = region.Y; y < region.BottomExclusive; y++)
        for (var x = region.X; x < region.RightExclusive; x++)
        {
            if (((y - region.Y) * region.Width + x - region.X & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var horizontal = region.Width == 1 ? 0 : (x - region.X) / (region.Width - 1d);
            var vertical = region.Height == 1 ? 0 : (y - region.Y) / (region.Height - 1d);
            var t = direction switch
            {
                CarpetGradientDirection.Horizontal => horizontal,
                CarpetGradientDirection.Vertical => vertical,
                CarpetGradientDirection.Diagonal => (horizontal + vertical) / 2d,
                CarpetGradientDirection.Radial => maximumRadius <= 1e-12
                    ? 0
                    : Math.Sqrt(Math.Pow(x - centerX, 2) + Math.Pow(y - centerY, 2)) / maximumRadius,
                CarpetGradientDirection.Contour => maximumContourDepth == 0
                    ? 0
                    : Math.Min(Math.Min(x - region.X, region.RightExclusive - 1 - x),
                        Math.Min(y - region.Y, region.BottomExclusive - 1 - y)) / (double)maximumContourDepth,
                _ => throw new ArgumentOutOfRangeException(nameof(direction))
            };
            var step = Math.Clamp((int)Math.Round(t * (steps - 1), MidpointRounding.AwayFromZero), 0, steps - 1);
            var colorIndex = gradientIndices[step];
            if (grid.GetColorIndex(x, y) != colorIndex) changed++;
            grid.SetColorIndex(x, y, colorIndex);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var document = new CarpetDocument(source.Name, grid, palette, source.Density,
            source.Regions, source.YarnProfiles, source.YarnStockMovements);
        return new CarpetGradientResult(document, Array.AsReadOnly(gradientIndices), changed);
    }

    private static PaletteColor InterpolateLinearSrgb(PaletteColor start, PaletteColor end, double t)
    {
        static double ToLinear(byte value)
        {
            var channel = value / 255d;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        static byte ToSrgb(double linear)
        {
            var channel = linear <= 0.0031308
                ? linear * 12.92
                : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
            return (byte)Math.Clamp((int)Math.Round(channel * 255, MidpointRounding.AwayFromZero), 0, 255);
        }

        static byte BlendAlpha(byte a, byte b, double amount) =>
            (byte)Math.Clamp((int)Math.Round(a + (b - a) * amount, MidpointRounding.AwayFromZero), 0, 255);

        return new PaletteColor(
            ToSrgb(ToLinear(start.Red) + (ToLinear(end.Red) - ToLinear(start.Red)) * t),
            ToSrgb(ToLinear(start.Green) + (ToLinear(end.Green) - ToLinear(start.Green)) * t),
            ToSrgb(ToLinear(start.Blue) + (ToLinear(end.Blue) - ToLinear(start.Blue)) * t),
            BlendAlpha(start.Alpha, end.Alpha, t));
    }
}
