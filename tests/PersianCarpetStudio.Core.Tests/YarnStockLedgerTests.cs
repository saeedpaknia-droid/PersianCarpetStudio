using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class YarnStockLedgerTests
{
    [Fact]
    public void Ledger_CalculatesBalanceAcrossPurchasesConsumptionAndAdjustments()
    {
        var time = DateTimeOffset.Parse("2026-12-22T10:00:00Z");
        var purchase = YarnStockLedger.Purchase(0, 500, 250000, time, "Initial purchase");
        var consumption = YarnStockLedger.Consumption(0, 125, time.AddHours(1), "Used in rug");
        var correction = YarnStockLedger.Adjustment(0, -5, time.AddHours(2), "Scale correction");

        var movements = new[] { purchase, consumption, correction };

        Assert.Equal(370, YarnStockLedger.GetBalance(0, movements, 0), 10);
        Assert.Equal(500, purchase.DeltaGrams);
        Assert.Equal(-125, consumption.DeltaGrams);
    }

    [Fact]
    public void Ledger_AppendPreventsConsumptionBeyondAvailableStock()
    {
        var purchase = YarnStockLedger.Purchase(1, 100, 100000, DateTimeOffset.UtcNow);
        var movements = new[] { purchase };
        var consumption = YarnStockLedger.Consumption(1, 120, DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            YarnStockLedger.Append(0, movements, consumption));
    }

    [Fact]
    public void Ledger_AppendReturnsNewReadOnlyHistoryWithoutMutatingOriginal()
    {
        var purchase = YarnStockLedger.Purchase(0, 250, 300000, DateTimeOffset.UtcNow);
        var consumption = YarnStockLedger.Consumption(0, 40, DateTimeOffset.UtcNow);

        var appended = YarnStockLedger.Append(0, new[] { purchase }, consumption);

        Assert.Single(new[] { purchase });
        Assert.Equal(2, appended.Count);
        Assert.Equal(210, YarnStockLedger.GetBalance(0, appended, 0), 10);
    }

    [Fact]
    public void Ledger_RejectsDuplicateMovementIdsAndInvalidSigns()
    {
        var movement = YarnStockLedger.Purchase(0, 100, 100000, DateTimeOffset.UtcNow);
        Assert.Throws<ArgumentException>(() =>
            YarnStockLedger.ValidateMovements(new[] { movement, movement }));

        var invalid = movement with { Kind = YarnStockMovementKind.Consumption };
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnStockLedger.ValidateMovement(invalid));
    }


    [Fact]
    public void Ledger_RejectsBackdatedConsumptionBeforePurchase()
    {
        var purchase = YarnStockLedger.Purchase(0, 100, 100000,
            DateTimeOffset.Parse("2026-12-22T12:00:00Z"));
        var earlierConsumption = YarnStockLedger.Consumption(0, 50,
            DateTimeOffset.Parse("2026-12-22T09:00:00Z"));

        Assert.Throws<InvalidOperationException>(() =>
            YarnStockLedger.Append(0, new[] { purchase }, earlierConsumption));
    }

    [Fact]
    public void Ledger_RejectsNegativeOpeningStock()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            YarnStockLedger.GetBalance(-1, Array.Empty<YarnStockMovement>(), 0));
    }
}
