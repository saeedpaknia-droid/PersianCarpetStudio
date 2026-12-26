namespace PersianCarpetStudio.Core;

/// <summary>Options for repeating an indexed motif into a larger carpet map.</summary>
public sealed record CarpetPatternRepeatOptions(
    int Columns,
    int Rows,
    int HorizontalGapKnots = 0,
    int VerticalGapKnots = 0,
    bool MirrorAlternateColumns = false,
    bool MirrorAlternateRows = false,
    bool StaggerAlternateRows = false,
    int GapPaletteIndex = 0);

/// <summary>
/// Tiles a source motif into a new indexed knot grid. Palette indices are copied exactly;
/// optional gaps use one explicit palette index. The source grid is never modified.
/// </summary>
public static class CarpetPatternRepeater
{
    public static KnotGrid Repeat(KnotGrid motif, int paletteCount, CarpetPatternRepeatOptions options)
    {
        ArgumentNullException.ThrowIfNull(motif);
        ArgumentNullException.ThrowIfNull(options);
        if (paletteCount < 1) throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if (options.Columns is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(options), "تعداد ستون‌های تکرار باید بین ۱ تا ۶۴ باشد.");
        if (options.Rows is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(options), "تعداد ردیف‌های تکرار باید بین ۱ تا ۶۴ باشد.");
        if (options.HorizontalGapKnots < 0 || options.HorizontalGapKnots > 4096)
            throw new ArgumentOutOfRangeException(nameof(options), "فاصلهٔ افقی باید بین صفر تا ۴۰۹۶ گره باشد.");
        if (options.VerticalGapKnots < 0 || options.VerticalGapKnots > 4096)
            throw new ArgumentOutOfRangeException(nameof(options), "فاصلهٔ عمودی باید بین صفر تا ۴۰۹۶ گره باشد.");
        if ((uint)options.GapPaletteIndex >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(nameof(options), "رنگ فاصله در پالت وجود ندارد.");

        var sourceCells = motif.ToArray();
        if (sourceCells.Any(index => (uint)index >= (uint)paletteCount))
            throw new ArgumentException("نقشهٔ الگو به اندیس رنگی خارج از پالت اشاره می‌کند.", nameof(motif));

        var width = checked(motif.Width * options.Columns +
                            options.HorizontalGapKnots * (options.Columns - 1));
        var height = checked(motif.Height * options.Rows +
                             options.VerticalGapKnots * (options.Rows - 1));
        var result = new KnotGrid(width, height, options.GapPaletteIndex);
        var pitchX = checked(motif.Width + options.HorizontalGapKnots);
        var pitchY = checked(motif.Height + options.VerticalGapKnots);

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var shiftedX = x - (options.StaggerAlternateRows && ((y / pitchY) & 1) == 1
                ? motif.Width / 2 : 0);
            var tileColumn = FloorDiv(shiftedX, pitchX);
            var tileRow = y / pitchY;
            var localX = PositiveMod(shiftedX, pitchX);
            var localY = y % pitchY;
            if (localX >= motif.Width || localY >= motif.Height) continue;

            if (options.MirrorAlternateColumns && (tileColumn & 1) != 0)
                localX = motif.Width - 1 - localX;
            if (options.MirrorAlternateRows && (tileRow & 1) != 0)
                localY = motif.Height - 1 - localY;

            result.SetColorIndex(x, y, sourceCells[localY * motif.Width + localX]);
        }

        return result;
    }

    private static int FloorDiv(int value, int divisor)
    {
        var quotient = value / divisor;
        var remainder = value % divisor;
        return remainder < 0 ? quotient - 1 : quotient;
    }

    private static int PositiveMod(int value, int divisor)
    {
        var remainder = value % divisor;
        return remainder < 0 ? remainder + divisor : remainder;
    }
}
