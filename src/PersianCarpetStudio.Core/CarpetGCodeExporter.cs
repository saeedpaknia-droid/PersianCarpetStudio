using System.Globalization;
using System.Text;

namespace PersianCarpetStudio.Core;

public sealed record CarpetGCodeExportOptions
{
    /// <summary>Linear feed rate used for G1 stitch/path moves in millimetres per minute.</summary>
    public double StitchFeedRateMmPerMinute { get; init; } = 7200;

    /// <summary>Emit an operator pause when the palette color changes. The controller must support M0.</summary>
    public bool PauseForPaletteChanges { get; init; }
}

/// <summary>
/// Exports generic metric G-code (G21/G90/G0/G1/M2) for review and machine-profile
/// adaptation. It does not emit Z, needle, yarn, clamp, homing, tension or vendor-specific
/// commands; do not send it directly to production equipment without controller validation.
/// </summary>
public static class CarpetGCodeExporter
{
    public static string ToGCode(
        IReadOnlyList<CarpetVectorPath> paths,
        int widthKnots,
        int heightKnots,
        CarpetDensity density,
        CarpetGCodeExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(density);
        options ??= new CarpetGCodeExportOptions();
        if (widthKnots <= 0) throw new ArgumentOutOfRangeException(nameof(widthKnots));
        if (heightKnots <= 0) throw new ArgumentOutOfRangeException(nameof(heightKnots));
        if (!double.IsFinite(options.StitchFeedRateMmPerMinute) ||
            options.StitchFeedRateMmPerMinute <= 0)
            throw new ArgumentOutOfRangeException(nameof(options.StitchFeedRateMmPerMinute));
        if (paths.Any(path => path is null))
            throw new ArgumentException("The vector path collection cannot contain null entries.", nameof(paths));

        var xScale = 70d / density.Horizontal;
        var yScale = 70d / density.Vertical;
        var output = new StringBuilder();
        output.AppendLine("; Generic G-code exported by PersianCarpetStudio");
        output.AppendLine("; Review the machine dialect, origin, homing and tool controls before production.");
        output.AppendLine("G21");
        output.AppendLine("G90");
        output.AppendLine("G94");

        int? currentColor = null;
        foreach (var path in paths)
        {
            if (path.Points.Count < 2) continue;
            foreach (var point in path.Points)
            {
                if (point.X < -1e-9 || point.Y < -1e-9 ||
                    point.X > widthKnots + 1e-9 || point.Y > heightKnots + 1e-9)
                    throw new ArgumentException("A vector point lies outside the declared carpet dimensions.", nameof(paths));
            }

            if (currentColor != path.PaletteIndex)
            {
                currentColor = path.PaletteIndex;
                output.Append("; PALETTE_INDEX ").AppendLine(currentColor.Value.ToString(CultureInfo.InvariantCulture));
                if (options.PauseForPaletteChanges) output.AppendLine("M0 ; Change yarn/color as required");
            }

            var first = path.Points[0];
            output.Append("; PATH ").Append(path.Kind.ToString().ToUpperInvariant())
                .Append(path.IsClosed ? " CLOSED" : " OPEN").AppendLine();
            output.Append("G0 X").Append(Format(first.X * xScale))
                .Append(" Y").AppendLine(Format(first.Y * yScale));
            for (var index = 1; index < path.Points.Count; index++)
            {
                var point = path.Points[index];
                output.Append("G1 X").Append(Format(point.X * xScale))
                    .Append(" Y").Append(Format(point.Y * yScale));
                if (index == 1)
                    output.Append(" F").Append(Format(options.StitchFeedRateMmPerMinute));
                output.AppendLine();
            }
        }

        output.AppendLine("M2");
        return output.ToString();
    }

    private static string Format(double value) =>
        value.ToString("0.###", CultureInfo.InvariantCulture);
}
