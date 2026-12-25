namespace PersianCarpetStudio.Core;

/// <summary>Perceptually smoother arithmetic color operations using linear-light sRGB.</summary>
public static class CarpetPaletteColorMath
{
    public static PaletteColor Average(IEnumerable<PaletteColor> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        var values = colors.ToArray();
        if (values.Length == 0)
            throw new ArgumentException("At least one color is required.", nameof(colors));

        var red = 0d;
        var green = 0d;
        var blue = 0d;
        var alpha = 0d;
        foreach (var color in values)
        {
            red += ToLinear(color.Red / 255d);
            green += ToLinear(color.Green / 255d);
            blue += ToLinear(color.Blue / 255d);
            alpha += color.Alpha;
        }

        return new PaletteColor(
            ToByte(FromLinear(red / values.Length) * 255d),
            ToByte(FromLinear(green / values.Length) * 255d),
            ToByte(FromLinear(blue / values.Length) * 255d),
            ToByte(alpha / values.Length));
    }

    private static double ToLinear(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double FromLinear(double value) =>
        value <= 0.0031308 ? value * 12.92 : 1.055 * Math.Pow(value, 1 / 2.4) - 0.055;

    private static byte ToByte(double value) =>
        (byte)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);
}
