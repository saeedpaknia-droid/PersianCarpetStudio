namespace PersianCarpetStudio.Core;

public sealed record CarpetPatternFilterRule(
    int Width,
    int Height,
    IReadOnlyList<int?> Pattern,
    int ReplacementPaletteIndex);

public sealed record CarpetPatternFilterResult(
    KnotGrid Grid,
    int ChangedKnotCount,
    IReadOnlyList<int> RuleMatchCounts);

/// <summary>
/// Applies ordered, user-defined indexed-neighborhood templates. Null template cells are
/// wildcards; matching always reads the original grid so replacements never cascade.
/// </summary>
public static class CarpetPatternFilter
{
    public static CarpetPatternFilterResult Apply(
        KnotGrid source,
        int paletteCount,
        IReadOnlyList<CarpetPatternFilterRule> rules,
        bool allowPartialWindows = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(rules);
        if (paletteCount is < 1 or > 256)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
        if (rules.Count is < 1 or > 128)
            throw new ArgumentOutOfRangeException(nameof(rules), "Between 1 and 128 pattern rules are required.");

        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var color = source.GetColorIndex(x, y);
            if ((uint)color >= (uint)paletteCount)
                throw new ArgumentException("The knot grid contains a color outside the supplied palette.", nameof(source));
        }

        foreach (var (rule, index) in rules.Select((value, index) => (value, index)))
        {
            if (rule is null) throw new ArgumentException($"Pattern rule {index} is null.", nameof(rules));
            if (rule.Width is < 1 or > 15 || rule.Height is < 1 or > 15 ||
                (rule.Width & 1) == 0 || (rule.Height & 1) == 0)
                throw new ArgumentOutOfRangeException(nameof(rules),
                    $"Pattern rule {index} must have odd dimensions between 1 and 15.");
            if (rule.Pattern is null || rule.Pattern.Count != checked(rule.Width * rule.Height))
                throw new ArgumentException($"Pattern rule {index} has an invalid cell count.", nameof(rules));
            if (rule.Pattern[(rule.Height / 2) * rule.Width + rule.Width / 2] is null)
                throw new ArgumentException($"Pattern rule {index} must specify its center palette index.", nameof(rules));
            if (rule.Pattern.Any(value => value.HasValue && (uint)value.Value >= (uint)paletteCount))
                throw new ArgumentOutOfRangeException(nameof(rules),
                    $"Pattern rule {index} contains a palette index outside the active palette.");
            if ((uint)rule.ReplacementPaletteIndex >= (uint)paletteCount)
                throw new ArgumentOutOfRangeException(nameof(rules),
                    $"Pattern rule {index} has an invalid replacement palette index.");
        }

        const long maximumPatternComparisons = 100_000_000;
        var comparisonsPerKnot = rules.Sum(rule => (long)rule.Pattern.Count(value => value.HasValue));
        var knotCount = (long)source.Width * source.Height;
        if (comparisonsPerKnot > 0 && knotCount > maximumPatternComparisons / comparisonsPerKnot)
            throw new InvalidOperationException(
                "The requested pattern set is too expensive for this map size. Use fewer or smaller patterns.");

        var output = Clone(source);
        var matchCounts = new int[rules.Count];
        var changed = 0;
        var width = source.Width;
        var height = source.Height;

        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            if (((y * width + x) & 0x3FFF) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            for (var ruleIndex = 0; ruleIndex < rules.Count; ruleIndex++)
            {
                var rule = rules[ruleIndex];
                var centerIndex = (rule.Height / 2) * rule.Width + rule.Width / 2;
                if (source.GetColorIndex(x, y) != rule.Pattern[centerIndex]) continue;
                if (!Matches(source, x, y, rule, allowPartialWindows)) continue;

                matchCounts[ruleIndex]++;
                if (source.GetColorIndex(x, y) != rule.ReplacementPaletteIndex)
                {
                    output.SetColorIndex(x, y, rule.ReplacementPaletteIndex);
                    changed++;
                }
                break;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new CarpetPatternFilterResult(output, changed, Array.AsReadOnly(matchCounts));
    }

    private static bool Matches(
        KnotGrid source,
        int centerX,
        int centerY,
        CarpetPatternFilterRule rule,
        bool allowPartialWindows)
    {
        var startX = centerX - rule.Width / 2;
        var startY = centerY - rule.Height / 2;
        if (!allowPartialWindows &&
            (startX < 0 || startY < 0 ||
             startX + rule.Width > source.Width || startY + rule.Height > source.Height))
            return false;

        for (var patternY = 0; patternY < rule.Height; patternY++)
        for (var patternX = 0; patternX < rule.Width; patternX++)
        {
            var expected = rule.Pattern[patternY * rule.Width + patternX];
            if (!expected.HasValue) continue;
            var x = startX + patternX;
            var y = startY + patternY;
            if ((uint)x >= (uint)source.Width || (uint)y >= (uint)source.Height)
            {
                if (allowPartialWindows) continue;
                return false;
            }
            if (source.GetColorIndex(x, y) != expected.Value) return false;
        }
        return true;
    }

    private static KnotGrid Clone(KnotGrid source)
    {
        var clone = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            clone.SetColorIndex(x, y, source.GetColorIndex(x, y));
        return clone;
    }
}
