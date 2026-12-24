using PersianCarpetStudio.Core;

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
        try
        {
            CarpetBitmapLimits.ValidateDimensions(width, height);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new InvalidDataException(exception.Message, exception);
        }

        var pixelCount = (long)width * height;
        if (pixelCount > MaximumPixelCount)
            throw new InvalidDataException(
                $"Image import is limited to {MaximumPixelCount:N0} pixels to protect memory. " +
                "Resize the image before importing it.");
    }
}
