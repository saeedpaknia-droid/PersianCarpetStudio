using System.Globalization;
using System.Text;

namespace PersianCarpetStudio.Core;

/// <summary>
/// Exports vector paths as AutoCAD DXF R2000 lightweight polylines.
/// Coordinates are converted to physical millimeters; raster row zero maps to
/// the top edge of the carpet, so Y is inverted into CAD's upward axis.
/// </summary>
public static class CarpetDxfExporter
{
    public static string ToDxf(
        IReadOnlyList<CarpetVectorPath> paths,
        CarpetPalette palette,
        int widthKnots,
        int heightKnots,
        CarpetDensity density)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(density);
        if (widthKnots <= 0) throw new ArgumentOutOfRangeException(nameof(widthKnots));
        if (heightKnots <= 0) throw new ArgumentOutOfRangeException(nameof(heightKnots));
        if (paths.Any(path => path is null))
            throw new ArgumentException("The vector path collection cannot contain null entries.", nameof(paths));

        var xScale = 70d / density.Horizontal;
        var yScale = 70d / density.Vertical;
        var heightMm = heightKnots * yScale;
        var output = new StringBuilder();
        Pair(0, "SECTION");
        Pair(2, "HEADER");
        Pair(9, "$ACADVER");
        Pair(1, "AC1015");
        Pair(9, "$INSUNITS");
        Pair(70, "4");
        Pair(0, "ENDSEC");
        Pair(0, "SECTION");
        Pair(2, "TABLES");
        Pair(0, "TABLE");
        Pair(2, "LAYER");
        Pair(70, palette.Count.ToString(CultureInfo.InvariantCulture));
        for (var paletteIndex = 0; paletteIndex < palette.Count; paletteIndex++)
        {
            Pair(0, "LAYER");
            Pair(100, "AcDbSymbolTableRecord");
            Pair(100, "AcDbLayerTableRecord");
            Pair(2, $"COLOR_{paletteIndex}");
            Pair(70, "0");
            Pair(62, "7");
            Pair(6, "CONTINUOUS");
        }
        Pair(0, "ENDTAB");
        Pair(0, "ENDSEC");
        Pair(0, "SECTION");
        Pair(2, "ENTITIES");

        foreach (var path in paths)
        {
            if ((uint)path.PaletteIndex >= (uint)palette.Count)
                throw new ArgumentException(
                    $"Vector path references palette index {path.PaletteIndex}, outside the {palette.Count}-color palette.",
                    nameof(paths));

            var points = path.Points;
            var count = path.IsClosed && points.Count > 1 && points[0] == points[^1]
                ? points.Count - 1
                : points.Count;
            if (count < 2)
                throw new ArgumentException("A DXF polyline must contain at least two distinct vertices.", nameof(paths));

            for (var index = 0; index < count; index++)
            {
                var point = points[index];
                if (point.X < -1e-9 || point.Y < -1e-9 ||
                    point.X > widthKnots + 1e-9 || point.Y > heightKnots + 1e-9)
                    throw new ArgumentException("A vector point lies outside the declared carpet dimensions.", nameof(paths));
            }

            var color = palette[path.PaletteIndex];
            var trueColor = (color.Red << 16) | (color.Green << 8) | color.Blue;
            Pair(0, "LWPOLYLINE");
            Pair(100, "AcDbEntity");
            Pair(8, $"COLOR_{path.PaletteIndex}");
            Pair(420, trueColor.ToString(CultureInfo.InvariantCulture));
            Pair(100, "AcDbPolyline");
            Pair(90, count.ToString(CultureInfo.InvariantCulture));
            Pair(70, path.IsClosed ? "1" : "0");
            for (var index = 0; index < count; index++)
            {
                Pair(10, Format(points[index].X * xScale));
                Pair(20, Format(heightMm - points[index].Y * yScale));
            }
        }

        Pair(0, "ENDSEC");
        Pair(0, "EOF");
        return output.ToString();

        void Pair(int code, string value)
        {
            output.Append(code.ToString(CultureInfo.InvariantCulture))
                .Append('\n')
                .Append(value)
                .Append('\n');
        }
    }

    private static string Format(double value) =>
        value.ToString("0.########", CultureInfo.InvariantCulture);
}
