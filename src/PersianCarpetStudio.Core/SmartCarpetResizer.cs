namespace PersianCarpetStudio.Core;

/// <summary>
/// Region-aware resizing for palette-based carpet maps. It keeps exact palette indices
/// and applies each semantic region's declared resize policy. This is deterministic
/// smart processing; a trained ML reconstruction model can be plugged in separately.
/// </summary>
public static class SmartCarpetResizer
{
    public static CarpetDocument Resize(CarpetDocument source, int width, int height, bool preservePhysicalSize = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        var result = CarpetResizer.ResizeNearestNeighbor(source, width, height, preservePhysicalSize);
        if (source.Regions.Count == 0) return result;

        var grid = result.Grid;
        foreach (var region in source.Regions)
        {
            var left = ScaleStart(region.X, width, source.Grid.Width);
            var top = ScaleStart(region.Y, height, source.Grid.Height);
            var right = ScaleEnd(region.RightExclusive, width, source.Grid.Width);
            var bottom = ScaleEnd(region.BottomExclusive, height, source.Grid.Height);
            right = Math.Clamp(right, left + 1, width);
            bottom = Math.Clamp(bottom, top + 1, height);
            var targetWidth = right - left;
            var targetHeight = bottom - top;

            if (region.ResizePolicy == RegionResizePolicy.Independent) continue;

            if (region.ResizePolicy == RegionResizePolicy.RepeatPattern)
            {
                for (var y = 0; y < targetHeight; y++)
                for (var x = 0; x < targetWidth; x++)
                {
                    var sx = region.X + (x % region.Width);
                    var sy = region.Y + (y % region.Height);
                    grid.SetColorIndex(left + x, top + y, source.Grid.GetColorIndex(sx, sy));
                }
                continue;
            }

            if (region.ResizePolicy == RegionResizePolicy.PreserveAspect)
            {
                var scale = Math.Min((double)targetWidth / region.Width, (double)targetHeight / region.Height);
                var drawWidth = Math.Max(1, Math.Min(targetWidth, (int)Math.Round(region.Width * scale)));
                var drawHeight = Math.Max(1, Math.Min(targetHeight, (int)Math.Round(region.Height * scale)));
                var offsetX = (targetWidth - drawWidth) / 2;
                var offsetY = (targetHeight - drawHeight) / 2;
                var fill = source.Grid.GetColorIndex(region.X, region.Y);
                for (var y = 0; y < targetHeight; y++)
                for (var x = 0; x < targetWidth; x++)
                    grid.SetColorIndex(left + x, top + y, fill);

                for (var y = 0; y < drawHeight; y++)
                for (var x = 0; x < drawWidth; x++)
                {
                    var sx = region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / drawWidth));
                    var sy = region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / drawHeight));
                    grid.SetColorIndex(left + offsetX + x, top + offsetY + y, source.Grid.GetColorIndex(sx, sy));
                }
                continue;
            }

            // FitToBounds: scale the identified region to its new bounds independently.
            for (var y = 0; y < targetHeight; y++)
            for (var x = 0; x < targetWidth; x++)
            {
                var sx = region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / targetWidth));
                var sy = region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / targetHeight));
                grid.SetColorIndex(left + x, top + y, source.Grid.GetColorIndex(sx, sy));
            }
        }

        return new CarpetDocument(source.Name, grid, source.Palette, result.Density, result.Regions, source.YarnProfiles);
    }

    private static int ScaleStart(int value, int target, int original) =>
        (int)Math.Clamp((long)value * target / original, 0, target - 1);

    private static int ScaleEnd(int value, int target, int original) =>
        (int)Math.Clamp(((long)value * target + original - 1) / original, 1, target);
}
