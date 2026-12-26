namespace PersianCarpetStudio.Core;

/// <summary>
/// A controller-neutral machine geometry profile. This controls coordinate mapping,
/// work-envelope validation and feed rate only; it is not a controller dialect.
/// </summary>
public sealed record CarpetMachineProfile
{
    public string Name { get; init; } = "Generic metric machine";
    public double OriginXMillimeters { get; init; }
    public double OriginYMillimeters { get; init; }
    public bool ReverseXAxis { get; init; }
    public bool ReverseYAxis { get; init; }
    public double MaximumWorkWidthMillimeters { get; init; } = 1000;
    public double MaximumWorkHeightMillimeters { get; init; } = 1000;
    public double StitchFeedRateMillimetersPerMinute { get; init; } = 7200;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 100)
            throw new ArgumentException("Machine profile name must contain 1 to 100 characters.", nameof(Name));
        ValidateFinite(OriginXMillimeters, nameof(OriginXMillimeters));
        ValidateFinite(OriginYMillimeters, nameof(OriginYMillimeters));
        if (!double.IsFinite(MaximumWorkWidthMillimeters) || MaximumWorkWidthMillimeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaximumWorkWidthMillimeters));
        if (!double.IsFinite(MaximumWorkHeightMillimeters) || MaximumWorkHeightMillimeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaximumWorkHeightMillimeters));
        if (!double.IsFinite(StitchFeedRateMillimetersPerMinute) ||
            StitchFeedRateMillimetersPerMinute <= 0 || StitchFeedRateMillimetersPerMinute > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(StitchFeedRateMillimetersPerMinute));
    }

    private static void ValidateFinite(double value, string name)
    {
        if (!double.IsFinite(value) || Math.Abs(value) > 1_000_000)
            throw new ArgumentOutOfRangeException(name);
    }
}
