namespace PersianCarpetStudio.Core;

public sealed record CarpetAirbrushOptions(
    int CenterX,
    int CenterY,
    int Radius,
    int PaletteIndex,
    double Density = 0.35,
    int Seed = 1);

public sealed record CarpetAirbrushResult(KnotGrid Grid, int DepositedKnotCount, int ChangedKnotCount);

/// <summary>Deterministic indexed-color airbrush with reproducible point deposition.</summary>
public static class CarpetAirbrush
{
    public static CarpetAirbrushResult Apply(
        KnotGrid source,
        CarpetAirbrushOptions options,
        int paletteCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);
        if ((uint)options.CenterX >= (uint)source.Width)
            throw new ArgumentOutOfRangeException(nameof(options.CenterX));
        if ((uint)options.CenterY >= (uint)source.Height)
            throw new ArgumentOutOfRangeException(nameof(options.CenterY));
        if (options.Radius is < 1 or > 256)
            throw new ArgumentOutOfRangeException(nameof(options.Radius));
        if (paletteCount < 1 || options.PaletteIndex < 0 || options.PaletteIndex >= paletteCount)
            throw new ArgumentOutOfRangeException(nameof(options.PaletteIndex));
        if (!double.IsFinite(options.Density) || options.Density is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(options.Density));

        var output = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            output.SetColorIndex(x, y, source.GetColorIndex(x, y));

        var deposited = 0;
        var changed = 0;
        var radiusSquared = (long)options.Radius * options.Radius;
        for (var dy = -options.Radius; dy <= options.Radius; dy++)
        for (var dx = -options.Radius; dx <= options.Radius; dx++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if ((long)dx * dx + (long)dy * dy > radiusSquared)
                continue;
            var x = options.CenterX + dx;
            var y = options.CenterY + dy;
            if ((uint)x >= (uint)source.Width || (uint)y >= (uint)source.Height)
                continue;
            if (UnitSample(x, y, options.Seed) >= options.Density)
                continue;

            deposited++;
            if (output.GetColorIndex(x, y) != options.PaletteIndex)
            {
                output.SetColorIndex(x, y, options.PaletteIndex);
                changed++;
            }
        }

        return new CarpetAirbrushResult(output, deposited, changed);
    }

    private static double UnitSample(int x, int y, int seed)
    {
        unchecked
        {
            uint value = (uint)seed;
            value ^= (uint)x * 0x9E3779B9u;
            value ^= (uint)y * 0x85EBCA6Bu;
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            value ^= value >> 16;
            return value / 4294967296d;
        }
    }
}
