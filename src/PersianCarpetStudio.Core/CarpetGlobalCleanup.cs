namespace PersianCarpetStudio.Core;

public sealed record CarpetGlobalCleanupOptions
{
    public bool RemoveSmallComponents { get; init; } = true;
    public int MaximumComponentKnots { get; init; } = 1;
    public int? ComponentPaletteIndex { get; init; }
    public CarpetNeighborConnectivity ComponentConnectivity { get; init; } = CarpetNeighborConnectivity.FourWay;
    public bool ApplyNeighborFilter { get; init; }
    public int MinimumNeighborVotes { get; init; } = 5;
    public int? NeighborPaletteIndex { get; init; }
    public CarpetNeighborConnectivity NeighborConnectivity { get; init; } = CarpetNeighborConnectivity.EightWay;
    public IReadOnlyList<CarpetPatternFilterRule>? PatternRules { get; init; }
    public bool AllowPartialPatternWindows { get; init; }
}

public sealed record CarpetGlobalCleanupStageResult(
    string Stage,
    int ChangedKnotCount,
    int MatchCount);

public sealed record CarpetGlobalCleanupResult(
    KnotGrid Grid,
    IReadOnlyList<CarpetGlobalCleanupStageResult> Stages,
    int TotalStageChanges);

/// <summary>
/// Runs selected non-destructive cleanup stages in a fixed order. Every stage consumes
/// the previous stage's output; each individual filter still reads a stable snapshot.
/// </summary>
public static class CarpetGlobalCleanup
{
    public static CarpetGlobalCleanupResult Apply(
        KnotGrid source,
        int paletteCount,
        CarpetGlobalCleanupOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount is < 1 or > 256)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            if ((uint)source.GetColorIndex(x, y) >= (uint)paletteCount)
                throw new ArgumentException("The knot grid contains a color outside the supplied palette.", nameof(source));
        if (options.ComponentPaletteIndex is int componentColor &&
            (uint)componentColor >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(nameof(options.ComponentPaletteIndex));
        if (options.NeighborPaletteIndex is int neighborColor &&
            (uint)neighborColor >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(nameof(options.NeighborPaletteIndex));

        if (!options.RemoveSmallComponents && !options.ApplyNeighborFilter &&
            (options.PatternRules is null || options.PatternRules.Count == 0))
            throw new ArgumentException("At least one cleanup stage must be enabled.", nameof(options));

        var current = source;
        var stages = new List<CarpetGlobalCleanupStageResult>();
        if (options.RemoveSmallComponents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = CarpetMapCleanup.RemoveSmallComponents(
                current, options.MaximumComponentKnots, options.ComponentPaletteIndex,
                cancellationToken, options.ComponentConnectivity);
            current = result.Grid;
            stages.Add(new CarpetGlobalCleanupStageResult(
                "Small components", result.ChangedKnotCount, result.ProcessedComponentCount));
        }

        if (options.ApplyNeighborFilter)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = CarpetMapCleanup.ApplyNeighborFilter(
                current, options.MinimumNeighborVotes, options.NeighborPaletteIndex,
                cancellationToken, options.NeighborConnectivity);
            current = result.Grid;
            stages.Add(new CarpetGlobalCleanupStageResult(
                "Neighbor filter", result.ChangedKnotCount, result.ProcessedComponentCount));
        }

        if (options.PatternRules is { Count: > 0 } rules)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = CarpetPatternFilter.Apply(
                current, paletteCount, rules, options.AllowPartialPatternWindows, cancellationToken);
            current = result.Grid;
            stages.Add(new CarpetGlobalCleanupStageResult(
                "Pattern filter", result.ChangedKnotCount, result.RuleMatchCounts.Sum()));
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetGlobalCleanupResult(
            current,
            Array.AsReadOnly(stages.ToArray()),
            stages.Sum(stage => stage.ChangedKnotCount));
    }
}
