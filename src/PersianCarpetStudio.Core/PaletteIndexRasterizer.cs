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

            var color = palette[paletteIndex];
            var offset = index * 4;
            pixels[offset] = color.Blue;
            pixels[offset + 1] = color.Green;
            pixels[offset + 2] = color.Red;
            pixels[offset + 3] = color.Alpha;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return pixels;
    }
}
