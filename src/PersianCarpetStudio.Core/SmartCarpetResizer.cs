namespace PersianCarpetStudio.Core;

/// <summary>
/// Region-aware resizing for palette-based carpet maps. It keeps exact palette indices
/// and applies each semantic region's declared resize policy. This is deterministic
/// smart processing; a trained ML reconstruction model can be plugged in separately.
/// </summary>
public static class SmartCarpetResizer
{
    public static IReadOnlyList<(CarpetRegion First, CarpetRegion Second)> FindResizeConflicts(
        IEnumerable<CarpetRegion> regions)
    {
        ArgumentNullException.ThrowIfNull(regions);
        var active = regions.Where(region => region is not null &&
            region.ResizePolicy != RegionResizePolicy.Independent).ToArray();
        var conflicts = new List<(CarpetRegion First, CarpetRegion Second)>();
        for (var i = 0; i < active.Length; i++)
        {
            for (var j = i + 1; j < active.Length; j++)
            {
                // A Field is a background layer. It may geometrically contain foreground
                // regions; those regions are protected during field painting below.
                if ((active[i].Kind == CarpetRegionKind.Field) !=
                    (active[j].Kind == CarpetRegionKind.Field))
                    continue;
                if (active[i].Intersects(active[j]))
                    conflicts.Add((active[i], active[j]));
            }
        }
        return conflicts;
    }

    public static CarpetDocument Resize(CarpetDocument source, int width, int height, bool preservePhysicalSize = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        var conflicts = FindResizeConflicts(source.Regions);
        if (conflicts.Count > 0)
            throw CreateConflictException(conflicts.Select(pair => (pair.First.Name, pair.Second.Name)));

        var result = CarpetResizer.ResizeNearestNeighbor(source, width, height, preservePhysicalSize);
        if (source.Regions.Count == 0) return result;

        var mapped = source.Regions.Select(region =>
        {
            var left = ScaleBoundary(region.X, width, source.Grid.Width);
            var top = ScaleBoundary(region.Y, height, source.Grid.Height);
            var right = ScaleBoundary(region.RightExclusive, width, source.Grid.Width);
            var bottom = ScaleBoundary(region.BottomExclusive, height, source.Grid.Height);
            left = Math.Clamp(left, 0, width - 1);
            top = Math.Clamp(top, 0, height - 1);
            right = Math.Clamp(Math.Max(right, left + 1), left + 1, width);
            bottom = Math.Clamp(Math.Max(bottom, top + 1), top + 1, height);
            return (Region: region, Left: left, Top: top, Width: right - left, Height: bottom - top);
        }).ToArray();

        // Distinct source rectangles can collapse onto the same target knot at very
        // small output sizes. Detect that before writing so no region silently wins.
        var targetConflicts = new List<(string First, string Second)>();
        for (var i = 0; i < mapped.Length; i++)
        for (var j = i + 1; j < mapped.Length; j++)
        {
            if (mapped[i].Region.Kind == CarpetRegionKind.Field ^ mapped[j].Region.Kind == CarpetRegionKind.Field)
                continue;
            if (mapped[i].Region.ResizePolicy == RegionResizePolicy.Independent ||
                mapped[j].Region.ResizePolicy == RegionResizePolicy.Independent)
                continue;
            if (Intersects(mapped[i], mapped[j]))
                targetConflicts.Add((mapped[i].Region.Name, mapped[j].Region.Name));
        }
        if (targetConflicts.Count > 0)
            throw CreateConflictException(targetConflicts);

        var grid = result.Grid;
        foreach (var item in mapped)
        {
            var region = item.Region;
            var left = item.Left;
            var top = item.Top;
            var targetWidth = item.Width;
            var targetHeight = item.Height;

            if (region.ResizePolicy == RegionResizePolicy.Independent) continue;

            if (region.Kind == CarpetRegionKind.Field)
            {
                // Field pixels are painted first-class as a background, but never over
                // another semantic region (medallion, corner, border, motif or custom).
                for (var y = 0; y < targetHeight; y++)
                for (var x = 0; x < targetWidth; x++)
                {
                    var targetX = left + x;
                    var targetY = top + y;
                    var isProtected = mapped.Any(other =>
                        other.Region.Kind != CarpetRegionKind.Field &&
                        targetX >= other.Left && targetX < other.Left + other.Width &&
                        targetY >= other.Top && targetY < other.Top + other.Height);
                    if (isProtected) continue;

                    var sx = region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / targetWidth));
                    var sy = region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / targetHeight));
                    grid.SetColorIndex(targetX, targetY, source.Grid.GetColorIndex(sx, sy));
                }
                continue;
            }

            if (region.ResizePolicy == RegionResizePolicy.RepeatPattern)
            {
                for (var y = 0; y < targetHeight; y++)
                for (var x = 0; x < targetWidth; x++)
                    grid.SetColorIndex(left + x, top + y,
                        source.Grid.GetColorIndex(region.X + (x % region.Width), region.Y + (y % region.Height)));
                continue;
            }

            if (region.ResizePolicy == RegionResizePolicy.RepeatAlongLongAxis)
            {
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

                // Letterboxed pixels retain the nearest-neighbor base map, preserving
                // the surrounding field/frame instead of painting a single corner color.
                for (var y = 0; y < drawHeight; y++)
                for (var x = 0; x < drawWidth; x++)
                {
                    var sx = region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / drawWidth));
                    var sy = region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / drawHeight));
                    grid.SetColorIndex(left + offsetX + x, top + offsetY + y, source.Grid.GetColorIndex(sx, sy));
                }
                continue;
            }

            for (var y = 0; y < targetHeight; y++)
            for (var x = 0; x < targetWidth; x++)
            {
                var sx = region.X + Math.Min(region.Width - 1, (int)((long)x * region.Width / targetWidth));
                var sy = region.Y + Math.Min(region.Height - 1, (int)((long)y * region.Height / targetHeight));
                grid.SetColorIndex(left + x, top + y, source.Grid.GetColorIndex(sx, sy));
            }
        }

        return new CarpetDocument(source.Name, grid, source.Palette, result.Density, result.Regions, source.YarnProfiles, source.YarnStockMovements);
    }

    private static bool Intersects(
        (CarpetRegion Region, int Left, int Top, int Width, int Height) first,
        (CarpetRegion Region, int Left, int Top, int Width, int Height) second) =>
        first.Left < second.Left + second.Width && first.Left + first.Width > second.Left &&
        first.Top < second.Top + second.Height && first.Top + first.Height > second.Top;

    private static InvalidOperationException CreateConflictException(IEnumerable<(string First, string Second)> conflicts)
    {
        var names = string.Join(", ", conflicts.Select(pair => $"'{pair.First}' / '{pair.Second}'"));
        return new InvalidOperationException(
            $"Smart resize cannot apply overlapping active regions: {names}. Adjust the region bounds or set one policy to Independent.");
    }

    private static int ScaleBoundary(int value, int target, int original) =>
        (int)Math.Clamp(Math.Round((double)value * target / original, MidpointRounding.AwayFromZero), 0, target);
}
