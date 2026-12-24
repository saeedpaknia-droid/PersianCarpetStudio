using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

internal static class CarpetImageImporter
{
    public static (CarpetDocument Document, BitmapSource Preview) Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("An image path is required.", nameof(path));

        var fullPath = Path.GetFullPath(path);
        var uri = new Uri(fullPath, UriKind.Absolute);

        // Inspect image metadata before asking WPF to fully decode the bitmap. This
        // rejects oversized files before allocating the BGRA pixel buffer or knot grid.
        var metadataDecoder = BitmapDecoder.Create(
            uri,
            BitmapCreateOptions.DelayCreation | BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.None);
        if (metadataDecoder.Frames.Count == 0)
            throw new InvalidDataException("The selected image does not contain a bitmap frame.");

        var metadataFrame = metadataDecoder.Frames[0];
        CarpetImageImportLimits.ValidateDimensions(metadataFrame.PixelWidth, metadataFrame.PixelHeight);

        var frame = BitmapFrame.Create(
            uri,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad);

        var bgra = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var stride = checked(bgra.PixelWidth * 4);
        var pixels = new byte[checked(stride * bgra.PixelHeight)];
        bgra.CopyPixels(pixels, stride, 0);

        var colorIndices = new Dictionary<PaletteColor, int>();
        var colors = new List<PaletteColor>();
        var grid = new KnotGrid(bgra.PixelWidth, bgra.PixelHeight);

        for (var y = 0; y < bgra.PixelHeight; y++)
        for (var x = 0; x < bgra.PixelWidth; x++)
        {
            var offset = (y * stride) + (x * 4);
            var color = new PaletteColor(
                pixels[offset + 2],
                pixels[offset + 1],
                pixels[offset],
                pixels[offset + 3]);

            if (!colorIndices.TryGetValue(color, out var index))
            {
                index = colors.Count;
                colors.Add(color);
                colorIndices.Add(color, index);
            }

            grid.SetColorIndex(x, y, index);
        }

        var name = Path.GetFileNameWithoutExtension(fullPath);
        var document = new CarpetDocument(
            name,
            grid,
            new CarpetPalette(colors),
            new CarpetDensity(30, 30));

        return (document, bgra);
    }
}

