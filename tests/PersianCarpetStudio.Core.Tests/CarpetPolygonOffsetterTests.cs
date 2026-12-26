using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetPolygonOffsetterTests
{
    [Fact]
    public void Offset_ExpandsRectangleOutwardsWithExpectedArea()
    {
        var path = Rectangle();

        var result = CarpetPolygonOffsetter.Offset(path, 1);

        Assert.True(result.IsClosed);
        Assert.Equal(36, Math.Abs(result.SignedArea), 6);
        Assert.Equal(new CarpetVectorPoint(0, 0), result.Points[0]);
        Assert.Equal(result.Points[0], result.Points[^1]);
    }

    [Fact]
    public void Offset_ContractsRectangleForNegativeDistance()
    {
        var result = CarpetPolygonOffsetter.Offset(Rectangle(), -1);

        Assert.Equal(4, Math.Abs(result.SignedArea), 6);
    }

    [Fact]
    public void Offset_RejectsSelfIntersectingSource()
    {
        var bowTie = new CarpetVectorPath(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(4, 4),
            new CarpetVectorPoint(0, 4),
            new CarpetVectorPoint(4, 0),
            new CarpetVectorPoint(0, 0)
        ]);

        Assert.Throws<ArgumentException>(() => CarpetPolygonOffsetter.Offset(bowTie, 1));
    }

    private static CarpetVectorPath Rectangle() =>
        new(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(1, 1),
            new CarpetVectorPoint(5, 1),
            new CarpetVectorPoint(5, 5),
            new CarpetVectorPoint(1, 5),
            new CarpetVectorPoint(1, 1)
        ]);
}
