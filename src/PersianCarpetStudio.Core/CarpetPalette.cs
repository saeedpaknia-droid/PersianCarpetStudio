namespace PersianCarpetStudio.Core;

/// <summary>Ordered palette. Knot cells store stable zero-based palette indices.</summary>
public sealed class CarpetPalette
{
    public const int MaximumColorCount = 256;

    private readonly PaletteColor[] _colors;

    public CarpetPalette(IEnumerable<PaletteColor> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        _colors = colors.ToArray();
        if (_colors.Length == 0)
            throw new ArgumentException("A carpet palette must contain at least one color.", nameof(colors));
        if (_colors.Length > MaximumColorCount)
            throw new ArgumentOutOfRangeException(nameof(colors),
                $"A carpet palette cannot contain more than {MaximumColorCount} colors.");
    }

    public int Count => _colors.Length;

    public PaletteColor this[int index] =>
        (uint)index < (uint)_colors.Length
            ? _colors[index]
            : throw new ArgumentOutOfRangeException(nameof(index));

    public PaletteColor[] ToArray() => (PaletteColor[])_colors.Clone();

    public int Find(PaletteColor color) => Array.IndexOf(_colors, color);
}
