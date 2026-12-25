using System.Text.Json;
using System.Text.Json.Serialization;

namespace PersianCarpetStudio.Core;

/// <summary>A named, portable motif with its own exact RGBA palette.</summary>
public sealed record CarpetMotifLibraryEntry(string Name, KnotGrid Grid, CarpetPalette Palette);

/// <summary>Versioned JSON persistence for reusable indexed carpet motifs.</summary>
public static class CarpetMotifLibraryFile
{
    public const int CurrentFormatVersion = 1;
    public const int MaximumMotifKnots = 4_000_000;
    private const int MaximumFileCharacters = 64 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static string Serialize(string name, KnotGrid grid, CarpetPalette palette)
    {
        ValidateName(name);
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(palette);
        if ((long)grid.Width * grid.Height > MaximumMotifKnots)
            throw new ArgumentOutOfRangeException(nameof(grid), $"A saved motif cannot exceed {MaximumMotifKnots:N0} knots.");
        if (palette.Count > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(palette), "A motif cannot contain more than 256 palette colors.");

        var cells = grid.ToArray();
        if (cells.Any(index => (uint)index >= (uint)palette.Count))
            throw new ArgumentException("The motif contains a color index outside its palette.", nameof(grid));

        var data = new MotifDto
        {
            Format = "PersianCarpetStudio.Motif",
            Version = CurrentFormatVersion,
            Name = name.Trim(),
            Width = grid.Width,
            Height = grid.Height,
            PaletteArgb = palette.ToArray().Select(color => color.ToArgb32()).ToArray(),
            Cells = cells
        };
        var json = JsonSerializer.Serialize(data, JsonOptions);
        if (json.Length > MaximumFileCharacters)
            throw new ArgumentOutOfRangeException(nameof(grid), "The motif file exceeds the 64 MB safety limit.");
        return json;
    }

    public static CarpetMotifLibraryEntry Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (json.Length == 0 || json.Length > MaximumFileCharacters)
            throw new ArgumentException("Motif file is empty or exceeds the 64 MB safety limit.", nameof(json));

        MotifDto data;
        try
        {
            data = JsonSerializer.Deserialize<MotifDto>(json, JsonOptions)
                ?? throw new ArgumentException("Motif file is empty.", nameof(json));
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("Motif file is not valid JSON for this format.", nameof(json), exception);
        }

        if (data.Format != "PersianCarpetStudio.Motif" || data.Version != CurrentFormatVersion)
            throw new ArgumentException("Motif format identifier or version is not supported.", nameof(json));
        ValidateName(data.Name);
        if (data.Width <= 0 || data.Height <= 0 ||
            (long)data.Width * data.Height > MaximumMotifKnots ||
            data.Cells is null || data.Cells.Length != (long)data.Width * data.Height)
            throw new ArgumentException("Motif dimensions or cell data are invalid.", nameof(json));
        if (data.PaletteArgb is null || data.PaletteArgb.Length is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentException("Motif palette must contain between 1 and 256 colors.", nameof(json));
        if (data.Cells.Any(index => index < 0 || index >= data.PaletteArgb.Length))
            throw new ArgumentException("Motif cell data contains an invalid palette index.", nameof(json));

        var palette = new CarpetPalette(data.PaletteArgb.Select(PaletteColor.FromArgb32));
        var grid = new KnotGrid(data.Width, data.Height);
        for (var y = 0; y < data.Height; y++)
        for (var x = 0; x < data.Width; x++)
            grid.SetColorIndex(x, y, data.Cells[y * data.Width + x]);

        return new CarpetMotifLibraryEntry(data.Name, grid, palette);
    }

    private static void ValidateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80 ||
            name.Any(char.IsControl) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("Motif name must contain 1–80 valid characters.", nameof(name));
    }

    private sealed class MotifDto
    {
        public string Format { get; set; } = "";
        public int Version { get; set; }
        public string Name { get; set; } = "";
        public int Width { get; set; }
        public int Height { get; set; }
        public uint[]? PaletteArgb { get; set; }
        public int[]? Cells { get; set; }
    }
}
