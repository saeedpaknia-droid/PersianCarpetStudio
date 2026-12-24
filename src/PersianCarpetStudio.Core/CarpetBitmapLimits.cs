namespace PersianCarpetStudio.Core;

/// <summary>Safe per-side bounds for WPF/WIC bitmap operations.</summary>
public static class CarpetBitmapLimits
{
    // WPF's bitmap and imaging stack is not intended for unbounded single-axis images.
    // Large carpets should be shown as bounded previews or paginated print tiles.
    public const int MaximumDimension = 65_535;

    public static void ValidateDimensions(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));
        if (width > MaximumDimension)
            throw new ArgumentOutOfRangeException(
                nameof(width),
                $"Bitmap dimensions cannot exceed {MaximumDimension:N0} pixels per side. " +
                "Use the paginated print workflow or resize the output.");
        if (height > MaximumDimension)
            throw new ArgumentOutOfRangeException(
                nameof(height),
                $"Bitmap dimensions cannot exceed {MaximumDimension:N0} pixels per side. " +
                "Use the paginated print workflow or resize the output.");
    }
}
