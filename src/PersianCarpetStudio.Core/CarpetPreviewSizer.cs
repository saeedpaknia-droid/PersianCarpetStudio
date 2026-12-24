namespace PersianCarpetStudio.Core;

/// <summary>Safe display-only dimensions for large carpet-map previews.</summary>
public static class CarpetPreviewSizer
{
    public const int MaximumPreviewPixels = 16_000_000;
    public const int MaximumPreviewDimension = 16_384;

    public static (int Width, int Height) Calculate(int sourceWidth, int sourceHeight) =>
        Calculate(sourceWidth, sourceHeight, MaximumPreviewPixels, MaximumPreviewDimension);

    /// <summary>
    /// Calculates nearest-neighbour display dimensions under caller-supplied pixel
    /// and side limits. The limits cannot exceed the global preview safety bounds.
    /// </summary>
    public static (int Width, int Height) Calculate(
        int sourceWidth,
        int sourceHeight,
        int maximumPixels,
        int maximumDimension)
    {
        if (sourceWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceWidth));
        if (sourceHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceHeight));
        if (maximumPixels is < 1 or > MaximumPreviewPixels)
            throw new ArgumentOutOfRangeException(nameof(maximumPixels));
        if (maximumDimension is < 1 or > MaximumPreviewDimension)
            throw new ArgumentOutOfRangeException(nameof(maximumDimension));

        var sourcePixels = (double)sourceWidth * sourceHeight;
        var scale = Math.Min(1d, Math.Sqrt(maximumPixels / sourcePixels));
        scale = Math.Min(scale, (double)maximumDimension / sourceWidth);
        scale = Math.Min(scale, (double)maximumDimension / sourceHeight);

        var width = Math.Clamp(
            (int)Math.Floor(sourceWidth * scale), 1, maximumDimension);
        var height = Math.Clamp(
            (int)Math.Floor(sourceHeight * scale), 1, maximumDimension);

        // Rounding and the one-pixel minimum for very long, thin maps can otherwise
        // exceed the pixel budget even when the nominal scale was within the limit.
        if ((long)width * height > maximumPixels)
        {
            if (width >= height)
                width = Math.Max(1, maximumPixels / height);
            else
                height = Math.Max(1, maximumPixels / width);
        }

        return (width, height);
    }
}
