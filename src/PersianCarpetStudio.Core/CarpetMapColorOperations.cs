namespace PersianCarpetStudio.Core;

public sealed record CarpetMapColorOperationResult(KnotGrid Grid, int ChangedKnotCount, int MatchingKnotCount);

/// <summary>Indexed-map find/replace, swap and cyclic index shifting without altering palette definitions.</summary>
public static class CarpetMapColorOperations
{
    public static CarpetMapColorOperationResult ReplaceIndex(
        KnotGrid source, int findIndex, int replacementIndex, int paletteCount)
    {
        ValidateRequest(source, paletteCount);
        ValidateIndex(findIndex, paletteCount, nameof(findIndex));
        ValidateIndex(replacementIndex, paletteCount, nameof(replacementIndex));
        ValidateSourceIndices(source, paletteCount);

        var output = Clone(source);
        var matches = 0;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            if (source.GetColorIndex(x, y) == findIndex)
            {
                matches++;
                if (findIndex != replacementIndex)
                    output.SetColorIndex(x, y, replacementIndex);
            }
        return new CarpetMapColorOperationResult(output, findIndex == replacementIndex ? 0 : matches, matches);
    }

    public static CarpetMapColorOperationResult SwapIndexes(
        KnotGrid source, int firstIndex, int secondIndex, int paletteCount)
    {
        ValidateRequest(source, paletteCount);
        ValidateIndex(firstIndex, paletteCount, nameof(firstIndex));
        ValidateIndex(secondIndex, paletteCount, nameof(secondIndex));
        ValidateSourceIndices(source, paletteCount);

        var output = Clone(source);
        var matches = 0;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var color = source.GetColorIndex(x, y);
            if (color == firstIndex || color == secondIndex)
            {
                matches++;
                if (firstIndex != secondIndex)
                    output.SetColorIndex(x, y, color == firstIndex ? secondIndex : firstIndex);
            }
        }
        return new CarpetMapColorOperationResult(output, firstIndex == secondIndex ? 0 : matches, matches);
    }

    public static CarpetMapColorOperationResult ShiftRange(
        KnotGrid source, int firstIndex, int lastIndex, int offset, int paletteCount)
    {
        ValidateRequest(source, paletteCount);
        ValidateSourceIndices(source, paletteCount);
        if (firstIndex < 0 || firstIndex >= paletteCount)
            throw new ArgumentOutOfRangeException(nameof(firstIndex));
        if (lastIndex < firstIndex || lastIndex >= paletteCount)
            throw new ArgumentOutOfRangeException(nameof(lastIndex));

        var range = checked(lastIndex - firstIndex + 1);
        var normalized = ((offset % range) + range) % range;
        var output = Clone(source);
        var changed = 0;
        var matching = 0;
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var color = source.GetColorIndex(x, y);
            if (color < firstIndex || color > lastIndex) continue;
            matching++;
            var shifted = firstIndex + ((color - firstIndex + normalized) % range);
            if (shifted != color)
            {
                output.SetColorIndex(x, y, shifted);
                changed++;
            }
        }
        return new CarpetMapColorOperationResult(output, changed, matching);
    }

    private static void ValidateRequest(KnotGrid source, int paletteCount)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (paletteCount is < 1 or > CarpetPalette.MaximumWeavingColorCount)
            throw new ArgumentOutOfRangeException(nameof(paletteCount));
    }

    private static void ValidateIndex(int index, int paletteCount, string parameterName)
    {
        if ((uint)index >= (uint)paletteCount)
            throw new ArgumentOutOfRangeException(parameterName);
    }

    private static void ValidateSourceIndices(KnotGrid source, int paletteCount)
    {
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            if (source.GetColorIndex(x, y) >= paletteCount)
                throw new ArgumentException("نقشه به اندیس رنگی خارج از پالت اشاره می‌کند.", nameof(source));
    }

    private static KnotGrid Clone(KnotGrid source)
    {
        var output = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            output.SetColorIndex(x, y, source.GetColorIndex(x, y));
        return output;
    }
}
