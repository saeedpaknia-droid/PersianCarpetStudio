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
            var color = document.Palette[index];
            rows.Add(new YarnStockBalanceSummary(
                index,
                $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                profile?.MaterialName ?? "Unspecified",
                knots,
                opening,
                current,
                expected,
                Math.Max(0, expected - current),
                profile?.PricePerKilogram ?? 0));
        }

        return Array.AsReadOnly(rows.ToArray());
    }

    public static string ExportCsv(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        var lines = new List<string>
        {
            $"{Csv("Project")},{Csv(document.Name)}",
            $"{Csv("Report generated")},{Csv(DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture))}",
            "",
            string.Join(",", new[]
            {
                "Palette index", "Color", "Material", "Knots", "Opening stock (g)",
                "Current stock (g)", "Expected consumption (g; before waste)", "Shortfall (g)", "Price per kg"
            }.Select(Csv))
        };

        foreach (var row in GetBalanceSummary(document))
        {
            lines.Add(string.Join(",", new[]
            {
                row.PaletteIndex.ToString(CultureInfo.InvariantCulture),
                row.ColorHex,
                row.MaterialName,
                row.KnotCount.ToString(CultureInfo.InvariantCulture),
                Number(row.OpeningStockGrams),
                Number(row.CurrentStockGrams),
                Number(row.ExpectedConsumptionGrams),
                Number(row.ShortfallGrams),
                Number(row.PricePerKilogram)
            }.Select(Csv)));
        }

        lines.Add("");
        lines.Add(string.Join(",", new[]
        {
            "Movement ID", "Occurred at", "Palette index", "Kind", "Delta grams",
            "Unit price per kg", "Supplier", "Invoice / reference", "Note"
        }.Select(Csv)));

        foreach (var movement in document.YarnStockMovements.OrderBy(item => item.OccurredAt))
        {
            lines.Add(string.Join(",", new[]
            {
                movement.Id.ToString("D"),
                movement.OccurredAt.ToString("O", CultureInfo.InvariantCulture),
                movement.PaletteIndex.ToString(CultureInfo.InvariantCulture),
                movement.Kind.ToString(),
                Number(movement.DeltaGrams),
                Number(movement.UnitPricePerKilogram),
                movement.SupplierName,
                movement.ReferenceNumber,
                movement.Note
            }.Select(Csv)));
        }

        lines.Add("");
        lines.Add(Csv("Note") + "," + Csv("Expected consumption is based on the saved grams-per-1,000-knots calibration and excludes the configurable waste allowance."));
        return string.Join(Environment.NewLine, lines);
    }
}
