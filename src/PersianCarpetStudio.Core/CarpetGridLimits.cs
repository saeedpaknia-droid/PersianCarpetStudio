namespace PersianCarpetStudio.Core;

/// <summary>Shared memory-safety limits for in-memory carpet knot grids.</summary>
public static class CarpetGridLimits
{
    /// <summary>Maximum number of knots allowed in one in-memory carpet grid.</summary>
    public const int MaximumKnotCount = 40_000_000;

    public static void ValidateDimensions(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        var knotCount = (long)width * height;
        if (knotCount > MaximumKnotCount)
            throw new ArgumentOutOfRangeException(
                nameof(width),
                $"A carpet grid cannot exceed {MaximumKnotCount:N0} knots.");
    }
}
