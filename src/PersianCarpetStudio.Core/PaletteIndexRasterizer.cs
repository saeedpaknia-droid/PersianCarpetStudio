namespace PersianCarpetStudio.Core;

/// <summary>Converts exact palette indices into an unpremultiplied BGRA32 raster buffer.</summary>
public static class PaletteIndexRasterizer
{
    public static byte[] ToBgra32(
        ReadOnlySpan<int> paletteIndices,
        CarpetPalette palette,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var byteCount = checked(paletteIndices.Length * 4);
        var pixels = new byte[byteCount];

        for (var index = 0; index < paletteIndices.Length; index++)
        {
            if ((index & 0x3FFFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var paletteIndex = paletteIndices[index];
            if ((uint)paletteIndex >= (uint)palette.Count)
                throw new InvalidDataException(
                    $"Raster cell {index} references palette index {paletteIndex}, " +
                    $"but the palette contains {palette.Count} colors.");

            WriteBgra32(paletteIndex, palette, pixels.AsSpan(index * 4, 4));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return pixels;
    }

    public static void WriteBgra32(
        int paletteIndex,
        CarpetPalette palette,
        Span<byte> destination)
    {
        ArgumentNullException.ThrowIfNull(palette);
        if (destination.Length < 4)
            throw new ArgumentException("The destination must contain at least four bytes.", nameof(destination));
        if ((uint)paletteIndex >= (uint)palette.Count)
            throw new InvalidDataException(
                $"Palette index {paletteIndex} is outside the palette of {palette.Count} colors.");

        var color = palette[paletteIndex];
        destination[0] = color.Blue;
        destination[1] = color.Green;
        destination[2] = color.Red;
        destination[3] = color.Alpha;
    }

}
