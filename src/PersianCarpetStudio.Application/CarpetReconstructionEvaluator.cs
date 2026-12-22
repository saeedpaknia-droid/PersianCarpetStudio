using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Application;

/// <summary>Per-palette-class reconstruction quality metrics.</summary>
public sealed record CarpetColorReconstructionMetric(
    int PaletteIndex,
    long TruePositive,
    long FalsePositive,
    long FalseNegative,
    double IntersectionOverUnion,
    double Recall);

/// <summary>Exact-knot and per-color quality metrics against a human-approved target map.</summary>
public sealed record CarpetReconstructionEvaluationReport(
    int Width,
    int Height,
    long KnotCount,
    long ExactMatches,
    double ExactAccuracy,
    double MeanIntersectionOverUnion,
    IReadOnlyList<CarpetColorReconstructionMetric> PerColor);

/// <summary>
/// Evaluates a reconstructed discrete knot map against a reference target. The maps must have
/// identical dimensions and identical ordered RGBA palettes; no approximate RGB matching is used.
/// </summary>
public static class CarpetReconstructionEvaluator
{
    public static CarpetReconstructionEvaluationReport Evaluate(
        CarpetDocument expected,
        CarpetDocument actual)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(actual);

        if (expected.Grid.Width != actual.Grid.Width ||
            expected.Grid.Height != actual.Grid.Height)
            throw new ArgumentException("Expected and reconstructed maps must have identical knot dimensions.");
        if (!expected.Palette.ToArray().SequenceEqual(actual.Palette.ToArray()))
            throw new ArgumentException("Expected and reconstructed maps must have identical ordered RGBA palettes.");

        var paletteSize = expected.Palette.Count;
        var truePositive = new long[paletteSize];
        var falsePositive = new long[paletteSize];
        var falseNegative = new long[paletteSize];
        long exactMatches = 0;

        for (var y = 0; y < expected.Grid.Height; y++)
        for (var x = 0; x < expected.Grid.Width; x++)
        {
            var expectedIndex = expected.Grid.GetColorIndex(x, y);
            var actualIndex = actual.Grid.GetColorIndex(x, y);
            if ((uint)expectedIndex >= (uint)paletteSize || (uint)actualIndex >= (uint)paletteSize)
                throw new InvalidDataException("A map contains a knot index outside its palette.");

            if (expectedIndex == actualIndex)
            {
                exactMatches++;
                truePositive[expectedIndex]++;
            }
            else
            {
                falseNegative[expectedIndex]++;
                falsePositive[actualIndex]++;
            }
        }

        var metrics = new List<CarpetColorReconstructionMetric>();
        double iouTotal = 0;
        for (var index = 0; index < paletteSize; index++)
        {
            var union = truePositive[index] + falsePositive[index] + falseNegative[index];
            if (union == 0)
                continue;

            var iou = (double)truePositive[index] / union;
            var recallDenominator = truePositive[index] + falseNegative[index];
            var recall = recallDenominator == 0
                ? 0
                : (double)truePositive[index] / recallDenominator;
            metrics.Add(new CarpetColorReconstructionMetric(
                index, truePositive[index], falsePositive[index], falseNegative[index], iou, recall));
            iouTotal += iou;
        }

        var knotCount = checked((long)expected.Grid.Width * expected.Grid.Height);
        return new CarpetReconstructionEvaluationReport(
            expected.Grid.Width,
            expected.Grid.Height,
            knotCount,
            exactMatches,
            (double)exactMatches / knotCount,
            metrics.Count == 0 ? 1 : iouTotal / metrics.Count,
            metrics.AsReadOnly());
    }
}
