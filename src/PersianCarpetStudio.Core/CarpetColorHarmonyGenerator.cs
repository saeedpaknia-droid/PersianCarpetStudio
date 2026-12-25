namespace PersianCarpetStudio.Core;

public enum CarpetColorHarmonyKind
{
    Monochromatic,
    Analogous,
    Complementary,
    SplitComplementary,
    Triadic,
    Tetradic
}

/// <summary>Generates palette candidates from standard hue-harmony relationships.</summary>
public static class CarpetColorHarmonyGenerator
{
    public static IReadOnlyList<PaletteColor> Generate(
        PaletteColor source,
        CarpetColorHarmonyKind harmony,
        int shadesPerHue = 1)
    {
        if (!Enum.IsDefined(harmony)) throw new ArgumentOutOfRangeException(nameof(harmony));
        if (shadesPerHue is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(shadesPerHue));

        var hsl = ToHsl(source);
        var offsets = harmony switch
        {
            CarpetColorHarmonyKind.Monochromatic => new[] { 0d },
            CarpetColorHarmonyKind.Analogous => new[] { -30d, -15d, 0d, 15d, 30d },
            CarpetColorHarmonyKind.Complementary => new[] { 0d, 180d },
            CarpetColorHarmonyKind.SplitComplementary => new[] { 0d, 150d, 210d },
            CarpetColorHarmonyKind.Triadic => new[] { 0d, 120d, 240d },
            CarpetColorHarmonyKind.Tetradic => new[] { 0d, 90d, 180d, 270d },
            _ => throw new ArgumentOutOfRangeException(nameof(harmony))
        };

        var result = new List<PaletteColor>(offsets.Length * shadesPerHue);
        for (var hueIndex = 0; hueIndex < offsets.Length; hueIndex++)
        for (var shade = 0; shade < shadesPerHue; shade++)
        {
            var lightness = shadesPerHue == 1
                ? hsl.Lightness
                : Math.Clamp(
                    hsl.Lightness - 0.24 + 0.48 * shade / (shadesPerHue - 1d),
                    0.08, 0.92);
            result.Add(FromHsl(
                NormalizeHue(hsl.Hue + offsets[hueIndex]),
                hsl.Saturation,
                lightness,
                source.Alpha));
        }

        return result.AsReadOnly();
    }

    public static CarpetPalette GeneratePalette(
        PaletteColor source,
        CarpetColorHarmonyKind harmony,
        int shadesPerHue = 1) =>
        new(Generate(source, harmony, shadesPerHue));

    private readonly record struct Hsl(double Hue, double Saturation, double Lightness);

    private static Hsl ToHsl(PaletteColor color)
    {
        var red = color.Red / 255d;
        var green = color.Green / 255d;
        var blue = color.Blue / 255d;
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var delta = max - min;
        var lightness = (max + min) / 2d;
        if (delta <= 1e-12) return new Hsl(0, 0, lightness);

        var saturation = delta / (1 - Math.Abs(2 * lightness - 1));
        var hue = max == red
            ? 60 * (((green - blue) / delta) % 6)
            : max == green
                ? 60 * ((blue - red) / delta + 2)
                : 60 * ((red - green) / delta + 4);
        return new Hsl(NormalizeHue(hue), saturation, lightness);
    }

    private static PaletteColor FromHsl(double hue, double saturation, double lightness, byte alpha)
    {
        var chroma = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        var section = hue / 60d;
        var x = chroma * (1 - Math.Abs(section % 2 - 1));
        var (red, green, blue) = section switch
        {
            < 1 => (chroma, x, 0d),
            < 2 => (x, chroma, 0d),
            < 3 => (0d, chroma, x),
            < 4 => (0d, x, chroma),
            < 5 => (x, 0d, chroma),
            _ => (chroma, 0d, x)
        };
        var match = lightness - chroma / 2d;
        return new PaletteColor(
            ToByte(red + match),
            ToByte(green + match),
            ToByte(blue + match),
            alpha);
    }

    private static double NormalizeHue(double hue)
    {
        hue %= 360;
        return hue < 0 ? hue + 360 : hue;
    }

    private static byte ToByte(double value) =>
        (byte)Math.Clamp((int)Math.Round(value * 255, MidpointRounding.AwayFromZero), 0, 255);
}
