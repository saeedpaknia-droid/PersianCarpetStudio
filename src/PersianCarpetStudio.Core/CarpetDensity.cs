namespace PersianCarpetStudio.Core;

/// <summary>Independent horizontal and vertical knot density, measured in knots per 7 cm.</summary>
public sealed record CarpetDensity
{
    public CarpetDensity(double horizontal, double vertical)
    {
        if (!double.IsFinite(horizontal) || horizontal <= 0)
            throw new ArgumentOutOfRangeException(nameof(horizontal));
        if (!double.IsFinite(vertical) || vertical <= 0)
            throw new ArgumentOutOfRangeException(nameof(vertical));

        Horizontal = horizontal;
        Vertical = vertical;
    }

    public double Horizontal { get; }
    public double Vertical { get; }
}
