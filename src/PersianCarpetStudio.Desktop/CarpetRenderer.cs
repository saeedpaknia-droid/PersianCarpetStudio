using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

internal static class CarpetRenderer
{
    // Rendering is performed from a compact index snapshot on a worker thread.
    // The returned bitmap is frozen before it crosses back to the WPF UI thread.
    public static async Task<BitmapSource> RenderAsync(CarpetDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        const int maxPreviewPixels = 16_000_000;
        const int snapshotRowsPerBatch = 24;
        var grid = document.Grid;
        var sourceWidth = grid.Width;
        var sourceHeight = grid.Height;
        var sourcePixels = (double)sourceWidth * sourceHeight;
        var scale = sourcePixels <= maxPreviewPixels ? 1d : Math.Sqrt(maxPreviewPixels / sourcePixels);
        var previewWidth = Math.Max(1, (int)Math.Floor(sourceWidth * scale));
        var previewHeight = Math.Max(1, (int)Math.Floor(sourceHeight * scale));
        var palette = document.Palette.ToArray();
        // Source-image projects may retain more than 256 exact RGBA colors.
        // Store palette references as Int32 rather than truncating to an 8-bit index.
        var indices = new int[checked(previewWidth * previewHeight)];

        // Capture the mutable grid on the UI thread in short batches. Yielding between
        // batches keeps input responsive and lets a newer edit cancel this stale snapshot.
        // The worker thread never reads the live KnotGrid, so it cannot observe a
        // half-written row while the user is painting.
        for (var y = 0; y < previewHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sourceY = Math.Min(sourceHeight - 1,
                (int)(((2L * y + 1) * sourceHeight) / (2L * previewHeight)));
            var targetRow = y * previewWidth;
            for (var x = 0; x < previewWidth; x++)
            {
                var sourceX = Math.Min(sourceWidth - 1,
                    (int)(((2L * x + 1) * sourceWidth) / (2L * previewWidth)));
                indices[targetRow + x] = grid.GetColorIndex(sourceX, sourceY);
            }

            if ((y + 1) % snapshotRowsPerBatch == 0 && y + 1 < previewHeight)
                await Task.Yield();
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await Task.Run(
            () => RenderSnapshot(previewWidth, previewHeight, indices, palette, cancellationToken),
            cancellationToken).ConfigureAwait(true);
    }

    private static BitmapSource RenderSnapshot(int width, int height, int[] indices, PaletteColor[] palette, CancellationToken cancellationToken)
    {
        var stride = checked(width * 4);
        var pixels = new byte[checked(stride * height)];
        for (var offset = 0; offset < indices.Length; offset++)
        {
            if ((offset & 0x3FFFF) == 0) cancellationToken.ThrowIfCancellationRequested();
            var color = palette[indices[offset]];
            var target = offset * 4;
            pixels[target] = color.Blue;
            pixels[target + 1] = color.Green;
            pixels[target + 2] = color.Red;
            pixels[target + 3] = color.Alpha;
        }

        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
        bitmap.Freeze();
        return bitmap;
    }

    // Synchronous full-resolution rendering remains available for exports and print.
    public static WriteableBitmap Render(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var width = document.Grid.Width;
        var height = document.Grid.Height;
        var stride = checked(width * 4);
        var pixels = new byte[checked(stride * height)];
        var palette = document.Palette.ToArray();

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var color = palette[document.Grid.GetColorIndex(x, y)];
            var offset = (y * stride) + (x * 4);
            pixels[offset] = color.Blue;
            pixels[offset + 1] = color.Green;
            pixels[offset + 2] = color.Red;
            pixels[offset + 3] = color.Alpha;
        }

        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
        return bitmap;
    }
}