namespace PersianCarpetStudio.Core;

public enum CarpetSurfaceKind
{
    Pile,
    Loop,
    DoublePile
}

/// <summary>Physical surface settings for one palette entry, expressed in millimeters.</summary>
public sealed record CarpetSurfaceProfile(
    int PaletteIndex,
    CarpetSurfaceKind Kind,
    double PileHeightMillimeters,
    double LoopHeightMillimeters,
    double DoublePileHeightMillimeters)
{
    public double ResolveHeight() => Kind switch
    {
        CarpetSurfaceKind.Pile => PileHeightMillimeters,
        CarpetSurfaceKind.Loop => LoopHeightMillimeters,
        CarpetSurfaceKind.DoublePile => DoublePileHeightMillimeters,
        _ => throw new ArgumentOutOfRangeException(nameof(Kind))
    };
}

public sealed record CarpetSurfaceMaterialUsage(
    int PaletteIndex,
    CarpetSurfaceKind Kind,
    long KnotCount,
    double CoveragePercent,
    double SurfaceHeightMillimeters);

public sealed record CarpetSurfaceSimulationResult(
    int Width,
    int Height,
    double[] HeightMapMillimeters,
    CarpetSurfaceKind[] SurfaceKinds,
    double MinimumHeightMillimeters,
    double MaximumHeightMillimeters,
    double AverageHeightMillimeters,
    IReadOnlyList<CarpetSurfaceMaterialUsage> MaterialUsage)
{
    public double GetHeight(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));
        return HeightMapMillimeters[checked(y * Width + x)];
    }

    public CarpetSurfaceKind GetKind(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));
        return SurfaceKinds[checked(y * Width + x)];
    }
}

/// <summary>
/// Builds a deterministic per-knot physical height/material map for relief rendering.
/// This is a geometric preview model, not a yarn physics or loom-controller simulator.
/// </summary>
public static class CarpetSurfaceSimulator
{
    public static CarpetSurfaceSimulationResult Simulate(
        CarpetDocument document,
        IReadOnlyDictionary<int, CarpetSurfaceProfile> profiles,
        double backingHeightMillimeters = 1.0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(profiles);
        if (!double.IsFinite(backingHeightMillimeters) || backingHeightMillimeters < 0 ||
            backingHeightMillimeters > 20)
            throw new ArgumentOutOfRangeException(nameof(backingHeightMillimeters));

        foreach (var pair in profiles)
        {
            var profile = pair.Value;
            if (profile is null || pair.Key != profile.PaletteIndex ||
                (uint)pair.Key >= (uint)document.Palette.Count)
                throw new ArgumentException("Surface profiles must use matching, valid palette indices.", nameof(profiles));
            if (!Enum.IsDefined(profile.Kind) ||
                !ValidHeight(profile.PileHeightMillimeters) ||
                !ValidHeight(profile.LoopHeightMillimeters) ||
                !ValidHeight(profile.DoublePileHeightMillimeters))
                throw new ArgumentException("Surface profile heights must be finite values between 0 and 30 mm.", nameof(profiles));
        }

        var count = checked(document.Grid.Width * document.Grid.Height);
        var heights = new double[count];
        var kinds = new CarpetSurfaceKind[count];
        var usage = new Dictionary<(int PaletteIndex, CarpetSurfaceKind Kind, double Height), long>();
        var minimum = double.MaxValue;
        var maximum = double.MinValue;
        double total = 0;

        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
        {
            var index = document.Grid.GetColorIndex(x, y);
            if (!profiles.TryGetValue(index, out var profile))
                throw new ArgumentException($"No surface profile is defined for palette index {index}.", nameof(profiles));

            var surfaceHeight = profile.ResolveHeight();
            var height = checked(backingHeightMillimeters + surfaceHeight);
            var offset = checked(y * document.Grid.Width + x);
            heights[offset] = height;
            kinds[offset] = profile.Kind;
            minimum = Math.Min(minimum, height);
            maximum = Math.Max(maximum, height);
            total += height;
            var key = (index, profile.Kind, surfaceHeight);
            usage[key] = usage.TryGetValue(key, out var current) ? checked(current + 1) : 1;
        }

        var totalKnots = count;
        var materialUsage = usage.OrderBy(pair => pair.Key.PaletteIndex)
            .Select(pair => new CarpetSurfaceMaterialUsage(
                pair.Key.PaletteIndex,
                pair.Key.Kind,
                pair.Value,
                pair.Value * 100d / totalKnots,
                pair.Key.Height))
            .ToArray();

        return new CarpetSurfaceSimulationResult(
            document.Grid.Width,
            document.Grid.Height,
            heights,
            kinds,
            minimum,
            maximum,
            total / totalKnots,
            Array.AsReadOnly(materialUsage));
    }

    private static bool ValidHeight(double value) =>
        double.IsFinite(value) && value >= 0 && value <= 30;
}
