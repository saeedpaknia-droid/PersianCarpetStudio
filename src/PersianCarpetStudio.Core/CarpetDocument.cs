namespace PersianCarpetStudio.Core;

/// <summary>A validated carpet map: knot grid, palette, density, and semantic regions.</summary>
public sealed class CarpetDocument
{
    private readonly CarpetRegion[] _regions;
    private readonly Dictionary<int, YarnMaterialProfile> _yarnProfiles;
    private readonly YarnStockMovement[] _yarnStockMovements;

    public CarpetDocument(string name, KnotGrid grid, CarpetPalette palette, CarpetDensity density,
        IEnumerable<CarpetRegion>? regions = null,
        IReadOnlyDictionary<int, YarnMaterialProfile>? yarnProfiles = null,
        IEnumerable<YarnStockMovement>? yarnStockMovements = null)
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

        _yarnProfiles = yarnProfiles is null
            ? new Dictionary<int, YarnMaterialProfile>()
            : new Dictionary<int, YarnMaterialProfile>(yarnProfiles);
        foreach (var pair in _yarnProfiles)
        {
            var profile = pair.Value;
            if ((uint)pair.Key >= (uint)palette.Count || profile is null ||
                string.IsNullOrWhiteSpace(profile.MaterialName) ||
                !double.IsFinite(profile.GramsPerThousandKnots) || profile.GramsPerThousandKnots <= 0 ||
                !double.IsFinite(profile.InventoryGrams) || profile.InventoryGrams < 0 ||
                !double.IsFinite(profile.PricePerKilogram) || profile.PricePerKilogram < 0 ||
                !double.IsFinite(profile.PackageWeightGrams) || profile.PackageWeightGrams < 0)
                throw new ArgumentException("Yarn profiles must contain valid material, calibration, stock, price, and package-weight values and reference valid palette entries.", nameof(yarnProfiles));
        }

        _yarnStockMovements = yarnStockMovements?.ToArray() ?? Array.Empty<YarnStockMovement>();
        YarnStockLedger.ValidateMovements(_yarnStockMovements);
        if (_yarnStockMovements.Any(movement => movement.PaletteIndex >= palette.Count))
            throw new ArgumentException("Yarn stock movements must reference valid palette entries.", nameof(yarnStockMovements));
        foreach (var group in _yarnStockMovements.GroupBy(movement => movement.PaletteIndex))
        {
            var openingStock = _yarnProfiles.TryGetValue(group.Key, out var profile)
                ? profile.InventoryGrams
                : 0;
            try
            {
                YarnStockLedger.GetBalance(openingStock, _yarnStockMovements, group.Key);
            }
            catch (InvalidOperationException exception)
            {
                throw new ArgumentException(
                    $"Yarn stock history for palette index {group.Key} produces an invalid balance.",
                    nameof(yarnStockMovements), exception);
            }
        }
    }

    public string Name { get; }
    public KnotGrid Grid { get; }
    public CarpetPalette Palette { get; }
    public CarpetDensity Density { get; }
    public IReadOnlyList<CarpetRegion> Regions => Array.AsReadOnly(_regions);
    public IReadOnlyDictionary<int, YarnMaterialProfile> YarnProfiles =>
        new System.Collections.ObjectModel.ReadOnlyDictionary<int, YarnMaterialProfile>(_yarnProfiles);
    public IReadOnlyList<YarnStockMovement> YarnStockMovements => Array.AsReadOnly(_yarnStockMovements);
}
