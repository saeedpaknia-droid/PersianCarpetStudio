namespace PersianCarpetStudio.Core;

/// <summary>A deterministic, explainable resize-policy recommendation for a semantic carpet region.</summary>
public sealed record CarpetResizePolicyRecommendation(
    CarpetRegionKind Kind,
    RegionResizePolicy Policy,
    string Reason);

/// <summary>
/// Chooses a safe starting policy from a region's semantic role. This does not override
/// a user's existing policy; callers explicitly opt in by applying the recommendation.
/// </summary>
public static class CarpetResizePolicyAdvisor
{
    public static CarpetResizePolicyRecommendation Recommend(CarpetRegionKind kind) => kind switch
    {
        CarpetRegionKind.Medallion => new(kind, RegionResizePolicy.PreserveAspect,
            "Keep the central medallion's proportions; center it inside its resized bounds."),
        CarpetRegionKind.Corner => new(kind, RegionResizePolicy.PreserveAspect,
            "Keep corner ornament proportions and avoid stretching its motifs."),
        CarpetRegionKind.Border => new(kind, RegionResizePolicy.RepeatAlongLongAxis,
            "Repeat the border along its long direction while preserving its thickness pattern."),
        CarpetRegionKind.Motif => new(kind, RegionResizePolicy.PreserveAspect,
            "Preserve the motif's proportions to avoid distorting its drawing."),
        CarpetRegionKind.Custom => new(kind, RegionResizePolicy.Independent,
            "Keep the standard map resize unless the user chooses a semantic treatment."),
        CarpetRegionKind.Field => new(kind, RegionResizePolicy.FitToBounds,
            "Scale the selected field area to its destination bounds. Check adjacent motifs and medallion edges after resizing."),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static CarpetRegion ApplyRecommendation(CarpetRegion region)
    {
        ArgumentNullException.ThrowIfNull(region);
        var recommendation = Recommend(region.Kind);
        return new CarpetRegion(region.Name, region.Kind, region.X, region.Y,
            region.Width, region.Height, recommendation.Policy);
    }
}
