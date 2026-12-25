namespace PersianCarpetStudio.Core;

public sealed record CarpetRasterMotifImportOptions
{
    public bool UseFloydSteinbergDithering { get; init; } = true;
    public PaletteColor BackgroundColor { get; init; } = new(255, 255, 255);
    public int MaximumDimension { get; init; } = 4096;
    public int MaximumKnots { get; init; } = CarpetMotifLibraryFile.MaximumMotifKnots;
}

public sealed record CarpetRasterMotifImportResult(
    KnotGrid Grid,
    double MeanDeltaE76,
    double MaximumDeltaE76,
    long OpaquePixelCount,
    long TransparentPixelCount,
    bool DitheringApplied);

/// <summary>
/// Converts a raster motif into the active indexed carpet palette using CIE Lab nearest-color matching
/// and optional Floyd-Steinberg error diffusion. Input pixels are tightly packed RGBA bytes.
/// </summary>
public static class CarpetRasterMotifImporter
{
    private readonly record struct Lab(double L, double A, double B);

    public static CarpetRasterMotifImportResult ImportRgba(
        int width,
        int height,
        ReadOnlySpan<byte> rgba,
        CarpetPalette palette,
        CarpetRasterMotifImportOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(palette);
        options ??= new CarpetRasterMotifImportOptions();
        if (width <= 0 || height <= 0 || width > options.MaximumDimension || height > options.MaximumDimension ||
            (long)width * height > options.MaximumKnots)
            throw new ArgumentOutOfRangeException(nameof(width), "Raster dimensions exceed the configured import limits.");
        if (options.MaximumDimension is < 1 or > 16384 ||
            options.MaximumKnots is < 1 or > CarpetMotifLibraryFile.MaximumMotifKnots)
            throw new ArgumentOutOfRangeException(nameof(options));
        if (palette.Count is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentException("The target palette must contain between 1 and 256 colors.", nameof(palette));
        if (rgba.Length != checked(width * height * 4))
            throw new ArgumentException("RGBA data length does not match the raster dimensions.", nameof(rgba));

        var paletteLab = palette.ToArray().Select(ToLab).ToArray();
        var grid = new KnotGrid(width, height);
        var currentError = new Lab[width + 2];
        var nextError = new Lab[width + 2];
        double totalDelta = 0;
        var maximumDelta = 0d;
        long opaque = 0;
        long transparent = 0;

        for (var y = 0; y < height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var x = 0; x < width; x++)
            {
                var offset = checked((y * width + x) * 4);
                var alpha = rgba[offset + 3] / 255d;
                if (alpha >= 0.999) opaque++;
                else transparent++;

                var source = new PaletteColor(
                    Blend(rgba[offset], options.BackgroundColor.Red, alpha),
                    Blend(rgba[offset + 1], options.BackgroundColor.Green, alpha),
                    Blend(rgba[offset + 2], options.BackgroundColor.Blue, alpha));
                var originalLab = ToLab(source);
                var adjusted = options.UseFloydSteinbergDithering
                    ? Add(originalLab, currentError[x + 1])
                    : originalLab;
                var nearest = FindNearest(adjusted, paletteLab);
                grid.SetColorIndex(x, y, nearest.Index);

                var delta = DeltaE(originalLab, paletteLab[nearest.Index]);
                totalDelta += delta;
                maximumDelta = Math.Max(maximumDelta, delta);

                if (options.UseFloydSteinbergDithering)
                {
                    var error = Subtract(adjusted, paletteLab[nearest.Index]);
                    currentError[x + 2] = Add(currentError[x + 2], Scale(error, 7d / 16));
                    nextError[x] = Add(nextError[x], Scale(error, 3d / 16));
                    nextError[x + 1] = Add(nextError[x + 1], Scale(error, 5d / 16));
                    nextError[x + 2] = Add(nextError[x + 2], Scale(error, 1d / 16));
                }
            }

            (currentError, nextError) = (nextError, currentError);
            Array.Clear(nextError, 0, nextError.Length);
        }

        var count = checked((long)width * height);
        return new CarpetRasterMotifImportResult(
            grid,
            totalDelta / count,
            maximumDelta,
            opaque,
            transparent,
            options.UseFloydSteinbergDithering);
    }

    private static (int Index, double Distance) FindNearest(Lab target, IReadOnlyList<Lab> palette)
    {
        var bestIndex = 0;
        var bestDistance = double.PositiveInfinity;
        for (var index = 0; index < palette.Count; index++)
        {
            var distance = DeltaE(target, palette[index]);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = index;
            }
        }
        return (bestIndex, bestDistance);
    }

    private static double DeltaE(Lab first, Lab second)
    {
        var dl = first.L - second.L;
        var da = first.A - second.A;
        var db = first.B - second.B;
        return Math.Sqrt(dl * dl + da * da + db * db);
    }

    private static Lab Add(Lab first, Lab second) =>
        new(first.L + second.L, first.A + second.A, first.B + second.B);

    private static Lab Subtract(Lab first, Lab second) =>
        new(first.L - second.L, first.A - second.A, first.B - second.B);

    private static Lab Scale(Lab value, double factor) =>
        new(value.L * factor, value.A * factor, value.B * factor);

    private static byte Blend(byte source, byte background, double alpha) =>
        (byte)Math.Clamp(Math.Round(source * alpha + background * (1 - alpha)), 0, 255);

    private static Lab ToLab(PaletteColor color)
    {
        var red = Linearize(color.Red / 255d);
        var green = Linearize(color.Green / 255d);
        var blue = Linearize(color.Blue / 255d);
        var x = (red * 0.4124564 + green * 0.3575761 + blue * 0.1804375) / 0.95047;
        var y = red * 0.2126729 + green * 0.7151522 + blue * 0.0721750;
        var z = (red * 0.0193339 + green * 0.1191920 + blue * 0.9503041) / 1.08883;
        var fx = Pivot(x);
        var fy = Pivot(y);
        var fz = Pivot(z);
        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double Linearize(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double Pivot(double value)
    {
        const double delta = 6d / 29;
        return value > delta * delta * delta
            ? Math.Cbrt(value)
            : value / (3 * delta * delta) + 4d / 29;
    }
}
