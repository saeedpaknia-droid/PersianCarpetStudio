using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetTalimEncoderTests
{
    [Fact]
    public void Encode_GroupsConsecutiveColorsIntoSymbolAndKnotCountRuns()
    {
        var document = CreateDocument([0, 0, 1, 1, 1, 0], [1, 1, 0, 0, 0, 1]);

        var result = CarpetTalimEncoder.Encode(document);

        Assert.Equal(
        [
            new CarpetTalimInstruction(1, 1, 1, 2, 0, "A"),
            new CarpetTalimInstruction(1, 1, 3, 3, 1, "B"),
            new CarpetTalimInstruction(1, 1, 6, 1, 0, "A"),
            new CarpetTalimInstruction(2, 1, 1, 2, 1, "B"),
            new CarpetTalimInstruction(2, 1, 3, 3, 0, "A"),
            new CarpetTalimInstruction(2, 1, 6, 1, 1, "B")
        ], result.Instructions);
        Assert.Contains("A = palette 0", result.Text);
        Assert.Contains("B = palette 1", result.Text);
    }

    [Fact]
    public void Encode_SplitsSameColorRunsAtConfiguredBlockSize()
    {
        var document = CreateDocument([0, 0, 0, 0, 0, 0], [0, 0, 0, 0, 0, 0]);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions { BlockSize = 2 });

        Assert.Equal(new[] { 2, 2, 2, 2, 2, 2 }, result.Instructions.Select(item => item.Length));
        Assert.All(result.Instructions, item => Assert.Equal("A", item.Symbol));
    }

    [Fact]
    public void Encode_SplitsEachRowIntoOrderedWeaverSegments()
    {
        var document = CreateDocument([0, 0, 1, 1, 0, 0], [0, 0, 1, 1, 0, 0]);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions { WeaverCount = 2 });

        Assert.Contains(result.Instructions, item => item.Row == 1 && item.Weaver == 1 && item.StartColumn == 1 && item.Length == 2);
        Assert.Contains(result.Instructions, item => item.Row == 1 && item.Weaver == 2 && item.StartColumn == 4 && item.Length == 1);
        Assert.Contains(result.Instructions, item => item.Row == 1 && item.Weaver == 2 && item.StartColumn == 5 && item.Length == 2);
        Assert.DoesNotContain(result.Instructions, item => item.Weaver > 2);
    }

    [Fact]
    public void Encode_AddsCheckpointsAtConfiguredRowIntervals()
    {
        var document = CreateDocument([0, 0, 1, 1, 0, 0], [0, 0, 1, 1, 0, 0]);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions { CheckpointEveryRows = 1 });

        Assert.Equal([1], result.CheckpointRows);
        Assert.Contains("CHECKPOINT AFTER ROW 1", result.Text);
    }

    [Fact]
    public void Encode_UsesCustomSymbolsForPaletteColors()
    {
        var document = CreateDocument([0, 1, 0, 1, 0, 1], [1, 0, 1, 0, 1, 0]);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions
        {
            ColorSymbols = new Dictionary<int, string> { [0] = "○", [1] = "△" }
        });

        Assert.Contains(result.Instructions, item => item.PaletteIndex == 0 && item.Symbol == "○");
        Assert.Contains(result.Instructions, item => item.PaletteIndex == 1 && item.Symbol == "△");
        Assert.Contains("○ = palette 0", result.Text);
    }

    [Fact]
    public void Encode_SeparatesNumericSymbolsFromKnotCounts()
    {
        var document = CreateDocument([0, 0, 0, 1, 1, 1], [1, 1, 1, 0, 0, 0]);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions
        {
            ColorSymbols = new Dictionary<int, string> { [0] = "12", [1] = "34" }
        });

        Assert.Contains("12×3", result.Text);
        Assert.Contains("34×3", result.Text);
        Assert.Throws<ArgumentException>(() => CarpetTalimEncoder.Encode(document,
            new CarpetTalimOptions
            {
                ColorSymbols = new Dictionary<int, string> { [0] = "A×", [1] = "B" }
            }));
    }

    [Fact]
    public void Encode_OffsetIsDeterministicAndPreservesEveryKnot()
    {
        var document = CreateDocument(Enumerable.Repeat(0, 40).ToArray(), Enumerable.Repeat(0, 40).ToArray());
        var options = new CarpetTalimOptions { BlockSize = 6, BlockSizeOffset = 2, RandomSeed = 1234 };

        var first = CarpetTalimEncoder.Encode(document, options);
        var second = CarpetTalimEncoder.Encode(document, options);

        Assert.Equal(first.Instructions, second.Instructions);
        Assert.All(first.Instructions, item => Assert.InRange(item.Length, 1, 8));
        Assert.Equal(80, first.Instructions.Sum(item => item.Length));
    }

    [Fact]
    public void Encode_RejectsInvalidWorkerOffsetAndDuplicateSymbols()
    {
        var document = CreateDocument([0, 1, 0, 1, 0, 1], [1, 0, 1, 0, 1, 0]);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetTalimEncoder.Encode(document, new CarpetTalimOptions { WeaverCount = 33 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetTalimEncoder.Encode(document, new CarpetTalimOptions { BlockSize = 4, BlockSizeOffset = 4 }));
        Assert.Throws<ArgumentException>(() =>
            CarpetTalimEncoder.Encode(document, new CarpetTalimOptions
            {
                ColorSymbols = new Dictionary<int, string> { [0] = "X", [1] = "X" }
            }));
    }

    [Fact]
    public void Encode_MultipleWeaversAndBlocksCoverEveryKnotExactlyOnce()
    {
        var firstRow = new[] { 0, 1, 1, 0, 0, 1, 0 };
        var secondRow = new[] { 1, 1, 0, 0, 1, 0, 1 };
        var document = CreateDocument(firstRow, secondRow);

        var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions
        {
            WeaverCount = 3,
            BlockSize = 2
        });

        var expectedRows = new[] { firstRow, secondRow };
        var coverage = new int[2, 7];
        foreach (var instruction in result.Instructions)
        {
            var row = instruction.Row - 1;
            Assert.InRange(row, 0, 1);
            Assert.InRange(instruction.Weaver, 1, 3);
            Assert.InRange(instruction.StartColumn, 1, 7);
            Assert.InRange(instruction.Length, 1, 2);
            for (var offset = 0; offset < instruction.Length; offset++)
            {
                var column = instruction.StartColumn - 1 + offset;
                Assert.InRange(column, 0, 6);
                coverage[row, column]++;
                Assert.Equal(expectedRows[row][column], instruction.PaletteIndex);
            }
        }

        for (var row = 0; row < 2; row++)
        for (var column = 0; column < 7; column++)
            Assert.Equal(1, coverage[row, column]);

        Assert.Equal(14, result.Instructions.Sum(instruction => instruction.Length));
    }

    [Fact]
    public void Encode_OddAndNarrowWidthsCoverEveryKnotForEverySupportedWeaverCount()
    {
        for (var width = 1; width <= 35; width++)
        for (var weavers = 1; weavers <= 32; weavers++)
        {
            var palette = new CarpetPalette(
            [
                new PaletteColor(180, 20, 20),
                new PaletteColor(20, 40, 180),
                new PaletteColor(20, 160, 40)
            ]);
            var grid = new KnotGrid(width, 3);
            for (var y = 0; y < grid.Height; y++)
            for (var x = 0; x < grid.Width; x++)
                grid.SetColorIndex(x, y, (x * 7 + y * 5 + width) % palette.Count);
            var document = new CarpetDocument("Weaver edge cases", grid, palette, new CarpetDensity(35, 35));

            var result = CarpetTalimEncoder.Encode(document, new CarpetTalimOptions
            {
                WeaverCount = weavers,
                BlockSize = 3
            });
            var coverage = new int[grid.Height, grid.Width];

            foreach (var instruction in result.Instructions)
            {
                Assert.InRange(instruction.Row, 1, grid.Height);
                Assert.InRange(instruction.Weaver, 1, weavers);
                Assert.InRange(instruction.StartColumn, 1, grid.Width);
                Assert.InRange(instruction.Length, 1, 3);
                for (var offset = 0; offset < instruction.Length; offset++)
                {
                    var x = instruction.StartColumn - 1 + offset;
                    var y = instruction.Row - 1;
                    Assert.InRange(x, 0, grid.Width - 1);
                    coverage[y, x]++;
                    Assert.Equal(grid.GetColorIndex(x, y), instruction.PaletteIndex);
                }
            }

            for (var y = 0; y < grid.Height; y++)
            for (var x = 0; x < grid.Width; x++)
                Assert.Equal(1, coverage[y, x]);
        }
    }

    private static CarpetDocument CreateDocument(int[] firstRow, int[] secondRow)
    {
        if (firstRow.Length != secondRow.Length)
            throw new ArgumentException("Test rows must have equal width.");
        var palette = new CarpetPalette(
        [
            new PaletteColor(180, 20, 20),
            new PaletteColor(20, 40, 180)
        ]);
        var grid = new KnotGrid(firstRow.Length, 2);
        for (var x = 0; x < firstRow.Length; x++)
        {
            grid.SetColorIndex(x, 0, firstRow[x]);
            grid.SetColorIndex(x, 1, secondRow[x]);
        }
        return new CarpetDocument("Talim test", grid, palette, new CarpetDensity(35, 35));
    }
}
