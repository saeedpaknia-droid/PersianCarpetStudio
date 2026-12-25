namespace PersianCarpetStudio.Core;

public sealed record CarpetPaletteTransferResult(
    CarpetDocument Document,
    IReadOnlyDictionary<int, int> OldToNewPaletteIndex,
    double AverageDeltaE76,
    double MaximumDeltaE76);

/// <summary>
/// Transfers a carpet document onto an imported palette using a global minimum-cost
/// one-to-one assignment in CIE Lab (Delta E 1976). A one-to-one mapping prevents yarn
/// material profiles and stock histories from being silently merged.
/// </summary>
public static class CarpetPaletteTransfer
{
    private readonly record struct Lab(double L, double A, double B);

    public static CarpetPaletteTransferResult Apply(
        CarpetDocument source,
        CarpetPalette targetPalette,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(targetPalette);
        if (targetPalette.Count > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(targetPalette),
                $"The target palette cannot exceed {CarpetPalette.MaximumWeavingColorCount} weaving colors.");
        if (targetPalette.Count < source.Palette.Count)
            throw new ArgumentException(
                $"The target palette has {targetPalette.Count} colors, but the document uses {source.Palette.Count}. " +
                "A one-to-one transfer requires at least as many target colors as source colors.",
                nameof(targetPalette));

        var sourceCount = source.Palette.Count;
        var targetCount = targetPalette.Count;
        var sourceLab = source.Palette.ToArray().Select(ToLab).ToArray();
        var targetLab = targetPalette.ToArray().Select(ToLab).ToArray();
        var costs = new double[sourceCount, targetCount];

        for (var sourceIndex = 0; sourceIndex < sourceCount; sourceIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var targetIndex = 0; targetIndex < targetCount; targetIndex++)
                costs[sourceIndex, targetIndex] = Distance(sourceLab[sourceIndex], targetLab[targetIndex]);
        }

        var assignment = Hungarian(costs, cancellationToken);
        var remap = assignment.Select((targetIndex, sourceIndex) => (sourceIndex, targetIndex))
            .ToDictionary(item => item.sourceIndex, item => item.targetIndex);

        var distances = Enumerable.Range(0, sourceCount)
            .Select(index => costs[index, assignment[index]])
            .ToArray();

        var grid = new KnotGrid(source.Grid.Width, source.Grid.Height);
        for (var y = 0; y < source.Grid.Height; y++)
        for (var x = 0; x < source.Grid.Width; x++)
        {
            if (((y * source.Grid.Width + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var oldIndex = source.Grid.GetColorIndex(x, y);
            grid.SetColorIndex(x, y, remap[oldIndex]);
        }

        var profiles = source.YarnProfiles.ToDictionary(
            pair => remap[pair.Key],
            pair => pair.Value);
        var movements = source.YarnStockMovements
            .Select(movement => movement with { PaletteIndex = remap[movement.PaletteIndex] })
            .ToArray();

        var document = new CarpetDocument(source.Name, grid, targetPalette, source.Density,
            source.Regions, profiles, movements);
        var readOnlyMap = new System.Collections.ObjectModel.ReadOnlyDictionary<int, int>(remap);
        cancellationToken.ThrowIfCancellationRequested();

        return new CarpetPaletteTransferResult(
            document,
            readOnlyMap,
            distances.Average(),
            distances.Max());
    }

    private static int[] Hungarian(double[,] costs, CancellationToken cancellationToken)
    {
        var rowCount = costs.GetLength(0);
        var columnCount = costs.GetLength(1);
        if (rowCount == 0 || columnCount < rowCount)
            throw new ArgumentException("Hungarian assignment requires a non-empty matrix with columns >= rows.");

        var u = new double[rowCount + 1];
        var v = new double[columnCount + 1];
        var p = new int[columnCount + 1];
        var way = new int[columnCount + 1];

        for (var row = 1; row <= rowCount; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            p[0] = row;
            var column0 = 0;
            var minimum = Enumerable.Repeat(double.PositiveInfinity, columnCount + 1).ToArray();
            var used = new bool[columnCount + 1];

            do
            {
                used[column0] = true;
                var row0 = p[column0];
                var delta = double.PositiveInfinity;
                var column1 = 0;

                for (var column = 1; column <= columnCount; column++)
                {
                    if (used[column]) continue;
                    var reducedCost = costs[row0 - 1, column - 1] - u[row0] - v[column];
                    if (reducedCost < minimum[column])
                    {
                        minimum[column] = reducedCost;
                        way[column] = column0;
                    }
                    if (minimum[column] < delta)
                    {
                        delta = minimum[column];
                        column1 = column;
                    }
                }

                if (!double.IsFinite(delta))
                    throw new InvalidOperationException("The palette assignment matrix has no finite solution.");

                for (var column = 0; column <= columnCount; column++)
                {
                    if (used[column])
                    {
                        u[p[column]] += delta;
                        v[column] -= delta;
                    }
                    else
                    {
                        minimum[column] -= delta;
                    }
                }

                column0 = column1;
            }
            while (p[column0] != 0);

            do
            {
                var column1 = way[column0];
                p[column0] = p[column1];
                column0 = column1;
            }
            while (column0 != 0);
        }

        var assignment = Enumerable.Repeat(-1, rowCount).ToArray();
        for (var column = 1; column <= columnCount; column++)
            if (p[column] != 0)
                assignment[p[column] - 1] = column - 1;
        if (assignment.Any(index => index < 0))
            throw new InvalidOperationException("The palette assignment did not map every source color.");

        return assignment;
    }

    private static Lab ToLab(PaletteColor color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var red = Linearize(color.Red);
        var green = Linearize(color.Green);
        var blue = Linearize(color.Blue);
        var x = (red * 0.4124564 + green * 0.3575761 + blue * 0.1804375) / 0.95047;
        var y = red * 0.2126729 + green * 0.7151522 + blue * 0.0721750;
        var z = (red * 0.0193339 + green * 0.1191920 + blue * 0.9503041) / 1.08883;
        var fx = Pivot(x);
        var fy = Pivot(y);
        var fz = Pivot(z);
        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double Pivot(double value)
    {
        const double delta = 6d / 29;
        return value > delta * delta * delta
            ? Math.Cbrt(value)
            : value / (3 * delta * delta) + 4d / 29;
    }

    private static double Distance(Lab first, Lab second)
    {
        var dl = first.L - second.L;
        var da = first.A - second.A;
        var db = first.B - second.B;
        return Math.Sqrt(dl * dl + da * da + db * db);
    }
}
