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
    private int? _usedColorCount;

    /// <summary>Total number of distinct palette colors actually used by the knot map.</summary>
    public int UsedColorCount
    {
        get => _usedColorCount ?? Colors.Count(color => color.KnotCount > 0);
        init => _usedColorCount = value;
    }

    /// <summary>Number of used colors whose individual usage rows were omitted to protect UI memory.</summary>
    public int OmittedColorCount { get; init; }
}

public static class CarpetAnalyzer
{
    public const int MaximumDetailedColorCount = 512;

    /// <summary>
    /// Analyzes a carpet and returns complete per-color details only when the number of
    /// used colors fits the requested interactive limit. The used-color count stays exact
    /// even when the detailed breakdown is omitted.
    /// </summary>
    public static CarpetAnalysisResult Analyze(CarpetDocument document, int maximumColorDetails = MaximumDetailedColorCount)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (maximumColorDetails < 1 || maximumColorDetails > 4096)
            throw new ArgumentOutOfRangeException(nameof(maximumColorDetails),
                "Detailed color output must be between 1 and 4,096 entries.");

        // One bit per palette entry keeps exact usage counting bounded even for raw
        // source images with millions of distinct RGBA colors.
        var usedPaletteIndices = new System.Collections.BitArray(document.Palette.Count);
        Dictionary<int, long>? counts = new Dictionary<int, long>();
        var detailsComplete = true;

        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
        {
            var paletteIndex = document.Grid.GetColorIndex(x, y);
            usedPaletteIndices[paletteIndex] = true;

            if (!detailsComplete) continue;
            if (counts!.TryGetValue(paletteIndex, out var currentCount))
            {
                counts![paletteIndex] = checked(currentCount + 1);
            }
            else if (counts!.Count < maximumColorDetails)
            {
                counts!.Add(paletteIndex, 1);
            }
            else
            {
                // A raw photograph can contain millions of exact colors. Once the
                // interactive detail budget is exceeded, stop retaining per-color
                // counts; the exact distinct-color total is still available in the bitset.
                detailsComplete = false;
                counts!.Clear();
                counts = null;
            }
        }

        var usedColorCount = CountSetBits(usedPaletteIndices);
        var total = checked((long)document.Grid.Width * document.Grid.Height);
        var usages = detailsComplete
            ? counts!
                .OrderByDescending(pair => pair.Value)
                .ThenBy(pair => pair.Key)
                .Select(pair => new CarpetColorUsage(
                    pair.Key,
                    document.Palette[pair.Key],
                    pair.Value,
                    pair.Value * 100d / total))
                .ToArray()
            : Array.Empty<CarpetColorUsage>();

        return new CarpetAnalysisResult(
            total,
            document.Grid.Width,
            document.Grid.Height,
            document.Grid.Width / document.Density.Horizontal * 7d,
            document.Grid.Height / document.Density.Vertical * 7d,
            Array.AsReadOnly(usages))
        {
            UsedColorCount = usedColorCount,
            OmittedColorCount = detailsComplete ? 0 : usedColorCount
        };
    }

    private static int CountSetBits(System.Collections.BitArray bits)
    {
        var count = 0;
        foreach (bool isSet in bits)
            if (isSet) count++;
        return count;
    }
}
