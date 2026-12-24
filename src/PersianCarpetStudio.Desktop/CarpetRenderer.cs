using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

internal static class CarpetRenderer
{
    // Preview pixels are captured from the live grid in bounded, yielding UI-thread
    // batches. WPF bitmap creation/copying is then done on a worker and frozen before
    // the bitmap crosses back to the UI thread.
    /// <summary>
    /// Creates a compact, nearest-neighbour preview for secondary windows and
    /// comparison panels. It never materializes a full-resolution bitmap of the source.
    /// </summary>
    public static BitmapSource RenderForUi(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        const int maximumPreviewPixels = 1_000_000;
        const int maximumPreviewDimension = 2_048;
        const int maximumTileWidth = 1_024;
        const int maximumTileHeight = 256;

        var grid = document.Grid;
        var sourceWidth = grid.Width;
        var sourceHeight = grid.Height;
        var (width, height) = CarpetPreviewSizer.Calculate(
            sourceWidth, sourceHeight, maximumPreviewPixels, maximumPreviewDimension);
        var palette = document.Palette;
        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        var bufferWidth = Math.Min(width, maximumTileWidth);
        var bufferHeight = Math.Min(height, maximumTileHeight);
        var pixels = new byte[checked(bufferWidth * bufferHeight * 4)];

        for (var tileY = 0; tileY < height; tileY += maximumTileHeight)
        {
            var tileHeight = Math.Min(maximumTileHeight, height - tileY);
            for (var tileX = 0; tileX < width; tileX += maximumTileWidth)
            {
                var tileWidth = Math.Min(maximumTileWidth, width - tileX);
                var stride = checked(tileWidth * 4);
                for (var y = 0; y < tileHeight; y++)
                {
                    var previewY = tileY + y;
                    var sourceY = Math.Min(sourceHeight - 1,
                        (int)(((2L * previewY + 1) * sourceHeight) / (2L * height)));
                    for (var x = 0; x < tileWidth; x++)
                    {
                        var previewX = tileX + x;
                        var sourceX = Math.Min(sourceWidth - 1,
                            (int)(((2L * previewX + 1) * sourceWidth) / (2L * width)));
                        var color = palette[grid.GetColorIndex(sourceX, sourceY)];
                        var offset = (y * stride) + (x * 4);
                        pixels[offset] = color.Blue;
                        pixels[offset + 1] = color.Green;
                        pixels[offset + 2] = color.Red;
                        pixels[offset + 3] = color.Alpha;
                    }
                }

                bitmap.WritePixels(
                    new Int32Rect(tileX, tileY, tileWidth, tileHeight),
                    pixels,
                    stride,
                    0);
            }
        }

        bitmap.Freeze();
        return bitmap;
    }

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
                var target = targetRow + x * 4;
                PaletteIndexRasterizer.WriteBgra32(
                    paletteIndex, palette, pixels.AsSpan(target, 4));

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

    // Full-resolution export rendering is tiled so peak temporary memory stays near
    // one MiB instead of allocating a second BGRA buffer the size of the whole carpet.
    public static WriteableBitmap Render(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var width = document.Grid.Width;
        var height = document.Grid.Height;
        CarpetBitmapLimits.ValidateDimensions(width, height);

        const int maximumTileWidth = 4096;
        const int maximumTileHeight = 64;
        var bufferWidth = Math.Min(width, maximumTileWidth);
        var bufferHeight = Math.Min(height, maximumTileHeight);
        var tilePixels = new byte[checked(bufferWidth * bufferHeight * 4)];
        var palette = document.Palette;
        var grid = document.Grid;
        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);

        for (var tileY = 0; tileY < height; tileY += maximumTileHeight)
        {
            var tileHeight = Math.Min(maximumTileHeight, height - tileY);
            for (var tileX = 0; tileX < width; tileX += maximumTileWidth)
            {
                var tileWidth = Math.Min(maximumTileWidth, width - tileX);
                var tileStride = checked(tileWidth * 4);

                for (var y = 0; y < tileHeight; y++)
                for (var x = 0; x < tileWidth; x++)
                {
                    var paletteIndex = grid.GetColorIndex(tileX + x, tileY + y);
                    var color = palette[paletteIndex];
                    var offset = (y * tileStride) + (x * 4);
                    tilePixels[offset] = color.Blue;
                    tilePixels[offset + 1] = color.Green;
                    tilePixels[offset + 2] = color.Red;
                    tilePixels[offset + 3] = color.Alpha;
                }

                bitmap.WritePixels(
                    new Int32Rect(tileX, tileY, tileWidth, tileHeight),
                    tilePixels,
                    tileStride,
                    0);
            }
        }

        return bitmap;
    }
}