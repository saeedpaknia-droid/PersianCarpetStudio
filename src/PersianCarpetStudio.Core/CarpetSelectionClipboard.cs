namespace PersianCarpetStudio.Core;

public sealed record CarpetSelectionPasteOptions(
    int DestinationX,
    int DestinationY,
    bool ClipToBounds = false,
    int? TransparentPaletteIndex = null);

public sealed record CarpetSelectionPasteResult(
    KnotGrid Grid,
    int ChangedKnotCount,
    int PastedKnotCount,
    int TransparentKnotCount,
    int ClippedKnotCount);

/// <summary>
/// Copies rectangular indexed selections and pastes them as immutable map edits.
/// Optional color-key transparency and clipping are explicit rather than implicit.
/// </summary>
public static class CarpetSelectionClipboard
{
    public static KnotGrid Copy(KnotGrid source, KnotSelection selection)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(selection);
        return selection.CopyFrom(source);
    }

    public static KnotGrid Transform(
        KnotGrid patch,
        bool mirrorHorizontal = false,
        bool mirrorVertical = false,
        int clockwiseDegrees = 0)
    {
        ArgumentNullException.ThrowIfNull(patch);
        if (clockwiseDegrees is not (0 or 90 or 180 or 270))
            throw new ArgumentOutOfRangeException(nameof(clockwiseDegrees),
                "Rotation must be 0, 90, 180, or 270 degrees clockwise.");

        var mirrored = new KnotGrid(patch.Width, patch.Height);
        for (var y = 0; y < patch.Height; y++)
        for (var x = 0; x < patch.Width; x++)
        {
            var sourceX = mirrorHorizontal ? patch.Width - 1 - x : x;
            var sourceY = mirrorVertical ? patch.Height - 1 - y : y;
            mirrored.SetColorIndex(x, y, patch.GetColorIndex(sourceX, sourceY));
        }

        if (clockwiseDegrees == 0) return mirrored;
        var width = clockwiseDegrees == 180 ? mirrored.Width : mirrored.Height;
        var height = clockwiseDegrees == 180 ? mirrored.Height : mirrored.Width;
        var rotated = new KnotGrid(width, height);
        for (var y = 0; y < mirrored.Height; y++)
        for (var x = 0; x < mirrored.Width; x++)
        {
            var (destinationX, destinationY) = clockwiseDegrees switch
            {
                90 => (mirrored.Height - 1 - y, x),
                180 => (mirrored.Width - 1 - x, mirrored.Height - 1 - y),
                270 => (y, mirrored.Width - 1 - x),
                _ => throw new InvalidOperationException()
            };
            rotated.SetColorIndex(destinationX, destinationY, mirrored.GetColorIndex(x, y));
        }
        return rotated;
    }

    public static CarpetSelectionPasteResult Paste(
        KnotGrid destination,
        KnotGrid patch,
        int paletteCount,
        CarpetSelectionPasteOptions options)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if (options.TransparentPaletteIndex is int transparent &&
            (uint)transparent >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(nameof(options.TransparentPaletteIndex));

        ValidateIndices(destination, paletteCount, nameof(destination));
        ValidateIndices(patch, paletteCount, nameof(patch));

        if (!options.ClipToBounds &&
            (options.DestinationX < 0 || options.DestinationY < 0 ||
             (long)options.DestinationX + patch.Width > destination.Width ||
             (long)options.DestinationY + patch.Height > destination.Height))
            throw new ArgumentOutOfRangeException(nameof(options),
                "The complete copied selection must fit inside the destination map unless clipping is enabled.");

        var output = new KnotGrid(destination.Width, destination.Height);
        for (var y = 0; y < destination.Height; y++)
        for (var x = 0; x < destination.Width; x++)
            output.SetColorIndex(x, y, destination.GetColorIndex(x, y));

        var changed = 0;
        var pasted = 0;
        var transparentCount = 0;
        var clipped = 0;
        for (var y = 0; y < patch.Height; y++)
        for (var x = 0; x < patch.Width; x++)
        {
            var targetX = (long)options.DestinationX + x;
            var targetY = (long)options.DestinationY + y;
            if (targetX < 0 || targetX >= destination.Width ||
                targetY < 0 || targetY >= destination.Height)
            {
                clipped++;
                continue;
            }

            var colorIndex = patch.GetColorIndex(x, y);
            if (options.TransparentPaletteIndex == colorIndex)
            {
                transparentCount++;
                continue;
            }

            var dx = (int)targetX;
            var dy = (int)targetY;
            if (output.GetColorIndex(dx, dy) != colorIndex)
            {
                output.SetColorIndex(dx, dy, colorIndex);
                changed++;
            }
            pasted++;
        }

        return new CarpetSelectionPasteResult(output, changed, pasted, transparentCount, clipped);
    }

    private static void ValidateIndices(KnotGrid grid, int paletteCount, string parameterName)
    {
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
            if ((uint)grid.GetColorIndex(x, y) >= (uint)paletteCount)
                throw new ArgumentException("The grid contains a palette index outside the active palette.", parameterName);
    }
}
