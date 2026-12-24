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
        const int snapshotPixelsPerBatch = 1_048_576;
        var grid = document.Grid;
        var sourceWidth = grid.Width;
        var sourceHeight = grid.Height;
        var (previewWidth, previewHeight) =
            CarpetPreviewSizer.Calculate(sourceWidth, sourceHeight);
        var palette = document.Palette;
        // Snapshot directly to BGRA32. This avoids holding both an Int32 index buffer
        // and a second full-size BGRA buffer for a 16-million-pixel preview.
        var stride = checked(previewWidth * 4);
        var pixels = new byte[checked(stride * previewHeight)];

        // Capture the mutable grid on the UI thread in bounded pixel batches. Yielding
        // even inside a single very wide row keeps input responsive for thin carpets.
        // A newer edit can cancel this stale snapshot; the worker never reads the live grid.
        var capturedPixels = 0;
        for (var y = 0; y < previewHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sourceY = Math.Min(sourceHeight - 1,
                (int)(((2L * y + 1) * sourceHeight) / (2L * previewHeight)));
            var targetRow = y * stride;
            for (var x = 0; x < previewWidth; x++)
            {
                var sourceX = Math.Min(sourceWidth - 1,
                    (int)(((2L * x + 1) * sourceWidth) / (2L * previewWidth)));
                var paletteIndex = grid.GetColorIndex(sourceX, sourceY);
                if ((uint)paletteIndex >= (uint)palette.Count)
                    throw new InvalidDataException(
                        $"Preview cell ({sourceX}, {sourceY}) references invalid palette index {paletteIndex}.");
                var color = palette[paletteIndex];
                var target = targetRow + x * 4;
                pixels[target] = color.Blue;
                pixels[target + 1] = color.Green;
                pixels[target + 2] = color.Red;
                pixels[target + 3] = color.Alpha;

                capturedPixels++;
                if (capturedPixels >= snapshotPixelsPerBatch)
                {
                    capturedPixels = 0;
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    cancellationToken.ThrowIfCancellationRequested();
                }
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return await Task.Run(
            () => RenderSnapshot(previewWidth, previewHeight, pixels, stride, cancellationToken),
            cancellationToken).ConfigureAwait(true);
    }

    private static BitmapSource RenderSnapshot(int width, int height, byte[] pixels, int stride, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
        cancellationToken.ThrowIfCancellationRequested();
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
        var palette = document.Palette;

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