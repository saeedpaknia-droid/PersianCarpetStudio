namespace PersianCarpetStudio.Core;

/// <summary>An exact 8-bit RGBA color used by a carpet palette.</summary>
public readonly record struct PaletteColor(byte Red, byte Green, byte Blue, byte Alpha = 255)
{
    public uint ToArgb32() =>
        ((uint)Alpha << 24) | ((uint)Red << 16) | ((uint)Green << 8) | Blue;

    public static PaletteColor FromArgb32(uint argb) =>
        new(
            (byte)((argb >> 16) & 0xFF),
            (byte)((argb >> 8) & 0xFF),
            (byte)(argb & 0xFF),
            (byte)((argb >> 24) & 0xFF));
}
