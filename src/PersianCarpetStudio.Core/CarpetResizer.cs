namespace PersianCarpetStudio.Core;

/// <summary>Resizes a knot grid without blending or inventing palette colors.</summary>
public static class CarpetResizer
{
    public static CarpetDocument ResizeNearestNeighbor(CarpetDocument source, int width, int height, bool preservePhysicalSize = false)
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

        var regions = source.Regions.Select(region =>
        {
            var left = (int)Math.Round((double)region.X * width / source.Grid.Width);
            var top = (int)Math.Round((double)region.Y * height / source.Grid.Height);
            var right = (int)Math.Round((double)region.RightExclusive * width / source.Grid.Width);
            var bottom = (int)Math.Round((double)region.BottomExclusive * height / source.Grid.Height);
            left = Math.Clamp(left, 0, width - 1);
            top = Math.Clamp(top, 0, height - 1);
            right = Math.Clamp(right, left + 1, width);
            bottom = Math.Clamp(bottom, top + 1, height);
            return new CarpetRegion(region.Name, region.Kind, left, top, right - left, bottom - top, region.ResizePolicy);
        }).ToArray();
        var density = preservePhysicalSize
            ? new CarpetDensity(source.Density.Horizontal * width / source.Grid.Width,
                source.Density.Vertical * height / source.Grid.Height)
            : source.Density;
        return new CarpetDocument(source.Name, resized, source.Palette, density, regions, source.YarnProfiles, source.YarnStockMovements);
    }
}
