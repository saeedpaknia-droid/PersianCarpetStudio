namespace PersianCarpetStudio.Core;

/// <summary>Physical room and rug placement parameters. Coordinates are measured from the room's south-west floor corner.</summary>
public sealed record CarpetRoomSceneOptions
{
    public double RoomWidthMeters { get; init; } = 5;
    public double RoomLengthMeters { get; init; } = 6;
    public double WallHeightMeters { get; init; } = 2.7;
    public double CarpetCenterXMeters { get; init; } = 2.5;
    public double CarpetCenterYMeters { get; init; } = 3;
    public double CarpetRotationDegrees { get; init; }
    public double CarpetThicknessMillimeters { get; init; } = 12;
    public double ClearanceMillimeters { get; init; } = 0;
}

public sealed record CarpetRoomPoint(double X, double Y);

public sealed record CarpetRoomSceneResult(
    double RoomWidthMeters,
    double RoomLengthMeters,
    double WallHeightMeters,
    double CarpetWidthMeters,
    double CarpetLengthMeters,
    double CarpetCenterXMeters,
    double CarpetCenterYMeters,
    double CarpetRotationDegrees,
    double CarpetThicknessMillimeters,
    double ClearanceMillimeters,
    double MinimumX,
    double MinimumY,
    double MaximumX,
    double MaximumY,
    double FloorCoveragePercent,
    IReadOnlyList<CarpetRoomPoint> CarpetCorners);

/// <summary>
/// Converts carpet knot density to physical room dimensions and validates a rotated rug placement.
/// This is a geometric room-layout model; it does not claim to simulate light transport, furniture or fiber physics.
/// </summary>
public static class CarpetRoomSceneSimulator
{
    public static CarpetRoomSceneResult Simulate(
        CarpetDocument document,
        CarpetRoomSceneOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new CarpetRoomSceneOptions();
        Validate(options);

        var carpetWidth = document.Grid.Width * 0.07 / document.Density.Horizontal;
        var carpetLength = document.Grid.Height * 0.07 / document.Density.Vertical;
        var radians = NormalizeDegrees(options.CarpetRotationDegrees) * Math.PI / 180d;
        var cos = Math.Cos(radians);
        var sin = Math.Sin(radians);
        var halfWidth = carpetWidth / 2;
        var halfLength = carpetLength / 2;
        var localCorners = new[]
        {
            new CarpetRoomPoint(-halfWidth, -halfLength),
            new CarpetRoomPoint(halfWidth, -halfLength),
            new CarpetRoomPoint(halfWidth, halfLength),
            new CarpetRoomPoint(-halfWidth, halfLength)
        };
        var corners = localCorners.Select(point => new CarpetRoomPoint(
            options.CarpetCenterXMeters + point.X * cos - point.Y * sin,
            options.CarpetCenterYMeters + point.X * sin + point.Y * cos)).ToArray();

        var clearance = options.ClearanceMillimeters / 1000d;
        var minimumX = corners.Min(point => point.X) - clearance;
        var minimumY = corners.Min(point => point.Y) - clearance;
        var maximumX = corners.Max(point => point.X) + clearance;
        var maximumY = corners.Max(point => point.Y) + clearance;
        const double tolerance = 1e-9;
        if (minimumX < -tolerance || minimumY < -tolerance ||
            maximumX > options.RoomWidthMeters + tolerance ||
            maximumY > options.RoomLengthMeters + tolerance)
            throw new ArgumentException(
                "The carpet, including the requested clearance, does not fit inside the room.",
                nameof(options));

        var floorArea = options.RoomWidthMeters * options.RoomLengthMeters;
        var carpetArea = carpetWidth * carpetLength;
        return new CarpetRoomSceneResult(
            options.RoomWidthMeters,
            options.RoomLengthMeters,
            options.WallHeightMeters,
            carpetWidth,
            carpetLength,
            options.CarpetCenterXMeters,
            options.CarpetCenterYMeters,
            NormalizeDegrees(options.CarpetRotationDegrees),
            options.CarpetThicknessMillimeters,
            options.ClearanceMillimeters,
            minimumX,
            minimumY,
            maximumX,
            maximumY,
            carpetArea / floorArea * 100,
            Array.AsReadOnly(corners));
    }

    private static void Validate(CarpetRoomSceneOptions options)
    {
        if (!double.IsFinite(options.RoomWidthMeters) || options.RoomWidthMeters is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(options.RoomWidthMeters));
        if (!double.IsFinite(options.RoomLengthMeters) || options.RoomLengthMeters is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(options.RoomLengthMeters));
        if (!double.IsFinite(options.WallHeightMeters) || options.WallHeightMeters is < 2 or > 10)
            throw new ArgumentOutOfRangeException(nameof(options.WallHeightMeters));
        if (!double.IsFinite(options.CarpetCenterXMeters) || options.CarpetCenterXMeters < 0 ||
            options.CarpetCenterXMeters > options.RoomWidthMeters)
            throw new ArgumentOutOfRangeException(nameof(options.CarpetCenterXMeters));
        if (!double.IsFinite(options.CarpetCenterYMeters) || options.CarpetCenterYMeters < 0 ||
            options.CarpetCenterYMeters > options.RoomLengthMeters)
            throw new ArgumentOutOfRangeException(nameof(options.CarpetCenterYMeters));
        if (!double.IsFinite(options.CarpetRotationDegrees))
            throw new ArgumentOutOfRangeException(nameof(options.CarpetRotationDegrees));
        if (!double.IsFinite(options.CarpetThicknessMillimeters) ||
            options.CarpetThicknessMillimeters is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(options.CarpetThicknessMillimeters));
        if (!double.IsFinite(options.ClearanceMillimeters) ||
            options.ClearanceMillimeters is < 0 or > 500)
            throw new ArgumentOutOfRangeException(nameof(options.ClearanceMillimeters));
    }

    private static double NormalizeDegrees(double degrees)
    {
        var normalized = degrees % 360;
        return normalized < 0 ? normalized + 360 : normalized;
    }
}
