namespace PersianCarpetStudio.Core;

public sealed record CarpetVintageOptions(
    double Intensity = 0.65,
    double Warmth = 0.25,
    double Fade = 0.08);

public sealed record CarpetVintageResult(
    CarpetDocument Document,
    int ChangedPaletteColors,
    int AffectedKnotCount);

/// <summary>
/// Applies a palette-only vintage/sepia treatment. Knot indices, grid geometry,
/// semantic regions, yarn profiles and stock movements are preserved exactly.
/// </summary>
public static class CarpetVintageEffect
{
    public static CarpetVintageResult Apply(
        CarpetDocument source,
        CarpetVintageOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        options ??= new CarpetVintageOptions();
        Validate(options);

        var transformed = new PaletteColor[source.Palette.Count];
        var changedColors = 0;
        for (var index = 0; index < transformed.Length; index++)
        {
            var original = source.Palette[index];
            var sepiaRed = 0.393 * original.Red + 0.769 * original.Green + 0.189 * original.Blue;
            var sepiaGreen = 0.349 * original.Red + 0.686 * original.Green + 0.168 * original.Blue;
            var sepiaBlue = 0.272 * original.Red + 0.534 * original.Green + 0.131 * original.Blue;

            var red = original.Red + (sepiaRed - original.Red) * options.Intensity;
            var green = original.Green + (sepiaGreen - original.Green) * options.Intensity;
            var blue = original.Blue + (sepiaBlue - original.Blue) * options.Intensity;

            // Positive warmth shifts toward amber; negative warmth shifts toward cool blue.
            red += options.Warmth * 28;
            green += options.Warmth * 8;
            blue -= options.Warmth * 24;

            // Fade gently lifts dark tones toward paper white without changing alpha.
            red += (255 - red) * options.Fade;
            green += (255 - green) * options.Fade;
            blue += (255 - blue) * options.Fade;

            var result = new PaletteColor(
                ToByte(red), ToByte(green), ToByte(blue), original.Alpha);
            transformed[index] = result;
            if (result != original) changedColors++;
        }

        var palette = new CarpetPalette(transformed);
        var document = new CarpetDocument(
            source.Name, source.Grid, palette, source.Density,
            source.Regions, source.YarnProfiles, source.YarnStockMovements);

        long affected = 0;
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
            if (transformed[source.Grid.GetColorIndex(x, y)] != source.Palette[source.Grid.GetColorIndex(x, y)])
                affected++;

        return new CarpetVintageResult(document, changedColors, checked((int)Math.Min(affected, int.MaxValue)));
    }

    private static void Validate(CarpetVintageOptions options)
    {
        if (!double.IsFinite(options.Intensity) || options.Intensity is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(options.Intensity));
        if (!double.IsFinite(options.Warmth) || options.Warmth is < -1 or > 1)
            throw new ArgumentOutOfRangeException(nameof(options.Warmth));
        if (!double.IsFinite(options.Fade) || options.Fade is < 0 or > 0.5)
            throw new ArgumentOutOfRangeException(nameof(options.Fade));
    }

    private static byte ToByte(double value) =>
        (byte)Math.Clamp((int)Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);
}
