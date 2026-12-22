namespace PersianCarpetStudio.Core;

/// <summary>
/// Region-aware resizing for palette-based carpet maps. It keeps exact palette indices
/// and applies each semantic region's declared resize policy. This is deterministic
/// smart processing; a trained ML reconstruction model can be plugged in separately.
/// </summary>
public static class SmartCarpetResizer
{
    /// <summary>
    /// Returns pairs of active resize regions whose source rectangles overlap. Such
    /// overlaps are ambiguous because both policies would write to the same output knots.
    /// Independent regions are excluded because they do not override the base resize map.
    /// </summary>
    public static IReadOnlyList<(CarpetRegion First, CarpetRegion Second)> FindResizeConflicts(
        IEnumerable<CarpetRegion> regions)
    {
        ArgumentNullException.ThrowIfNull(regions);
        var active = regions.Where(region => region is not null &&
            region.ResizePolicy != RegionResizePolicy.Independent).ToArray();
        var conflicts = new List<(CarpetRegion First, CarpetRegion Second)>();
        for (var i = 0; i < active.Length; i++)
        for (var j = i + 1; j < active.Length; j++)
            if (active[i].Intersects(active[j]))
                conflicts.Add((active[i], active[j]));
        return conflicts;
    }

    public static CarpetDocument Resize(CarpetDocument source, int width, int height, bool preservePhysicalSize = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        var conflicts = FindResizeConflicts(source.Regions);
        if (conflicts.Count > 0)
        {
            var names = string.Join(", ", conflicts.Select(pair => $"'{pair.First.Name}' / '{pair.Second.Name}'"));
            throw new InvalidOperationException(
                $"Smart resize cannot apply overlapping active regions: {names}. Adjust the region bounds or set one policy to Independent.");
        }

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

            if (region.ResizePolicy == RegionResizePolicy.RepeatAlongLongAxis)
            {
                // Repeat along the longer source axis while scaling the strip thickness.
                // Horizontal borders repeat columns; vertical borders repeat rows.
                var repeatHorizontally = region.Width >= region.Height;
                for (var y = 0; y < targetHeight; y++)
                for (var x = 0; x < targetWidth; x++)
                {
                    var sx = repeatHorizontally
                        ? region.X + (x % region.Width)
                        : region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / targetWidth));
                    var sy = repeatHorizontally
                        ? region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / targetHeight))
                        : region.Y + (y % region.Height);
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

                // Keep the nearest-neighbor resized base map in the letterboxed area.
                // This preserves the surrounding field/frame colors instead of filling
                // the entire region with the source rectangle's top-left palette index.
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
