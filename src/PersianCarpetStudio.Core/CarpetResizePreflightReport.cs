namespace PersianCarpetStudio.Core;

public sealed record CarpetResizeRegionRisk(
    string Name,
    CarpetRegionKind Kind,
    int SourceWidth,
    int SourceHeight,
    int TargetWidth,
    int TargetHeight,
    double HorizontalScale,
    double VerticalScale,
    bool IsAtRisk,
    string Reason);

public sealed record CarpetResizePreflightReport(
    int SourceWidth,
    int SourceHeight,
    int TargetWidth,
    int TargetHeight,
    int SourceUsedColors,
    int TargetUsedColors,
    IReadOnlyList<int> LostPaletteIndices,
    IReadOnlyList<CarpetResizeRegionRisk> RegionRisks)
{
    public bool HasWarnings => LostPaletteIndices.Count > 0 || RegionRisks.Any(item => item.IsAtRisk);

    public static CarpetResizePreflightReport Analyze(CarpetDocument source, CarpetDocument candidate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(candidate);
        if (source.Palette.Count != candidate.Palette.Count)
            throw new ArgumentException("Source and candidate must use the same palette.", nameof(candidate));

        var sourceColors = source.Grid.ToArray().Distinct().ToHashSet();
        var targetColors = candidate.Grid.ToArray().Distinct().ToHashSet();
        var lost = sourceColors.Except(targetColors).Order().ToArray();
        var risks = new List<CarpetResizeRegionRisk>();

        var count = Math.Min(source.Regions.Count, candidate.Regions.Count);
        for (var index = 0; index < count; index++)
        {
            var original = source.Regions[index];
            var resized = candidate.Regions[index];
            var horizontal = (double)resized.Width / original.Width;
            var vertical = (double)resized.Height / original.Height;
            var collapsed = resized.Width < 2 || resized.Height < 2;
            var stronglyReduced = horizontal < 0.5 || vertical < 0.5;
            var isAtRisk = collapsed || stronglyReduced;
            var reason = collapsed
                ? "The region is only one knot thick in the target; fine detail may disappear."
                : stronglyReduced
                    ? "The region is reduced below half its original size; inspect small motifs and outlines."
                    : "No severe dimensional reduction detected.";

            risks.Add(new CarpetResizeRegionRisk(
                original.Name, original.Kind, original.Width, original.Height,
                resized.Width, resized.Height, horizontal, vertical, isAtRisk, reason));
        }

        return new CarpetResizePreflightReport(
            source.Grid.Width, source.Grid.Height,
            candidate.Grid.Width, candidate.Grid.Height,
            sourceColors.Count, targetColors.Count,
            Array.AsReadOnly(lost), Array.AsReadOnly(risks.ToArray()));
    }
}
