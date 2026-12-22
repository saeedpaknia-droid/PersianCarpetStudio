namespace PersianCarpetStudio.Core;

/// <summary>Kind of a recorded yarn stock movement.</summary>
public enum YarnStockMovementKind
{
    Purchase,
    Consumption,
    Adjustment
}

/// <summary>
/// Immutable yarn stock transaction. DeltaGrams is positive for purchases,
/// negative for consumption, and signed for manual adjustments.
/// </summary>
public sealed record YarnStockMovement(
    Guid Id,
    DateTimeOffset OccurredAt,
    int PaletteIndex,
    YarnStockMovementKind Kind,
    double DeltaGrams,
    double UnitPricePerKilogram = 0,
    string Note = "")
{
    public string SupplierName { get; init; } = "";
    public string ReferenceNumber { get; init; } = "";
}

/// <summary>Validates yarn transactions and calculates stock balances from an opening quantity.</summary>
public static class YarnStockLedger
{
    public static double GetBalance(
        double openingStockGrams,
        IEnumerable<YarnStockMovement> movements,
        int paletteIndex)
    {
        ValidateOpeningStock(openingStockGrams);
        ArgumentNullException.ThrowIfNull(movements);
        if (paletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(paletteIndex));

        var history = movements.ToArray();
        ValidateMovements(history);

        var total = openingStockGrams;
        foreach (var movement in history
                     .Where(item => item.PaletteIndex == paletteIndex)
                     .OrderBy(item => item.OccurredAt))
        {
            total += movement.DeltaGrams;
            if (!double.IsFinite(total))
                throw new InvalidOperationException("The resulting yarn stock balance is not finite.");
            if (total < -0.0000001)
                throw new InvalidOperationException(
                    $"Yarn stock for palette index {paletteIndex} becomes negative at {movement.OccurredAt:O}.");
        }

        return Math.Max(0, total);
    }

    /// <summary>Adds a transaction and prevents a movement from making stock negative.</summary>
    public static IReadOnlyList<YarnStockMovement> Append(
        double openingStockGrams,
        IEnumerable<YarnStockMovement> existingMovements,
        YarnStockMovement movement)
    {
        ValidateOpeningStock(openingStockGrams);
        ArgumentNullException.ThrowIfNull(existingMovements);
        ValidateMovement(movement);

        var current = existingMovements.ToArray();
        ValidateMovements(current);
        if (current.Any(item => item.Id == movement.Id))
            throw new ArgumentException("A yarn movement with this ID already exists.", nameof(movement));

        var next = current.Append(movement).ToArray();
        var balance = GetBalance(openingStockGrams, next, movement.PaletteIndex);
        if (balance < -0.0000001)
            throw new InvalidOperationException("This movement would make the yarn stock negative.");

        return Array.AsReadOnly(next);
    }

    public static YarnStockMovement Purchase(
        int paletteIndex, double grams, double unitPricePerKilogram,
        DateTimeOffset occurredAt, string note = "", string supplierName = "", string referenceNumber = "") =>
        Create(paletteIndex, YarnStockMovementKind.Purchase, grams,
            unitPricePerKilogram, occurredAt, note, supplierName, referenceNumber);

    public static YarnStockMovement Consumption(
        int paletteIndex, double grams, DateTimeOffset occurredAt, string note = "") =>
        Create(paletteIndex, YarnStockMovementKind.Consumption, -grams, 0, occurredAt, note);

    public static YarnStockMovement Adjustment(
        int paletteIndex, double deltaGrams, DateTimeOffset occurredAt, string note = "") =>
        Create(paletteIndex, YarnStockMovementKind.Adjustment, deltaGrams, 0, occurredAt, note);

    public static void ValidateMovements(IEnumerable<YarnStockMovement> movements)
    {
        ArgumentNullException.ThrowIfNull(movements);
        var ids = new HashSet<Guid>();
        foreach (var movement in movements)
        {
            ValidateMovement(movement);
            if (!ids.Add(movement.Id))
                throw new ArgumentException("Yarn stock movement IDs must be unique.", nameof(movements));
        }
    }

    public static void ValidateMovement(YarnStockMovement movement)
    {
        ArgumentNullException.ThrowIfNull(movement);
        if (movement.Id == Guid.Empty)
            throw new ArgumentException("A yarn stock movement requires a non-empty ID.", nameof(movement));
        if (movement.PaletteIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(movement), "Palette index cannot be negative.");
        if (!Enum.IsDefined(movement.Kind))
            throw new ArgumentOutOfRangeException(nameof(movement), "Unknown yarn stock movement kind.");
        if (!double.IsFinite(movement.DeltaGrams) ||
            (movement.Kind == YarnStockMovementKind.Purchase && movement.DeltaGrams <= 0) ||
            (movement.Kind == YarnStockMovementKind.Consumption && movement.DeltaGrams >= 0) ||
            (movement.Kind == YarnStockMovementKind.Adjustment && movement.DeltaGrams == 0))
            throw new ArgumentOutOfRangeException(nameof(movement), "Yarn movement quantity has an invalid sign or value.");
        if (!double.IsFinite(movement.UnitPricePerKilogram) || movement.UnitPricePerKilogram < 0)
            throw new ArgumentOutOfRangeException(nameof(movement), "Unit price must be finite and non-negative.");
        if (movement.Note is null || movement.Note.Length > 1000)
            throw new ArgumentException("Movement note cannot exceed 1,000 characters.", nameof(movement));
        if (movement.SupplierName is null || movement.SupplierName.Length > 200)
            throw new ArgumentException("Supplier name cannot exceed 200 characters.", nameof(movement));
        if (movement.ReferenceNumber is null || movement.ReferenceNumber.Length > 100)
            throw new ArgumentException("Invoice or reference number cannot exceed 100 characters.", nameof(movement));
    }

    private static YarnStockMovement Create(
        int paletteIndex, YarnStockMovementKind kind, double deltaGrams,
        double unitPricePerKilogram, DateTimeOffset occurredAt, string note,
        string supplierName = "", string referenceNumber = "")
    {
        var movement = new YarnStockMovement(Guid.NewGuid(), occurredAt, paletteIndex,
            kind, deltaGrams, unitPricePerKilogram, note)
        {
            SupplierName = supplierName,
            ReferenceNumber = referenceNumber
        };
        ValidateMovement(movement);
        return movement;
    }

    private static void ValidateOpeningStock(double openingStockGrams)
    {
        if (!double.IsFinite(openingStockGrams) || openingStockGrams < 0)
            throw new ArgumentOutOfRangeException(nameof(openingStockGrams),
                "Opening yarn stock must be finite and non-negative.");
    }
}
