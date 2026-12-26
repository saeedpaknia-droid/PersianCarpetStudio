namespace PersianCarpetStudio.Core;

/// <summary>Physical paper and poster-tiling settings for knot-accurate map printing.</summary>
public sealed record CarpetPrintLayoutOptions
{
    public double PaperWidthMillimeters { get; init; } = 210;
    public double PaperHeightMillimeters { get; init; } = 297;
    // MarginMillimeters remains as a backwards-compatible fallback for callers
    // that do not specify individual page edges.
    public double MarginMillimeters { get; init; } = 10;
    public double? TopMarginMillimeters { get; init; }
    public double? BottomMarginMillimeters { get; init; }
    public double? LeftMarginMillimeters { get; init; }
    public double? RightMarginMillimeters { get; init; }
    public double EffectiveTopMarginMillimeters => TopMarginMillimeters ?? MarginMillimeters;
    public double EffectiveBottomMarginMillimeters => BottomMarginMillimeters ?? MarginMillimeters;
    public double EffectiveLeftMarginMillimeters => LeftMarginMillimeters ?? MarginMillimeters;
    public double EffectiveRightMarginMillimeters => RightMarginMillimeters ?? MarginMillimeters;
    internal const double ReservedPageContentHeightMillimeters = 28;
    public double OverlapMillimeters { get; init; } = 5;
    // Extra space occupied by point-paper labels around the knot image.
    public double MapLeftPaddingMillimeters { get; init; }
    public double MapTopPaddingMillimeters { get; init; }
    public double ScalePercent { get; init; } = 100;
    public bool Landscape { get; init; }

    public void Validate()
    {
        if (!double.IsFinite(PaperWidthMillimeters) || PaperWidthMillimeters is < 50 or > 2000)
            throw new ArgumentOutOfRangeException(nameof(PaperWidthMillimeters));
        if (!double.IsFinite(PaperHeightMillimeters) || PaperHeightMillimeters is < 50 or > 2000)
            throw new ArgumentOutOfRangeException(nameof(PaperHeightMillimeters));
        var margins = new[]
        {
            EffectiveTopMarginMillimeters,
            EffectiveBottomMarginMillimeters,
            EffectiveLeftMarginMillimeters,
            EffectiveRightMarginMillimeters
        };
        if (margins.Any(margin => !double.IsFinite(margin) || margin < 0))
            throw new ArgumentOutOfRangeException(nameof(MarginMillimeters));

        var orientedWidth = Landscape ? PaperHeightMillimeters : PaperWidthMillimeters;
        var orientedHeight = Landscape ? PaperWidthMillimeters : PaperHeightMillimeters;
        var printableWidth = orientedWidth - EffectiveLeftMarginMillimeters - EffectiveRightMarginMillimeters - MapLeftPaddingMillimeters;
        var printableHeight = orientedHeight - EffectiveTopMarginMillimeters - EffectiveBottomMarginMillimeters - ReservedPageContentHeightMillimeters - MapTopPaddingMillimeters;
        if (printableWidth <= 0 || printableHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(MarginMillimeters), "Page margins leave no printable area.");
        if (!double.IsFinite(MapLeftPaddingMillimeters) || MapLeftPaddingMillimeters < 0)
            throw new ArgumentOutOfRangeException(nameof(MapLeftPaddingMillimeters));
        if (!double.IsFinite(MapTopPaddingMillimeters) || MapTopPaddingMillimeters < 0)
            throw new ArgumentOutOfRangeException(nameof(MapTopPaddingMillimeters));
        if (!double.IsFinite(OverlapMillimeters) || OverlapMillimeters < 0 ||
            OverlapMillimeters >= Math.Min(printableWidth, printableHeight))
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
        var printableWidth = paperWidth - options.EffectiveLeftMarginMillimeters - options.EffectiveRightMarginMillimeters - options.MapLeftPaddingMillimeters;
        var printableHeight = paperHeight - options.EffectiveTopMarginMillimeters - options.EffectiveBottomMarginMillimeters - CarpetPrintLayoutOptions.ReservedPageContentHeightMillimeters - options.MapTopPaddingMillimeters; // reserve page furniture and point-paper labels
        var scale = options.ScalePercent / 100d;
        var knotWidth = 70d / density.Horizontal * scale;
        var knotHeight = 70d / density.Vertical * scale;
        if (!double.IsFinite(knotWidth) || !double.IsFinite(knotHeight) ||
            knotWidth > printableWidth || knotHeight > printableHeight)
            throw new ArgumentOutOfRangeException(nameof(options),
                "At the selected scale, even one knot does not fit inside the printable page area.");

        var capacityXValue = Math.Floor(printableWidth / knotWidth);
        var capacityYValue = Math.Floor(printableHeight / knotHeight);
        if (capacityXValue > int.MaxValue || capacityYValue > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(density),
                "The selected knot density exceeds the supported per-page coordinate range.");

        var capacityX = (int)capacityXValue;
        var capacityY = (int)capacityYValue;
        var overlapX = (int)Math.Ceiling(options.OverlapMillimeters / knotWidth);
        var overlapY = (int)Math.Ceiling(options.OverlapMillimeters / knotHeight);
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
