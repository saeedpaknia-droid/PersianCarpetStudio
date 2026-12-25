using System.Globalization;
using System.Xml.Linq;

namespace PersianCarpetStudio.Core;

/// <summary>Exports palette-aware vector paths to a scale-aware, standards-based SVG document.</summary>
public static class CarpetSvgExporter
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    public static string ToSvg(
        IReadOnlyList<CarpetVectorPath> paths,
        CarpetPalette palette,
        int widthKnots,
        int heightKnots,
        CarpetDensity density,
        double strokeWidthKnots = 0.18)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(density);
        if (widthKnots <= 0) throw new ArgumentOutOfRangeException(nameof(widthKnots));
        if (heightKnots <= 0) throw new ArgumentOutOfRangeException(nameof(heightKnots));
        if (!double.IsFinite(strokeWidthKnots) || strokeWidthKnots <= 0)
            throw new ArgumentOutOfRangeException(nameof(strokeWidthKnots));
        if (paths.Any(path => path is null))
            throw new ArgumentException("The vector path collection cannot contain null entries.", nameof(paths));

        var root = new XElement(Svg + "svg",
            new XAttribute("version", "1.1"),
            new XAttribute("width", Format(widthKnots * 70d / density.Horizontal) + "mm"),
            new XAttribute("height", Format(heightKnots * 70d / density.Vertical) + "mm"),
            new XAttribute("viewBox", $"0 0 {widthKnots} {heightKnots}"),
            new XAttribute("data-coordinate-system", "carpet-knots"));

        foreach (var path in paths)
        {
            if ((uint)path.PaletteIndex >= (uint)palette.Count)
                throw new ArgumentException(
                    $"Vector path references palette index {path.PaletteIndex}, outside the {palette.Count}-color palette.",
                    nameof(paths));

            foreach (var point in path.Points)
            {
                if (point.X < -1e-9 || point.Y < -1e-9 ||
                    point.X > widthKnots + 1e-9 || point.Y > heightKnots + 1e-9)
                    throw new ArgumentException("A vector point lies outside the declared carpet dimensions.", nameof(paths));
            }

            var color = palette[path.PaletteIndex];
            var pointCount = path.Points.Count;
            var count = path.IsClosed && pointCount > 1 && path.Points[0] == path.Points[^1]
                ? pointCount - 1
                : pointCount;
            var commands = new List<string>(count + 1);
            for (var index = 0; index < count; index++)
            {
                var point = path.Points[index];
                commands.Add((index == 0 ? "M " : "L ") + Format(point.X) + " " + Format(point.Y));
            }
            if (path.IsClosed) commands.Add("Z");

            root.Add(new XElement(Svg + "path",
                new XAttribute("d", string.Join(" ", commands)),
                new XAttribute("fill", "none"),
                new XAttribute("stroke", $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}"),
                new XAttribute("stroke-opacity", Format(color.Alpha / 255d)),
                new XAttribute("stroke-width", Format(strokeWidthKnots)),
                new XAttribute("stroke-linecap", "round"),
                new XAttribute("stroke-linejoin", "round"),
                new XAttribute("data-palette-index", path.PaletteIndex),
                new XAttribute("data-path-kind", path.Kind.ToString().ToLowerInvariant())));
        }

        return new XDocument(root).ToString(SaveOptions.DisableFormatting);
    }

    private static string Format(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
