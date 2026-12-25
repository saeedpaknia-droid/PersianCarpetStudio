namespace PersianCarpetStudio.Core;

/// <summary>Physical paper and poster-tiling settings for knot-accurate map printing.</summary>
public sealed record CarpetPrintLayoutOptions
{
    public double PaperWidthMillimeters { get; init; } = 210;
    public double PaperHeightMillimeters { get; init; } = 297;
    public double MarginMillimeters { get; init; } = 10;
    public double OverlapMillimeters { get; init; } = 5;
    public double ScalePercent { get; init; } = 100;
    public bool Landscape { get; init; }

    public void Validate()
    {
        if (!double.IsFinite(PaperWidthMillimeters) || PaperWidthMillimeters is < 50 or > 2000)
            throw new ArgumentOutOfRangeException(nameof(PaperWidthMillimeters));
        if (!double.IsFinite(PaperHeightMillimeters) || PaperHeightMillimeters is < 50 or > 2000)
            throw new ArgumentOutOfRangeException(nameof(PaperHeightMillimeters));
        if (!double.IsFinite(MarginMillimeters) || MarginMillimeters < 0 ||
            MarginMillimeters * 2 >= Math.Min(PaperWidthMillimeters, PaperHeightMillimeters))
            throw new ArgumentOutOfRangeException(nameof(MarginMillimeters));
        if (!double.IsFinite(OverlapMillimeters) || OverlapMillimeters < 0 ||
            OverlapMillimeters >= Math.Min(PaperWidthMillimeters, PaperHeightMillimeters) - 2 * MarginMillimeters)
            throw new ArgumentOutOfRangeException(nameof(OverlapMillimeters));
        if (!double.IsFinite(ScalePercent) || ScalePercent is < 1 or > 1000)
            throw new ArgumentOutOfRangeException(nameof(ScalePercent));
    }
}

public sealed record CarpetPrintTile(
    int PageNumber,
    int Row,
    int Column,
    int StartX,
    int StartY,
    int WidthKnots,
    int HeightKnots,
    double PhysicalWidthMillimeters,
    double PhysicalHeightMillimeters);

public sealed record CarpetPrintLayoutResult(
    int Columns,
    int Rows,
    IReadOnlyList<CarpetPrintTile> Tiles,
    double KnotWidthMillimeters,
    double KnotHeightMillimeters);

public static class CarpetPrintLayout
{
    public static CarpetPrintLayoutResult Plan(
        int widthKnots,
        int heightKnots,
        CarpetDensity density,
        CarpetPrintLayoutOptions options)
    {
        ArgumentNullException.ThrowIfNull(density);
        ArgumentNullException.ThrowIfNull(options);
        if (widthKnots < 1) throw new ArgumentOutOfRangeException(nameof(widthKnots));
        if (heightKnots < 1) throw new ArgumentOutOfRangeException(nameof(heightKnots));
        options.Validate();

        var paperWidth = options.Landscape ? options.PaperHeightMillimeters : options.PaperWidthMillimeters;
        var paperHeight = options.Landscape ? options.PaperWidthMillimeters : options.PaperHeightMillimeters;
        var printableWidth = paperWidth - 2 * options.MarginMillimeters;
        var printableHeight = paperHeight - 2 * options.MarginMillimeters - 18; // reserve title and tile metadata
        var scale = options.ScalePercent / 100d;
        var knotWidth = 70d / density.Horizontal * scale;
        var knotHeight = 70d / density.Vertical * scale;
        var capacityX = Math.Max(1, (int)Math.Floor(printableWidth / knotWidth));
        var capacityY = Math.Max(1, (int)Math.Floor(printableHeight / knotHeight));
        var overlapX = (int)Math.Floor(options.OverlapMillimeters / knotWidth);
        var overlapY = (int)Math.Floor(options.OverlapMillimeters / knotHeight);
        var stepX = Math.Max(1, capacityX - overlapX);
        var stepY = Math.Max(1, capacityY - overlapY);
        var columns = widthKnots <= capacityX ? 1 : checked((int)Math.Ceiling((widthKnots - capacityX) / (double)stepX) + 1);
        var rows = heightKnots <= capacityY ? 1 : checked((int)Math.Ceiling((heightKnots - capacityY) / (double)stepY) + 1);
        var pageCount = checked(columns * rows);
        if (pageCount > 10_000)
            throw new ArgumentOutOfRangeException(nameof(widthKnots), "Print plan exceeds 10,000 pages; reduce scale or use larger paper.");
        var tiles = new List<CarpetPrintTile>(pageCount);

        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
        {
            var startX = column * stepX;
            var startY = row * stepY;
            var tileWidth = Math.Min(capacityX, widthKnots - startX);
            var tileHeight = Math.Min(capacityY, heightKnots - startY);
            tiles.Add(new CarpetPrintTile(
                tiles.Count + 1, row + 1, column + 1,
                startX, startY, tileWidth, tileHeight,
                tileWidth * knotWidth, tileHeight * knotHeight));
        }

        return new CarpetPrintLayoutResult(
            columns, rows, Array.AsReadOnly(tiles.ToArray()), knotWidth, knotHeight);
    }
}
