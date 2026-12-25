namespace PersianCarpetStudio.Core;

public enum CarpetPileLoopPattern
{
    AlternatingKnots,
    HorizontalStripes,
    VerticalStripes,
    Checkerboard,
    Diagonal,
    SolidForeground
}

/// <summary>Maps a source map color to a pair of foreground/background pile-loop colors.</summary>
public sealed record CarpetPileLoopDefinition(
    int SourcePaletteIndex,
    int ForegroundPaletteIndex,
    int BackgroundPaletteIndex,
    CarpetPileLoopPattern Pattern,
    int Scale = 1,
    bool FlipOnAlternateRow = false);

/// <summary>
/// Creates a display/export grid for pile, loop or double-pile visualization.
/// The input grid is preserved; only cells matching SourcePaletteIndex are remapped.
/// </summary>
public static class CarpetPileLoopCombiner
{
    public static KnotGrid Apply(KnotGrid source, CarpetPileLoopDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(definition);
        if (definition.SourcePaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(definition.SourcePaletteIndex));
        if (definition.ForegroundPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(definition.ForegroundPaletteIndex));
        if (definition.BackgroundPaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(definition.BackgroundPaletteIndex));
        if (!Enum.IsDefined(definition.Pattern))
            throw new ArgumentOutOfRangeException(nameof(definition.Pattern));
        if (definition.Scale < 1)
            throw new ArgumentOutOfRangeException(nameof(definition.Scale));

        var result = new KnotGrid(source.Width, source.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
        {
            var original = source.GetColorIndex(x, y);
            if (original != definition.SourcePaletteIndex)
            {
                result.SetColorIndex(x, y, original);
                continue;
            }

            var cellX = x / definition.Scale;
            var cellY = y / definition.Scale;
            var parity = definition.Pattern switch
            {
                CarpetPileLoopPattern.AlternatingKnots => cellX,
                CarpetPileLoopPattern.HorizontalStripes => cellY,
                CarpetPileLoopPattern.VerticalStripes => cellX,
                CarpetPileLoopPattern.Checkerboard => cellX + cellY,
                CarpetPileLoopPattern.Diagonal => cellX - cellY,
                CarpetPileLoopPattern.SolidForeground => 0,
                _ => throw new ArgumentOutOfRangeException(nameof(definition.Pattern))
            };
            var foreground = (parity & 1) == 0;
            if (definition.FlipOnAlternateRow && (cellY & 1) != 0)
                foreground = !foreground;
            result.SetColorIndex(x, y, foreground
                ? definition.ForegroundPaletteIndex
                : definition.BackgroundPaletteIndex);
        }

        return result;
    }
}
