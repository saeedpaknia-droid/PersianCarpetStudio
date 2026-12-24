namespace PersianCarpetStudio.Core;

/// <summary>Safe display-only dimensions for large carpet-map previews.</summary>
public static class CarpetPreviewSizer
{
    public const int MaximumPreviewPixels = 16_000_000;
    public const int MaximumPreviewDimension = 16_384;

    public static (int Width, int Height) Calculate(int sourceWidth, int sourceHeight)
    {
        if (sourceWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceWidth));
        if (sourceHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceHeight));

        var sourcePixels = (double)sourceWidth * sourceHeight;
        var scale = Math.Min(1d, Math.Sqrt(MaximumPreviewPixels / sourcePixels));
        scale = Math.Min(scale, (double)MaximumPreviewDimension / sourceWidth);
        scale = Math.Min(scale, (double)MaximumPreviewDimension / sourceHeight);

        var width = Math.Clamp(
            (int)Math.Floor(sourceWidth * scale), 1, MaximumPreviewDimension);
        var height = Math.Clamp(
            (int)Math.Floor(sourceHeight * scale), 1, MaximumPreviewDimension);

        // Rounding and the one-pixel minimum for very long, thin maps can otherwise
        // exceed the pixel budget even when the nominal scale was within the limit.
        if ((long)width * height > MaximumPreviewPixels)
        {
            if (width >= height)
                width = Math.Max(1, MaximumPreviewPixels / height);
            else
                height = Math.Max(1, MaximumPreviewPixels / width);
        }

        return (width, height);
    }
}
