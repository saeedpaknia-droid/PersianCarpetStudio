namespace PersianCarpetStudio.Core;

public sealed record CarpetEdgeDetectionResult(KnotGrid Grid, int EdgeKnotCount);

/// <summary>
/// Detects boundaries between indexed palette colors using CIE76 Delta E.
/// Produces a two-color indexed mask and never modifies the source document.
/// </summary>
public static class CarpetEdgeDetector
{
    private static readonly (int X, int Y)[] FourNeighbors =
        [(0, -1), (-1, 0), (1, 0), (0, 1)];

    private static readonly (int X, int Y)[] EightNeighbors =
        [(-1, -1), (0, -1), (1, -1), (-1, 0), (1, 0), (-1, 1), (0, 1), (1, 1)];

    public static CarpetEdgeDetectionResult Detect(
        CarpetDocument document,
        double minimumDeltaE,
        int edgePaletteIndex,
        int backgroundPaletteIndex,
        bool includeDiagonals = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!double.IsFinite(minimumDeltaE) || minimumDeltaE is <= 0 or > 200)
            throw new ArgumentOutOfRangeException(nameof(minimumDeltaE));
        if ((uint)edgePaletteIndex >= (uint)document.Palette.Count)
            throw new ArgumentOutOfRangeException(nameof(edgePaletteIndex));
        if ((uint)backgroundPaletteIndex >= (uint)document.Palette.Count)
            throw new ArgumentOutOfRangeException(nameof(backgroundPaletteIndex));
        if (edgePaletteIndex == backgroundPaletteIndex)
            throw new ArgumentException("Edge and background palette indices must be different.");

        var grid = document.Grid;
        var paletteLabs = new Lab[document.Palette.Count];
        for (var i = 0; i < paletteLabs.Length; i++)
            paletteLabs[i] = ToLab(document.Palette[i]);

        // Validate every source index before indexing the cached palette array.
        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            if (((y * grid.Width + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            if ((uint)grid.GetColorIndex(x, y) >= (uint)paletteLabs.Length)
                throw new ArgumentException("نقشه به اندیس رنگی خارج از پالت اشاره می‌کند.", nameof(document));
        }

        var output = new KnotGrid(grid.Width, grid.Height, backgroundPaletteIndex);
        var edgeCount = 0;
        var neighbors = includeDiagonals ? EightNeighbors : FourNeighbors;

        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            if (((y * grid.Width + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var currentIndex = grid.GetColorIndex(x, y);
            var currentLab = paletteLabs[currentIndex];
            var isEdge = false;
            foreach (var (dx, dy) in neighbors)
            {
                var nx = x + dx;
                var ny = y + dy;
                if ((uint)nx >= (uint)grid.Width || (uint)ny >= (uint)grid.Height)
                    continue;

                var adjacentIndex = grid.GetColorIndex(nx, ny);
                if (DeltaE(currentLab, paletteLabs[adjacentIndex]) >= minimumDeltaE)
                {
                    isEdge = true;
                    break;
                }
            }

            if (!isEdge) continue;
            output.SetColorIndex(x, y, edgePaletteIndex);
            edgeCount++;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetEdgeDetectionResult(output, edgeCount);
    }

    private readonly record struct Lab(double L, double A, double B);

    private static Lab ToLab(PaletteColor color)
    {
        static double Linear(byte value)
        {
            var channel = value / 255d;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }

        var r = Linear(color.Red);
        var g = Linear(color.Green);
        var b = Linear(color.Blue);
        var x = (r * 0.4124564 + g * 0.3575761 + b * 0.1804375) / 0.95047;
        var y = r * 0.2126729 + g * 0.7151522 + b * 0.0721750;
        var z = (r * 0.0193339 + g * 0.1191920 + b * 0.9503041) / 1.08883;
        static double F(double value) => value > 0.008856451679
            ? Math.Cbrt(value)
            : 7.787037037 * value + 16d / 116d;
        var fx = F(x);
        var fy = F(y);
        var fz = F(z);
        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double DeltaE(Lab first, Lab second)
    {
        var dl = first.L - second.L;
        var da = first.A - second.A;
        var db = first.B - second.B;
        return Math.Sqrt(dl * dl + da * da + db * db);
    }
}
