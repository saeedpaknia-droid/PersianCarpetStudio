using System.Globalization;
using System.Text;

namespace PersianCarpetStudio.Core;

public sealed record CarpetTalimOptions
{
    public int WeaverCount { get; init; } = 1;
    /// <summary>Maximum knots represented by one same-color code; zero disables block splitting.</summary>
    public int BlockSize { get; init; } = 0;
    /// <summary>Deterministic random variation around BlockSize, in knots.</summary>
    public int BlockSizeOffset { get; init; } = 0;
    /// <summary>Insert a checkpoint after this many carpet rows; zero disables checkpoints.</summary>
    public int CheckpointEveryRows { get; init; } = 0;
    public int RandomSeed { get; init; } = 1;
    /// <summary>Optional per-palette-index custom Talam symbols. Missing used indices receive default A..Z, AA.. codes.</summary>
    public IReadOnlyDictionary<int, string>? ColorSymbols { get; init; }
}

public sealed record CarpetTalimInstruction(
    int Row,
    int Weaver,
    int StartColumn,
    int Length,
    int PaletteIndex,
    string Symbol);

public sealed record CarpetTalimColorKey(
    int PaletteIndex,
    string Symbol,
    PaletteColor Color,
    long KnotCount);

public sealed record CarpetTalimResult(
    string Text,
    IReadOnlyList<CarpetTalimInstruction> Instructions,
    IReadOnlyList<CarpetTalimColorKey> ColorKey,
    IReadOnlyList<int> CheckpointRows);

/// <summary>
/// Creates a configurable, clean-room Talim-style weave instruction sheet.
/// It does not claim to reproduce a vendor's proprietary symbol codebook.
/// </summary>
public static class CarpetTalimEncoder
{
    private const long MaximumInstructions = 10_000_000;

    public static CarpetTalimResult Encode(CarpetDocument document, CarpetTalimOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new CarpetTalimOptions();

        if (options.WeaverCount is < 1 or > 32)
            throw new ArgumentOutOfRangeException(nameof(options.WeaverCount), "Weaver count must be between 1 and 32.");
        if (options.BlockSize is < 0 or > 10_000)
            throw new ArgumentOutOfRangeException(nameof(options.BlockSize), "Block size must be zero or between 1 and 10,000.");
        if (options.BlockSizeOffset is < 0 or > 1_000)
            throw new ArgumentOutOfRangeException(nameof(options.BlockSizeOffset));
        if (options.BlockSize == 0 && options.BlockSizeOffset != 0)
            throw new ArgumentException("Block-size offset requires a non-zero block size.", nameof(options.BlockSizeOffset));
        if (options.BlockSize > 0 && options.BlockSizeOffset >= options.BlockSize)
            throw new ArgumentOutOfRangeException(nameof(options.BlockSizeOffset), "Offset must be smaller than the block size.");
        if (options.CheckpointEveryRows is < 0 or > 10_000)
            throw new ArgumentOutOfRangeException(nameof(options.CheckpointEveryRows));

        var totalKnots = checked((long)document.Grid.Width * document.Grid.Height);
        if (totalKnots > MaximumInstructions)
            throw new InvalidOperationException($"Talim output is limited to {MaximumInstructions:N0} knots to keep text generation bounded.");

        var counts = new long[document.Palette.Count];
        var used = new bool[document.Palette.Count];
        for (var y = 0; y < document.Grid.Height; y++)
        for (var x = 0; x < document.Grid.Width; x++)
        {
            var index = document.Grid.GetColorIndex(x, y);
            if ((uint)index >= (uint)document.Palette.Count)
                throw new InvalidOperationException($"Knot ({x}, {y}) references invalid palette index {index}.");
            counts[index] = checked(counts[index] + 1);
            used[index] = true;
        }

        var symbols = new string[document.Palette.Count];
        for (var index = 0; index < symbols.Length; index++)
        {
            if (!used[index]) continue;
            var symbol = options.ColorSymbols is not null && options.ColorSymbols.TryGetValue(index, out var custom)
                ? custom
                : DefaultSymbol(index);
            if (string.IsNullOrWhiteSpace(symbol) || symbol.Length > 8 ||
                symbol.Any(char.IsWhiteSpace) || symbol.Contains('|') || symbol.Contains('×') ||
                symbol.Contains('\r') || symbol.Contains('\n'))
                throw new ArgumentException($"Symbol for palette index {index} must be 1–8 visible characters without spaces or separators.", nameof(options));
            symbols[index] = symbol;
        }

        var duplicate = Enumerable.Range(0, symbols.Length)
            .Where(index => used[index])
            .GroupBy(index => symbols[index], StringComparer.Ordinal)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Talim symbol '{duplicate.Key}' is assigned to more than one used color.", nameof(options));

        var instructions = new List<CarpetTalimInstruction>();
        var checkpoints = new List<int>();
        for (var row = 0; row < document.Grid.Height; row++)
        {
            for (var weaver = 0; weaver < options.WeaverCount; weaver++)
            {
                var start = (int)((long)document.Grid.Width * weaver / options.WeaverCount);
                var end = (int)((long)document.Grid.Width * (weaver + 1) / options.WeaverCount);
                if (start >= end) continue;

                var column = start;
                while (column < end)
                {
                    var paletteIndex = document.Grid.GetColorIndex(column, row);
                    var runEnd = column + 1;
                    while (runEnd < end && document.Grid.GetColorIndex(runEnd, row) == paletteIndex)
                        runEnd++;

                    var remaining = runEnd - column;
                    var currentColumn = column;
                    var random = CreateRandomState(options.RandomSeed, row, weaver, column);
                    while (remaining > 0)
                    {
                        var blockLimit = GetNextBlockLimit(options, ref random);
                        var length = blockLimit == 0 ? remaining : Math.Min(remaining, blockLimit);
                        instructions.Add(new CarpetTalimInstruction(
                            row + 1, weaver + 1, currentColumn + 1, length, paletteIndex, symbols[paletteIndex]));
                        if (instructions.Count > MaximumInstructions)
                            throw new InvalidOperationException("Talim output exceeded its instruction safety limit.");
                        currentColumn += length;
                        remaining -= length;
                    }
                    column = runEnd;
                }
            }

            var completedRows = row + 1;
            if (options.CheckpointEveryRows > 0 && completedRows % options.CheckpointEveryRows == 0 &&
                completedRows < document.Grid.Height)
                checkpoints.Add(completedRows);
        }

        var colorKey = Enumerable.Range(0, counts.Length)
            .Where(index => counts[index] > 0)
            .Select(index => new CarpetTalimColorKey(index, symbols[index], document.Palette[index], counts[index]))
            .ToArray();

        var text = BuildText(document, options, instructions, colorKey, checkpoints);
        return new CarpetTalimResult(
            text,
            Array.AsReadOnly(instructions.ToArray()),
            Array.AsReadOnly(colorKey),
            Array.AsReadOnly(checkpoints.ToArray()));
    }

    private static string BuildText(
        CarpetDocument document,
        CarpetTalimOptions options,
        IReadOnlyList<CarpetTalimInstruction> instructions,
        IReadOnlyList<CarpetTalimColorKey> colorKey,
        IReadOnlyList<int> checkpoints)
    {
        var builder = new StringBuilder();
        builder.AppendLine("TALIM / TALLAM - carpet weaving instructions");
        builder.AppendLine($"Design: {document.Name}");
        builder.AppendLine($"Grid: {document.Grid.Width} columns x {document.Grid.Height} rows");
        builder.AppendLine($"Weavers: {options.WeaverCount}");
        builder.AppendLine($"Block size: {(options.BlockSize == 0 ? "unlimited" : options.BlockSize.ToString(CultureInfo.InvariantCulture))}");
        builder.AppendLine($"Block offset: {options.BlockSizeOffset}");
        builder.AppendLine($"Checkpoint interval: {(options.CheckpointEveryRows == 0 ? "off" : options.CheckpointEveryRows.ToString(CultureInfo.InvariantCulture))}");
        builder.AppendLine();
        builder.AppendLine("COLOR KEY");
        foreach (var entry in colorKey)
            builder.AppendLine($"{entry.Symbol} = palette {entry.PaletteIndex} | #{entry.Color.Red:X2}{entry.Color.Green:X2}{entry.Color.Blue:X2} | {entry.KnotCount} knots");
        builder.AppendLine();
        builder.AppendLine("ROW INSTRUCTIONS");

        var checkpointSet = checkpoints.ToHashSet();
        var cursor = 0;
        for (var row = 1; row <= document.Grid.Height; row++)
        {
            builder.AppendLine($"ROW {row}");
            while (cursor < instructions.Count && instructions[cursor].Row == row)
            {
                var first = instructions[cursor];
                builder.Append($"  W{first.Weaver} [{first.StartColumn}");
                var lastColumn = first.StartColumn + first.Length - 1;
                var next = cursor + 1;
                while (next < instructions.Count && instructions[next].Row == row &&
                       instructions[next].Weaver == first.Weaver &&
                       instructions[next].StartColumn == lastColumn + 1)
                {
                    lastColumn = instructions[next].StartColumn + instructions[next].Length - 1;
                    next++;
                }
                builder.Append($"-{lastColumn}]: ");
                for (var index = cursor; index < next; index++)
                {
                    if (index > cursor) builder.Append(' ');
                    var item = instructions[index];
                    builder.Append(item.Symbol).Append('×').Append(item.Length);
                }
                builder.AppendLine();
                cursor = next;
            }

            if (checkpointSet.Contains(row))
            {
                builder.AppendLine($"========== CHECKPOINT AFTER ROW {row} ==========");
                builder.AppendLine();
            }
        }

        return builder.ToString();
    }

    private static int GetNextBlockLimit(CarpetTalimOptions options, ref uint state)
    {
        if (options.BlockSize == 0) return 0;
        if (options.BlockSizeOffset == 0) return options.BlockSize;

        var variationRange = checked(options.BlockSizeOffset * 2 + 1);
        var variation = (int)(NextRandom(ref state) % (uint)variationRange) - options.BlockSizeOffset;
        return Math.Max(1, options.BlockSize + variation);
    }

    private static uint CreateRandomState(int seed, int row, int weaver, int column)
    {
        var value = unchecked((uint)seed);
        value ^= unchecked((uint)(row + 1) * 0x9E3779B9u);
        value ^= unchecked((uint)(weaver + 1) * 0x85EBCA6Bu);
        value ^= unchecked((uint)(column + 1) * 0xC2B2AE35u);
        return value == 0 ? 0xA341316Cu : value;
    }

    private static uint NextRandom(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return state;
    }

    private static string DefaultSymbol(int paletteIndex)
    {
        var value = paletteIndex + 1;
        var builder = new StringBuilder();
        while (value > 0)
        {
            value--;
            builder.Insert(0, (char)('A' + value % 26));
            value /= 26;
        }
        return builder.ToString();
    }
}
