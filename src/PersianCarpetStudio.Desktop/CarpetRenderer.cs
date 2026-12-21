using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

internal static class CarpetRenderer
{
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
