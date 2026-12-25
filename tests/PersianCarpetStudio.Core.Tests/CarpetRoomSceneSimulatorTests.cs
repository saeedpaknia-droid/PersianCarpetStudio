using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetRoomSceneSimulatorTests
{
    [Fact]
    public void Simulate_ConvertsKnotDensityToPhysicalCarpetSize()
    {
        var document = CreateDocument();
        var result = CarpetRoomSceneSimulator.Simulate(document);

        Assert.Equal(0.04, result.CarpetWidthMeters, 8);
        Assert.Equal(0.04, result.CarpetLengthMeters, 8);
        Assert.Equal(4, result.CarpetCorners.Count);
        Assert.Equal(0, result.CarpetRotationDegrees, 8);
    }

    [Fact]
    public void Simulate_AccountsForRotationAndClearanceInRoomBounds()
    {
        var document = CreateDocument();
        var result = CarpetRoomSceneSimulator.Simulate(document, new CarpetRoomSceneOptions
        {
            RoomWidthMeters = 3,
            RoomLengthMeters = 3,
            CarpetCenterXMeters = 1.5,
            CarpetCenterYMeters = 1.5,
            CarpetRotationDegrees = 45,
            ClearanceMillimeters = 25
        });

        Assert.True(result.MinimumX > 0);
        Assert.True(result.MinimumY > 0);
        Assert.True(result.MaximumX < 3);
        Assert.True(result.MaximumY < 3);
        Assert.Equal(45, result.CarpetRotationDegrees, 8);
    }

    [Fact]
    public void Simulate_RejectsPlacementOutsideRoom()
    {
        Assert.Throws<ArgumentException>(() =>
            CarpetRoomSceneSimulator.Simulate(CreateDocument(), new CarpetRoomSceneOptions
            {
                RoomWidthMeters = 1,
                RoomLengthMeters = 1,
                CarpetCenterXMeters = 0.01,
                CarpetCenterYMeters = 0.01
            }));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(0)]
    [InlineData(101)]
    public void Simulate_RejectsInvalidRoomDimensions(double width)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetRoomSceneSimulator.Simulate(CreateDocument(), new CarpetRoomSceneOptions
            {
                RoomWidthMeters = width
            }));
    }

    private static CarpetDocument CreateDocument()
    {
        var grid = new KnotGrid(20, 20);
        return new CarpetDocument("Room preview", grid,
            new CarpetPalette([new PaletteColor(120, 80, 40)]),
            new CarpetDensity(35, 35));
    }
}
