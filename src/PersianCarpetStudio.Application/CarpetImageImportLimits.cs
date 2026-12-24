namespace PersianCarpetStudio.Application;

/// <summary>Memory-safety limits for decoding source images into exact-color knot maps.</summary>
public static class CarpetImageImportLimits
{
    /// <summary>
    /// Maximum source pixels supported by the interactive import path.
    /// This bounds the decoded RGBA buffer, knot grid, and exact-color lookup table.
    /// </summary>
    public const long MaximumPixelCount = 8_000_000;

    public static void ValidateDimensions(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw new InvalidDataException("The selected image has invalid dimensions.");

        var pixelCount = (long)width * height;
        if (pixelCount > MaximumPixelCount)
            throw new InvalidDataException(
                $"Image import is limited to {MaximumPixelCount:N0} pixels to protect memory. " +
                "Resize the image before importing it.");
    }
}
