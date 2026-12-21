namespace PersianCarpetStudio.Core;

/// <summary>Resizes a knot grid without blending or inventing palette colors.</summary>
public static class CarpetResizer
{
    public static CarpetDocument ResizeNearestNeighbor(CarpetDocument source, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        var resized = new KnotGrid(width, height);
        for (var y = 0; y < height; y++)
        {
            var sourceY = (int)Math.Min(source.Grid.Height - 1L, (long)y * source.Grid.Height / height);
            for (var x = 0; x < width; x++)
            {
                var sourceX = (int)Math.Min(source.Grid.Width - 1L, (long)x * source.Grid.Width / width);
                resized.SetColorIndex(x, y, source.Grid.GetColorIndex(sourceX, sourceY));
            }
        }

        return new CarpetDocument(source.Name, resized, source.Palette, source.Density);
    }
}
