namespace PersianCarpetStudio.Core;

/// <summary>Usage statistics for one palette entry.</summary>
public sealed record CarpetColorUsage(int PaletteIndex, PaletteColor Color, long KnotCount, double Percentage);

/// <summary>Exact structural and color statistics for a carpet document.</summary>
public sealed record CarpetAnalysisResult(
    long TotalKnots,
    int WidthKnots,
    int HeightKnots,
    double WidthCentimeters,
    double HeightCentimeters,
    IReadOnlyList<CarpetColorUsage> Colors)
{
    public int UsedColorCount => Colors.Count(color => color.KnotCount > 0);
}

public static class CarpetAnalyzer
{
    public static CarpetAnalysisResult Analyze(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var counts = new long[document.Palette.Count];
        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
            counts[document.Grid.GetColorIndex(x, y)]++;

        var total = checked((long)document.Grid.Width * document.Grid.Height);
        var usages = new CarpetColorUsage[counts.Length];
        for (var i = 0; i < counts.Length; i++)
            usages[i] = new CarpetColorUsage(i, document.Palette[i], counts[i], counts[i] * 100d / total);

        return new CarpetAnalysisResult(
            total,
            document.Grid.Width,
            document.Grid.Height,
            document.Grid.Width / document.Density.Horizontal * 7d,
            document.Grid.Height / document.Density.Vertical * 7d,
            usages);
    }
}
