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
        var width = document.Grid.Width;
        var height = document.Grid.Height;
        var pixelCount = checked(width * height);
        if (pixelCount > 40_000_000)
            throw new InvalidOperationException(
                "This map is too large for a single full-resolution preview. Reduce the preview dimensions or export the indexed map.");

        var indices = new byte[pixelCount];
        var palette = document.Palette.ToArray();
        for (var y = 0; y < height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var x = 0; x < width; x++)
                indices[(y * width) + x] = checked((byte)document.Grid.GetColorIndex(x, y));
        }

        return await Task.Run(() => RenderSnapshot(width, height, indices, palette, cancellationToken), cancellationToken).ConfigureAwait(true);
    }

    private static BitmapSource RenderSnapshot(int width, int height, byte[] indices, PaletteColor[] palette, CancellationToken cancellationToken)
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