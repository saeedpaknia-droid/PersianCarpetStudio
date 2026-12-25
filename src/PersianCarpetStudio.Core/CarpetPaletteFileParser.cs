using System.Globalization;

namespace PersianCarpetStudio.Core;

/// <summary>Reads the plain-text BOORIA_Palette exchange format into the studio palette model.</summary>
public static class CarpetPaletteFileParser
{
    public const string Header = "BOORIA_Palette";

    public static CarpetPalette ParseBooriaText(string text, int maximumColors = CarpetPalette.MaximumWeavingColorCount)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (maximumColors is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(maximumColors));

        var lines = text.Split(['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 3 || !string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new FormatException("The Booria palette header is invalid.");
        if (!int.TryParse(lines[1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
            count is < 1 || count > maximumColors)
            throw new FormatException($"The palette count must be between 1 and {maximumColors}.");
        if (lines.Length != count + 2)
            throw new FormatException($"The palette declares {count} colors but contains {lines.Length - 2} rows.");

        var colors = new PaletteColor[count];
        for (var index = 0; index < count; index++)
        {
            var fields = lines[index + 2].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 3 ||
                !TryByte(fields[0], out var red) ||
                !TryByte(fields[1], out var green) ||
                !TryByte(fields[2], out var blue))
                throw new FormatException($"Palette color row {index + 1} is invalid.");

            colors[index] = new PaletteColor(red, green, blue);
        }

        return new CarpetPalette(colors);
    }

    private static bool TryByte(string value, out byte result) =>
        byte.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result);
}
