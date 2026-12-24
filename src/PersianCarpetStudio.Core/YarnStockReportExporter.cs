using System.Globalization;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Core;

public sealed record YarnStockBalanceSummary(
    int PaletteIndex,
    string ColorHex,
    string MaterialName,
    long KnotCount,
    double OpeningStockGrams,
    double CurrentStockGrams,
    double ExpectedConsumptionGrams,
    double ShortfallGrams,
    double PricePerKilogram)
{
    public bool IsLowStock => ShortfallGrams > 0.0001;
}

/// <summary>Builds a balance and transaction CSV report for a carpet project's yarn ledger.</summary>
public static class YarnStockReportExporter
{
    public static IReadOnlyList<YarnStockBalanceSummary> GetBalanceSummary(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var usage = CarpetAnalyzer.Analyze(document).Colors.ToDictionary(item => item.PaletteIndex);
        var rows = new List<YarnStockBalanceSummary>(document.Palette.Count);

        for (var index = 0; index < document.Palette.Count; index++)
        {
            document.YarnProfiles.TryGetValue(index, out var profile);
            usage.TryGetValue(index, out var colorUsage);
            var opening = profile?.InventoryGrams ?? 0;
            var current = YarnStockLedger.GetBalance(opening, document.YarnStockMovements, index);
            var knots = colorUsage?.KnotCount ?? 0;
            var expected = profile is null ? 0 : knots * profile.GramsPerThousandKnots / 1000d;
            if (!double.IsFinite(expected))
                throw new InvalidOperationException(
                    $"Expected yarn consumption for palette index {index} exceeds the supported numeric range.");

            var shortfall = Math.Max(0, expected - current);
            if (!double.IsFinite(shortfall))
                throw new InvalidOperationException(
                    $"Yarn stock shortfall for palette index {index} exceeds the supported numeric range.");

            var color = document.Palette[index];
            rows.Add(new YarnStockBalanceSummary(
                index,
                $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                profile?.MaterialName ?? "Unspecified",
                knots,
                opening,
                current,
                expected,
                shortfall,
                profile?.PricePerKilogram ?? 0));
        }

        return Array.AsReadOnly(rows.ToArray());
    }

    public static string ExportCsv(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        static string Csv(string? value, bool protectSpreadsheetFormula = true)
        {
            var field = value ?? string.Empty;
            if (protectSpreadsheetFormula)
            {
                var firstSignificant = field.FirstOrDefault(character =>
                    !char.IsWhiteSpace(character) &&
                    !char.IsControl(character) &&
                    CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.Format);
                if (firstSignificant is '=' or '+' or '-' or '@')
                    field = "'" + field;
            }

            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }

        static string CsvNumber(double value) =>
            Csv(value.ToString("0.###", CultureInfo.InvariantCulture), protectSpreadsheetFormula: false);

        static string CsvInteger(long value) =>
            Csv(value.ToString(CultureInfo.InvariantCulture), protectSpreadsheetFormula: false);

        var lines = new List<string>
        {
            $"{Csv("Project")},{Csv(document.Name)}",
            $"{Csv("Report generated")},{Csv(DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture))}",
            "",
            string.Join(",", new[]
            {
                "Palette index", "Color", "Material", "Knots", "Opening stock (g)",
                "Current stock (g)", "Expected consumption (g; before waste)", "Shortfall (g)", "Price per kg"
            }.Select(value => Csv(value)))
        };

        foreach (var row in GetBalanceSummary(document))
        {
            lines.Add(string.Join(",", new[]
            {
                CsvInteger(row.PaletteIndex),
                Csv(row.ColorHex),
                Csv(row.MaterialName),
                CsvInteger(row.KnotCount),
                CsvNumber(row.OpeningStockGrams),
                CsvNumber(row.CurrentStockGrams),
                CsvNumber(row.ExpectedConsumptionGrams),
                CsvNumber(row.ShortfallGrams),
                CsvNumber(row.PricePerKilogram)
            }));
        }

        lines.Add("");
        lines.Add(string.Join(",", new[]
        {
            "Movement ID", "Occurred at", "Palette index", "Kind", "Delta grams",
            "Unit price per kg", "Supplier", "Invoice / reference", "Note"
        }.Select(value => Csv(value))));

        foreach (var movement in document.YarnStockMovements.OrderBy(item => item.OccurredAt))
        {
            lines.Add(string.Join(",", new[]
            {
                Csv(movement.Id.ToString("D")),
                Csv(movement.OccurredAt.ToString("O", CultureInfo.InvariantCulture)),
                CsvInteger(movement.PaletteIndex),
                Csv(movement.Kind.ToString()),
                CsvNumber(movement.DeltaGrams),
                CsvNumber(movement.UnitPricePerKilogram),
                Csv(movement.SupplierName),
                Csv(movement.ReferenceNumber),
                Csv(movement.Note)
            }));
        }

        lines.Add("");
        lines.Add(Csv("Note") + "," + Csv("Expected consumption is based on the saved grams-per-1,000-knots calibration and excludes the configurable waste allowance."));
        return string.Join(Environment.NewLine, lines);
    }
}
