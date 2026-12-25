using System.Globalization;

namespace PersianCarpetStudio.Core;

public sealed record CarpetBorderTemplateEntry(
    int ColorIndex,
    int Width,
    int Height,
    int Rest,
    bool TransparencyEnabled,
    int TransparencyPaletteIndex,
    uint TransparencyColor);

public sealed record CarpetBorderTemplate(IReadOnlyList<CarpetBorderTemplateEntry> Entries);

/// <summary>
/// Reads the indexed INI-like .brd border metadata found in Booria installations.
/// The format contains motif metadata, not the actual raster/vector artwork.
/// </summary>
public static class CarpetBorderTemplateReader
{
    public static CarpetBorderTemplate ParseBooriaText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string>? current = null;

        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#')) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                var name = line[1..^1].Trim();
                if (name.Length == 0 || sections.ContainsKey(name))
                    throw new FormatException($"Border template contains an invalid or duplicate section '{name}'.");
                current = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                sections.Add(name, current);
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0 || current is null)
                throw new FormatException($"Border template line is invalid: '{line}'.");
            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (key.Length == 0 || !current.TryAdd(key, value))
                throw new FormatException($"Border template key '{key}' is empty or duplicated.");
        }

        if (!sections.TryGetValue("Count", out var countSection) ||
            !countSection.TryGetValue("Count", out var countText) ||
            !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
            count is < 1 or > 1024)
            throw new FormatException("Border template must declare a valid [Count] section with 1 to 1024 entries.");

        var entries = new CarpetBorderTemplateEntry[count];
        for (var index = 0; index < count; index++)
        {
            if (!sections.TryGetValue(index.ToString(CultureInfo.InvariantCulture), out var section))
                throw new FormatException($"Border template section [{index}] is missing.");

            var colorIndex = ReadInt(section, "ColorIndex", index);
            var width = ReadInt(section, "Width", index);
            var height = ReadInt(section, "Height", index);
            var rest = ReadInt(section, "Rest", index);
            var transparency = ReadInt(section, "Transparency", index);
            var transparencyIndex = ReadInt(section, "TransIdx", index);
            var transparencyColor = ReadUInt(section, "TransColor", index);

            if (colorIndex < 0 || width <= 0 || height <= 0 || rest < 0 ||
                transparency is not (0 or 1) || transparencyIndex < 0)
                throw new FormatException($"Border template section [{index}] contains an out-of-range value.");

            entries[index] = new CarpetBorderTemplateEntry(colorIndex, width, height, rest,
                transparency == 1, transparencyIndex, transparencyColor);
        }

        if (sections.Keys.Any(name => !string.Equals(name, "Count", StringComparison.OrdinalIgnoreCase) &&
                                      (!int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var index) ||
                                       index < 0 || index >= count)))
            throw new FormatException("Border template contains a section outside its declared entry count.");

        return new CarpetBorderTemplate(Array.AsReadOnly(entries));
    }

    public static string ToBooriaText(CarpetBorderTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (template.Entries.Count is < 1 or > 1024)
            throw new ArgumentOutOfRangeException(nameof(template),
                "A border template must contain between 1 and 1024 entries.");

        var lines = new List<string>
        {
            "[Count]",
            $"Count={template.Entries.Count.ToString(CultureInfo.InvariantCulture)}"
        };
        for (var index = 0; index < template.Entries.Count; index++)
        {
            var entry = template.Entries[index];
            if (entry.ColorIndex < 0 || entry.Width <= 0 || entry.Height <= 0 ||
                entry.Rest < 0 || entry.TransparencyPaletteIndex < 0)
                throw new ArgumentException($"Border template entry {index} contains an invalid value.", nameof(template));

            lines.Add($"[{index}]");
            lines.Add($"ColorIndex={entry.ColorIndex.ToString(CultureInfo.InvariantCulture)}");
            lines.Add($"Width={entry.Width.ToString(CultureInfo.InvariantCulture)}");
            lines.Add($"Height={entry.Height.ToString(CultureInfo.InvariantCulture)}");
            lines.Add($"Rest={entry.Rest.ToString(CultureInfo.InvariantCulture)}");
            lines.Add($"Transparency={(entry.TransparencyEnabled ? "1" : "0")}");
            lines.Add($"TransIdx={entry.TransparencyPaletteIndex.ToString(CultureInfo.InvariantCulture)}");
            lines.Add($"TransColor={entry.TransparencyColor.ToString(CultureInfo.InvariantCulture)}");
        }

        return string.Join("\r\n", lines) + "\r\n";
    }

    private static int ReadInt(IReadOnlyDictionary<string, string> section, string key, int index)
    {
        if (!section.TryGetValue(key, out var text) ||
            !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"Border template section [{index}] requires an integer '{key}'.");
        return value;
    }

    private static uint ReadUInt(IReadOnlyDictionary<string, string> section, string key, int index)
    {
        if (!section.TryGetValue(key, out var text) ||
            !uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"Border template section [{index}] requires an unsigned integer '{key}'.");
        return value;
    }
}
