namespace PersianCarpetStudio.Core;

public enum CarpetSurfaceKind
{
    Pile,
    Loop,
    DoublePile
}

public enum CarpetYarnMaterialKind
{
    Wool,
    Silk,
    Cotton,
    Synthetic,
    Blend
}

/// <summary>Physical and optical yarn settings for one indexed palette material.</summary>
public sealed record CarpetSurfaceProfile(
    int PaletteIndex,
    CarpetSurfaceKind Kind,
    double PileHeightMillimeters,
    double LoopHeightMillimeters,
    double DoublePileHeightMillimeters,
    CarpetYarnMaterialKind Material = CarpetYarnMaterialKind.Wool,
    double YarnDiameterMillimeters = 0.25,
    double Roughness = 0.72,
    double Sheen = 0.15,
    double CompressionModulusKPa = 120,
    double MaximumCompressionRatio = 0.35,
    double PileDirectionDegrees = 0)
{
    public double ResolveHeight() => ResolveHeight(0);

    public double ResolveHeight(double appliedPressureKPa)
    {
        var nominalHeight = Kind switch
        {
            CarpetSurfaceKind.Pile => PileHeightMillimeters,
            CarpetSurfaceKind.Loop => LoopHeightMillimeters,
            CarpetSurfaceKind.DoublePile => DoublePileHeightMillimeters,
            _ => throw new ArgumentOutOfRangeException(nameof(Kind))
        };
        if (appliedPressureKPa <= 0 || nominalHeight <= 0) return nominalHeight;
        var compression = appliedPressureKPa /
            (appliedPressureKPa + CompressionModulusKPa) * MaximumCompressionRatio;
        return nominalHeight * (1 - compression);
    }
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
    public IReadOnlyDictionary<int, CarpetSurfaceProfile> MaterialProfiles { get; init; } =
        new Dictionary<int, CarpetSurfaceProfile>();

    public double AppliedPressureKPa { get; init; }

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
        double backingHeightMillimeters = 1.0,
        double appliedPressureKPa = 0)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(profiles);
        if (!double.IsFinite(backingHeightMillimeters) || backingHeightMillimeters < 0 ||
            backingHeightMillimeters > 20)
            throw new ArgumentOutOfRangeException(nameof(backingHeightMillimeters));
        if (!double.IsFinite(appliedPressureKPa) || appliedPressureKPa < 0 || appliedPressureKPa > 5000)
            throw new ArgumentOutOfRangeException(nameof(appliedPressureKPa));

        foreach (var pair in profiles)
        {
            var profile = pair.Value;
            if (profile is null || pair.Key != profile.PaletteIndex ||
                (uint)pair.Key >= (uint)document.Palette.Count)
                throw new ArgumentException("Surface profiles must use matching, valid palette indices.", nameof(profiles));
            if (!Enum.IsDefined(profile.Kind) ||
                !Enum.IsDefined(profile.Material) ||
                !ValidHeight(profile.PileHeightMillimeters) ||
                !ValidHeight(profile.LoopHeightMillimeters) ||
                !ValidHeight(profile.DoublePileHeightMillimeters) ||
                !double.IsFinite(profile.YarnDiameterMillimeters) || profile.YarnDiameterMillimeters is < 0.05 or > 3 ||
                !UnitInterval(profile.Roughness) ||
                !UnitInterval(profile.Sheen) ||
                !double.IsFinite(profile.CompressionModulusKPa) || profile.CompressionModulusKPa is < 1 or > 10000 ||
                !double.IsFinite(profile.MaximumCompressionRatio) || profile.MaximumCompressionRatio is < 0 or > 0.8 ||
                !double.IsFinite(profile.PileDirectionDegrees))
                throw new ArgumentException("Surface heights, yarn dimensions and material properties are outside their supported ranges.", nameof(profiles));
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

            var surfaceHeight = profile.ResolveHeight(appliedPressureKPa);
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
            Array.AsReadOnly(materialUsage))
        {
            MaterialProfiles = new System.Collections.ObjectModel.ReadOnlyDictionary<int, CarpetSurfaceProfile>(
                profiles.ToDictionary(pair => pair.Key, pair => pair.Value)),
            AppliedPressureKPa = appliedPressureKPa
        };
    }

    private static bool ValidHeight(double value) =>
        double.IsFinite(value) && value >= 0 && value <= 30;

    private static bool UnitInterval(double value) =>
        double.IsFinite(value) && value >= 0 && value <= 1;
}
