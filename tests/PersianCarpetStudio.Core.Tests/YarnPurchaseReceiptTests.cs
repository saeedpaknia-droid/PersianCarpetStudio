using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnPurchaseReceiptTests
{
    [Fact]
    public async Task PurchaseReceiptMetadata_RoundTripsWithProjectFile()
    {
        var grid = new KnotGrid(1, 1);
        var profiles = new Dictionary<int, YarnMaterialProfile>
        {
            [0] = new("Wool", 2.5, 0, 450000)
        };
        var purchase = YarnStockLedger.Purchase(0, 500, 450000,
            DateTimeOffset.Parse("2026-12-22T10:00:00Z"),
            "Winter yarn order", "Tabriz Yarn Supplier", "INV-2026-104");
        var source = new CarpetDocument("purchase-receipt", grid,
            new CarpetPalette([new PaletteColor(10, 20, 30)]),
            new CarpetDensity(30, 30), yarnProfiles: profiles,
            yarnStockMovements: new[] { purchase });
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".pcstudio");

        try
        {
            await CarpetProjectFile.SaveAsync(source, path);
            var loaded = await CarpetProjectFile.LoadAsync(path);
            var restored = Assert.Single(loaded.YarnStockMovements);
            Assert.Equal("Tabriz Yarn Supplier", restored.SupplierName);
            Assert.Equal("INV-2026-104", restored.ReferenceNumber);
            Assert.Equal("Winter yarn order", restored.Note);
            Assert.Equal(450000, restored.UnitPricePerKilogram);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void PurchaseReceiptMetadata_RejectsOversizedSupplierAndReference()
    {
        var purchase = YarnStockLedger.Purchase(0, 100, 100000,
            DateTimeOffset.UtcNow, "note");
        Assert.Throws<ArgumentException>(() =>
            YarnStockLedger.ValidateMovement(purchase with { SupplierName = new string('S', 201) }));
        Assert.Throws<ArgumentException>(() =>
            YarnStockLedger.ValidateMovement(purchase with { ReferenceNumber = new string('R', 101) }));
    }
}
