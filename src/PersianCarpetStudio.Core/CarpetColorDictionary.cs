using System.Globalization;

namespace PersianCarpetStudio.Core;

public sealed record CarpetNamedColor(string Name, PaletteColor Color);

/// <summary>
/// A searchable named-color dictionary. ParseBooriaText supports the simple
/// BOORIA_COLOR_DICTIONARY text interchange format included with the supplied data.
/// </summary>
public sealed class CarpetColorDictionary
{
    private readonly CarpetNamedColor[] _entries;

    public CarpetColorDictionary(IEnumerable<CarpetNamedColor> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        _entries = entries.ToArray();
        if (_entries.Length == 0)
            throw new ArgumentException("A color dictionary must contain at least one entry.", nameof(entries));
        if (_entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.Name)))
            throw new ArgumentException("Dictionary entries must have non-empty names.", nameof(entries));
    }

    public IReadOnlyList<CarpetNamedColor> Entries => Array.AsReadOnly(_entries);

    public static CarpetColorDictionary ParseBooriaText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 3 || !string.Equals(lines[0], "BOORIA_COLOR_DICTIONARY", StringComparison.Ordinal))
            throw new FormatException("The color dictionary header is invalid.");

        if (!int.TryParse(lines[1], NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count < 1)
            throw new FormatException("The color dictionary entry count is invalid.");
        if (lines.Length != count + 2)
            throw new FormatException($"The color dictionary declares {count} entries but contains {lines.Length - 2}.");

        var entries = new List<CarpetNamedColor>(count);
        for (var index = 2; index < lines.Length; index++)
        {
            var parts = lines[index].Split((char[]?)null, 4, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4 ||
                !TryByte(parts[0], out var red) ||
                !TryByte(parts[1], out var green) ||
                !TryByte(parts[2], out var blue) ||
                string.IsNullOrWhiteSpace(parts[3]))
                throw new FormatException($"Color dictionary line {index + 1} is invalid.");

            entries.Add(new CarpetNamedColor(parts[3].Trim(), new PaletteColor(red, green, blue)));
        }

        return new CarpetColorDictionary(entries);
    }

    public string ToBooriaText()
    {
        var lines = new string[_entries.Length + 2];
        lines[0] = "BOORIA_COLOR_DICTIONARY";
        lines[1] = _entries.Length.ToString(CultureInfo.InvariantCulture);
        for (var index = 0; index < _entries.Length; index++)
        {
            var entry = _entries[index];
            if (entry.Name.Contains('\r') || entry.Name.Contains('\n'))
                throw new InvalidOperationException("Color dictionary names cannot contain line breaks.");
            lines[index + 2] = string.Create(CultureInfo.InvariantCulture,
                $"{entry.Color.Red} {entry.Color.Green} {entry.Color.Blue} {entry.Name}");
        }
        return string.Join("\r\n", lines) + "\r\n";
    }

    public CarpetNamedColor FindNearest(PaletteColor color)
    {
        var target = ToLab(color);
        var bestIndex = 0;
        var bestDistance = double.PositiveInfinity;
        for (var index = 0; index < _entries.Length; index++)
        {
            var candidate = ToLab(_entries[index].Color);
            var deltaL = target.L - candidate.L;
            var deltaA = target.A - candidate.A;
            var deltaB = target.B - candidate.B;
            var distance = deltaL * deltaL + deltaA * deltaA + deltaB * deltaB;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = index;
            }
        }

        return _entries[bestIndex];
    }

    private readonly record struct Lab(double L, double A, double B);

    private static Lab ToLab(PaletteColor color)
    {
        var red = Linearize(color.Red / 255d);
        var green = Linearize(color.Green / 255d);
        var blue = Linearize(color.Blue / 255d);

        var x = (red * 0.4124564 + green * 0.3575761 + blue * 0.1804375) / 0.95047;
        var y = red * 0.2126729 + green * 0.7151522 + blue * 0.0721750;
        var z = (red * 0.0193339 + green * 0.1191920 + blue * 0.9503041) / 1.08883;

        var fx = LabPivot(x);
        var fy = LabPivot(y);
        var fz = LabPivot(z);
        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double Linearize(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double LabPivot(double value)
    {
        const double delta = 6d / 29;
        return value > delta * delta * delta
            ? Math.Cbrt(value)
            : value / (3 * delta * delta) + 4d / 29;
    }

    private static bool TryByte(string value, out byte result) =>
        byte.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result);
}
