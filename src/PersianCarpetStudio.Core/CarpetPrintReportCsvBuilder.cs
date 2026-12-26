using System.Globalization;
using System.IO;
using System.Text;

namespace PersianCarpetStudio.Core;

/// <summary>Builds a culture-independent CSV export of carpet dimensions, color usage, and calibrated yarn estimates.</summary>
public static class CarpetPrintReportCsvBuilder
{
    private const string Header =
        "record_type,carpet_name,designer,width_knots,height_rows,physical_width_cm,physical_height_cm,density_horizontal,density_vertical,total_knots,palette_index,red,green,blue,knot_count,percentage,estimated_yarn_grams,stock_grams,purchase_grams";

    public static string Build(CarpetDocument document, string? designer = null)
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        Write(writer, document, designer);
        return writer.ToString();
    }

    /// <summary>Writes the production report incrementally without buffering the complete CSV.</summary>
    public static void Write(TextWriter writer, CarpetDocument document, string? designer = null)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(document);
        designer ??= string.Empty;

        var report = CarpetPrintPaletteReportBuilder.Build(document);
        var physicalWidth = document.Grid.Width / document.Density.Horizontal * 7d;
        var physicalHeight = document.Grid.Height / document.Density.Vertical * 7d;
        AppendRow(writer, Header.Split(','));
        AppendRow(writer,
            "summary", SafeText(document.Name), SafeText(designer),
            Number(document.Grid.Width), Number(document.Grid.Height),
            Number(physicalWidth), Number(physicalHeight),
            Number(document.Density.Horizontal), Number(document.Density.Vertical),
            Number(report.TotalKnots),
            "", "", "", "", "", "", "", "", "");

        foreach (var entry in report.Entries)
        {
            string consumption = "";
            string stock = "";
            string purchase = "";
            if (document.YarnProfiles.TryGetValue(entry.PaletteIndex, out var profile))
            {
                var grams = entry.KnotCount * profile.GramsPerThousandKnots / 1000d;
                if (!double.IsFinite(grams))
                    throw new InvalidOperationException($"Yarn estimate for palette index {entry.PaletteIndex} is not finite.");
                var balance = YarnStockLedger.GetBalance(
                    profile.InventoryGrams, document.YarnStockMovements, entry.PaletteIndex);
                consumption = Number(grams);
                stock = Number(balance);
                purchase = Number(Math.Max(0, grams - balance));
            }

            AppendRow(writer,
                "color", SafeText(document.Name), SafeText(designer),
                Number(document.Grid.Width), Number(document.Grid.Height),
                Number(physicalWidth), Number(physicalHeight),
                Number(document.Density.Horizontal), Number(document.Density.Vertical),
                Number(report.TotalKnots),
                Number(entry.PaletteIndex),
                Number(entry.Color.Red), Number(entry.Color.Green), Number(entry.Color.Blue),
                Number(entry.KnotCount), Number(entry.Percentage),
                consumption, stock, purchase);
        }
    }

    private static string SafeText(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        var firstVisible = 0;
        while (firstVisible < value.Length)
        {
            var character = value[firstVisible];
            if (character is '\t' or '\r' or '\n')
                return "'" + value;
            if (char.IsWhiteSpace(character) || char.IsControl(character) ||
                CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.Format)
            {
                firstVisible++;
                continue;
            }
            break;
        }

        return firstVisible < value.Length && value[firstVisible] is '=' or '+' or '-' or '@'
            ? "'" + value
            : value;
    }

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Number(double value) => value.ToString("0.################", CultureInfo.InvariantCulture);

    private static void AppendRow(TextWriter writer, params string[] fields)
    {
        for (var index = 0; index < fields.Length; index++)
        {
            if (index > 0) writer.Write(',');
            var field = fields[index] ?? string.Empty;
            if (field.IndexOfAny([',', '"', '\r', '\n']) >= 0)
            {
                writer.Write('"');
                writer.Write(field.Replace("\"", "\"\"", StringComparison.Ordinal));
                writer.Write('"');
            }
            else
            {
                writer.Write(field);
            }
        }
        writer.Write("\r\n");
    }
}
