namespace PersianCarpetStudio.Core;

/// <summary>Converts a source image grid into a knot map with a bounded yarn palette.</summary>
public static class CarpetMapConverter
{
    private sealed record Sample(int OriginalIndex, PaletteColor Color, long Count);

    public static CarpetDocument Convert(CarpetDocument source, int width, int height, int maximumColors = 32)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (width <= 0 || height <= 0 || (long)width * height > 40_000_000)
            throw new ArgumentOutOfRangeException(nameof(width), "Output dimensions must be positive and no larger than 40 million knots.");
        if (maximumColors is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(maximumColors), $"Maximum weaving palette colors must be between 1 and {CarpetPalette.MaximumWeavingColorCount}.");

        var resized = CarpetResizer.ResizeNearestNeighbor(source, width, height);
        var counts = new long[source.Palette.Count];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            counts[resized.Grid.GetColorIndex(x, y)]++;

        var samples = Enumerable.Range(0, counts.Length)
            .Where(index => counts[index] > 0)
            .Select(index => new Sample(index, source.Palette[index], counts[index]))
            .ToArray();

        int[] indexMap;
        PaletteColor[] outputColors;
        var reduced = samples.Length > maximumColors;
        if (!reduced)
        {
            outputColors = samples.Select(sample => sample.Color).ToArray();
            indexMap = new int[source.Palette.Count];
            Array.Fill(indexMap, -1);
            for (var i = 0; i < samples.Length; i++)
                indexMap[samples[i].OriginalIndex] = i;
        }
        else
        {
            outputColors = BuildMedianCutPalette(samples, maximumColors);
            indexMap = new int[source.Palette.Count];
            Array.Fill(indexMap, -1);
            foreach (var sample in samples)
                indexMap[sample.OriginalIndex] = FindNearest(sample.Color, outputColors);
        }

        var outputGrid = new KnotGrid(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var oldIndex = resized.Grid.GetColorIndex(x, y);
            outputGrid.SetColorIndex(x, y, indexMap[oldIndex]);
        }

        // Per-color yarn profiles remain valid when no colors are merged. When quantization
        // merges distinct source colors, the user must recalibrate the consolidated palette.
        IReadOnlyDictionary<int, YarnMaterialProfile>? profiles = null;
        if (!reduced)
        {
            var remappedProfiles = new Dictionary<int, YarnMaterialProfile>();
            foreach (var pair in source.YarnProfiles)
            {
                if ((uint)pair.Key >= (uint)indexMap.Length) continue;
                var mappedIndex = indexMap[pair.Key];
                if (mappedIndex >= 0) remappedProfiles[mappedIndex] = pair.Value;
            }
            profiles = remappedProfiles;
        }
        if (source.YarnStockMovements.Count > 0 && reduced)
            throw new InvalidOperationException(
                "Color reduction would merge distinct yarn stock histories. Save a separate copy or resolve the yarn ledger before reducing the palette.");

        if (source.YarnStockMovements.Any(movement =>
                movement.PaletteIndex >= indexMap.Length || indexMap[movement.PaletteIndex] < 0))
            throw new InvalidOperationException(
                "Image conversion would remove a palette color that has yarn stock history. Keep that color or resolve its ledger first.");

        var movements = source.YarnStockMovements
            .Select(movement => movement with { PaletteIndex = indexMap[movement.PaletteIndex] })
            .ToArray();
        return new CarpetDocument(source.Name, outputGrid, new CarpetPalette(outputColors),
            source.Density, resized.Regions, profiles, movements);
    }

    private static PaletteColor[] BuildMedianCutPalette(Sample[] samples, int maximumColors)
    {
        var boxes = new List<List<Sample>> { samples.ToList() };
        while (boxes.Count < maximumColors)
        {
            var candidate = boxes
                .Select((box, index) => (Box: box, Index: index, Range: LargestRange(box), Weight: box.Sum(item => item.Count)))
                .Where(item => item.Box.Count > 1 && item.Range > 0)
                .OrderByDescending(item => (long)item.Range * Math.Min(item.Weight, 1_000_000_000L))
                .FirstOrDefault();
            if (candidate.Box is null) break;

            var channel = WidestChannel(candidate.Box);
            var ordered = candidate.Box.OrderBy(item => Channel(item.Color, channel)).ToArray();
            var total = ordered.Sum(item => item.Count);
            long accumulated = 0;
            var split = 1;
            for (var i = 0; i < ordered.Length - 1; i++)
            {
                accumulated += ordered[i].Count;
                split = i + 1;
                if (accumulated * 2 >= total) break;
            }

            boxes.RemoveAt(candidate.Index);
            boxes.Add(ordered.Take(split).ToList());
            boxes.Add(ordered.Skip(split).ToList());
        }

        return boxes.Select(Average).ToArray();
    }

    private static int LargestRange(List<Sample> samples)
    {
        var ranges = Enumerable.Range(0, 4).Select(channel =>
        {
            var values = samples.Select(item => Channel(item.Color, channel));
            return values.Max() - values.Min();
        });
        return ranges.Max();
    }

    private static int WidestChannel(List<Sample> samples)
    {
        return Enumerable.Range(0, 4)
            .OrderByDescending(channel =>
            {
                var values = samples.Select(item => Channel(item.Color, channel));
                return values.Max() - values.Min();
            }).First();
    }

    private static int Channel(PaletteColor color, int channel) => channel switch
    {
        0 => color.Red,
        1 => color.Green,
        2 => color.Blue,
        _ => color.Alpha
    };

    private static PaletteColor Average(List<Sample> samples)
    {
        var total = samples.Sum(item => item.Count);
        byte Mean(Func<PaletteColor, byte> selector) =>
            (byte)Math.Clamp((long)Math.Round(samples.Sum(item => selector(item.Color) * (double)item.Count) / total), 0, 255);
        return new PaletteColor(Mean(color => color.Red), Mean(color => color.Green),
            Mean(color => color.Blue), Mean(color => color.Alpha));
    }

    private static int FindNearest(PaletteColor color, PaletteColor[] palette)
    {
        var bestIndex = 0;
        long bestDistance = long.MaxValue;
        for (var i = 0; i < palette.Length; i++)
        {
            var candidate = palette[i];
            var red = color.Red - candidate.Red;
            var green = color.Green - candidate.Green;
            var blue = color.Blue - candidate.Blue;
            var alpha = color.Alpha - candidate.Alpha;
            var distance = (long)red * red * 3 + (long)green * green * 4 +
                           (long)blue * blue * 2 + (long)alpha * alpha * 2;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }
        return bestIndex;
    }
}
