namespace PersianCarpetStudio.Core;

/// <summary>A color stop located at a normalized position from 0 to 1.</summary>
public sealed record CarpetGradientStop(double Position, int PaletteIndex);

public sealed record CarpetMultiStopGradientResult(
    CarpetDocument Document,
    IReadOnlyList<int> GradientPaletteIndices,
    int ChangedKnotCount);

/// <summary>
/// Builds a quantized gradient through multiple palette colors. Existing palette
/// entries are retained and generated colors are appended without changing old indices.
/// </summary>
public static class CarpetMultiStopGradient
{
    public static CarpetMultiStopGradientResult Apply(
        CarpetDocument source,
        CarpetRegion region,
        IReadOnlyList<CarpetGradientStop> stops,
        int steps,
        CarpetGradientDirection direction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(region);
        ArgumentNullException.ThrowIfNull(stops);
        if (stops.Count is < 2 or > 16)
            throw new ArgumentOutOfRangeException(nameof(stops), "A gradient requires 2 to 16 color stops.");
        if (steps is < 2 or > 256)
            throw new ArgumentOutOfRangeException(nameof(steps));
        if (!Enum.IsDefined(direction))
            throw new ArgumentOutOfRangeException(nameof(direction));
        region.ValidateAgainst(source.Grid);

        var stopColors = new PaletteColor[stops.Count];
        var previousPosition = -1d;
        for (var index = 0; index < stops.Count; index++)
        {
            var stop = stops[index] ?? throw new ArgumentException("Gradient stops cannot contain null entries.", nameof(stops));
            if (!double.IsFinite(stop.Position) || stop.Position is < 0 or > 1 ||
                stop.Position <= previousPosition)
                throw new ArgumentException("Gradient stop positions must be finite, strictly increasing, and between 0 and 1.", nameof(stops));
            if ((uint)stop.PaletteIndex >= (uint)source.Palette.Count)
                throw new ArgumentOutOfRangeException(nameof(stops), $"Stop {index} references an invalid palette index.");
            previousPosition = stop.Position;
            stopColors[index] = source.Palette[stop.PaletteIndex];
        }
        if (stops[0].Position != 0 || stops[^1].Position != 1)
            throw new ArgumentException("The first gradient stop must be at 0 and the last at 1.", nameof(stops));

        var colors = source.Palette.ToArray().ToList();
        var paletteLookup = new Dictionary<PaletteColor, int>();
        for (var index = 0; index < colors.Count; index++)
            paletteLookup.TryAdd(colors[index], index);

        var gradientIndices = new int[steps];
        for (var step = 0; step < steps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var position = step / (steps - 1d);
            var segment = 0;
            while (segment < stops.Count - 2 && position > stops[segment + 1].Position)
                segment++;

            var start = stops[segment];
            var end = stops[segment + 1];
            var amount = (position - start.Position) / (end.Position - start.Position);
            var color = Interpolate(stopColors[segment], stopColors[segment + 1], amount);
            if (!paletteLookup.TryGetValue(color, out var paletteIndex))
            {
                if (colors.Count >= CarpetPalette.MaximumWeavingColorCount)
                    throw new InvalidOperationException(
                        $"The gradient would exceed the {CarpetPalette.MaximumWeavingColorCount}-color weaving palette limit.");
                paletteIndex = colors.Count;
                colors.Add(color);
                paletteLookup.Add(color, paletteIndex);
            }
            gradientIndices[step] = paletteIndex;
        }

        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
            grid.SetColorIndex(x, y, source.Grid.GetColorIndex(x, y));

        var maximumContourDepth = Math.Max(0, (Math.Min(region.Width, region.Height) - 1) / 2);
        var centerX = region.X + (region.Width - 1) / 2d;
        var centerY = region.Y + (region.Height - 1) / 2d;
        var maximumRadius = Math.Sqrt(
            Math.Pow(Math.Max(centerX - region.X, region.RightExclusive - 1 - centerX), 2) +
            Math.Pow(Math.Max(centerY - region.Y, region.BottomExclusive - 1 - centerY), 2));
        var changed = 0;
        for (var y = region.Y; y < region.BottomExclusive; y++)
        for (var x = region.X; x < region.RightExclusive; x++)
        {
            if ((((y - region.Y) * region.Width + x - region.X) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var horizontal = region.Width == 1 ? 0 : (x - region.X) / (region.Width - 1d);
            var vertical = region.Height == 1 ? 0 : (y - region.Y) / (region.Height - 1d);
            var position = direction switch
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
            var step = Math.Clamp((int)Math.Round(position * (steps - 1), MidpointRounding.AwayFromZero), 0, steps - 1);
            var paletteIndex = gradientIndices[step];
            if (grid.GetColorIndex(x, y) != paletteIndex) changed++;
            grid.SetColorIndex(x, y, paletteIndex);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var document = new CarpetDocument(source.Name, grid, new CarpetPalette(colors), source.Density,
            source.Regions, source.YarnProfiles, source.YarnStockMovements);
        return new CarpetMultiStopGradientResult(document, Array.AsReadOnly(gradientIndices), changed);
    }

    private static PaletteColor Interpolate(PaletteColor start, PaletteColor end, double amount)
    {
        static double ToLinear(byte value)
        {
            var channel = value / 255d;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        static byte ToSrgb(double linear)
        {
            var channel = linear <= 0.0031308 ? linear * 12.92 : 1.055 * Math.Pow(linear, 1 / 2.4) - 0.055;
            return (byte)Math.Clamp((int)Math.Round(channel * 255, MidpointRounding.AwayFromZero), 0, 255);
        }

        static byte Blend(byte first, byte second, double t) =>
            (byte)Math.Clamp((int)Math.Round(first + (second - first) * t, MidpointRounding.AwayFromZero), 0, 255);

        return new PaletteColor(
            ToSrgb(ToLinear(start.Red) + (ToLinear(end.Red) - ToLinear(start.Red)) * amount),
            ToSrgb(ToLinear(start.Green) + (ToLinear(end.Green) - ToLinear(start.Green)) * amount),
            ToSrgb(ToLinear(start.Blue) + (ToLinear(end.Blue) - ToLinear(start.Blue)) * amount),
            Blend(start.Alpha, end.Alpha, amount));
    }
}
