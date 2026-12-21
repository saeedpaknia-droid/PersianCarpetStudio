namespace PersianCarpetStudio.Core;

/// <summary>A validated carpet map: knot grid, palette, density, and semantic regions.</summary>
public sealed class CarpetDocument
{
    private readonly CarpetRegion[] _regions;

    public CarpetDocument(string name, KnotGrid grid, CarpetPalette palette, CarpetDensity density,
        IEnumerable<CarpetRegion>? regions = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A project name is required.", nameof(name));

        Name = name.Trim();
        Grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Density = density ?? throw new ArgumentNullException(nameof(density));

        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            var index = grid.GetColorIndex(x, y);
            if ((uint)index >= (uint)palette.Count)
                throw new ArgumentException(
                    $"Grid cell ({x}, {y}) references palette index {index}, but the palette has {palette.Count} colors.",
                    nameof(grid));
        }

        _regions = regions?.ToArray() ?? Array.Empty<CarpetRegion>();
        if (_regions.Any(region => region is null))
            throw new ArgumentException("Region collection cannot contain null entries.", nameof(regions));
        foreach (var region in _regions)
            region.ValidateAgainst(grid);
    }

    public string Name { get; }
    public KnotGrid Grid { get; }
    public CarpetPalette Palette { get; }
    public CarpetDensity Density { get; }
    public IReadOnlyList<CarpetRegion> Regions => Array.AsReadOnly(_regions);
}
