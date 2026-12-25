using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetVectorPathEditorTests
{
    [Fact]
    public void AddMoveAndRemovePoint_EditOpenPathWithoutMutatingSource()
    {
        var source = OpenPath((0, 0), (4, 0), (4, 4));

        var added = CarpetVectorPathEditor.AddPoint(source, 0,
            new CarpetVectorPoint(2, 0), 5, 5);
        var moved = CarpetVectorPathEditor.MovePoint(added, 1,
            new CarpetVectorPoint(2, 1), 5, 5);
        var removed = CarpetVectorPathEditor.RemovePoint(moved, 1);

        Assert.Equal(3, source.Points.Count);
        Assert.Equal(4, added.Points.Count);
        Assert.Equal(new CarpetVectorPoint(2, 1), moved.Points[1]);
        Assert.Equal(3, removed.Points.Count);
        Assert.Equal(new CarpetVectorPoint(0, 0), source.Points[0]);
    }

    [Fact]
    public void ReverseAndJoinOrientPathsToNearestEndpoint()
    {
        var first = OpenPath((0, 0), (1, 0));
        var second = OpenPath((3, 0), (2, 0));

        var joined = CarpetVectorPathEditor.Join(first, second, maximumGapKnots: 2);
        var reversed = CarpetVectorPathEditor.Reverse(first);

        Assert.Equal(new CarpetVectorPoint(0, 0), joined.Points[0]);
        Assert.Equal(new CarpetVectorPoint(3, 0), joined.Points[^1]);
        Assert.Equal(new CarpetVectorPoint(1, 0), joined.Points[1]);
        Assert.Equal(new CarpetVectorPoint(2, 0), joined.Points[2]);
        Assert.Equal(new CarpetVectorPoint(1, 0), reversed.Points[0]);
        Assert.Equal(new CarpetVectorPoint(0, 0), reversed.Points[^1]);
    }

    [Fact]
    public void SplitOpenPathProducesTwoPathsSharingSelectedNode()
    {
        var source = OpenPath((0, 0), (1, 1), (2, 2), (3, 3));

        var split = CarpetVectorPathEditor.Split(source, 2);

        Assert.Equal(3, split.First.Points.Count);
        Assert.Equal(2, split.Second.Points.Count);
        Assert.Equal(split.First.Points[^1], split.Second.Points[0]);
    }

    [Fact]
    public void SimplifyRemovesCollinearPointsButPreservesEndpoints()
    {
        var source = OpenPath((0, 0), (1, 0), (2, 0), (3, 0));

        var simplified = CarpetVectorPathEditor.Simplify(source, toleranceKnots: 0.1);

        Assert.Equal(2, simplified.Points.Count);
        Assert.Equal(source.Points[0], simplified.Points[0]);
        Assert.Equal(source.Points[^1], simplified.Points[^1]);
    }

    [Fact]
    public void SimplifyClosedContourPreservesClosingEdgeAndAtLeastThreeVertices()
    {
        var source = new CarpetVectorPath(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(0, 0),
            new CarpetVectorPoint(1, 0),
            new CarpetVectorPoint(2, 0),
            new CarpetVectorPoint(2, 2),
            new CarpetVectorPoint(0, 2),
            new CarpetVectorPoint(0, 0)
        ]);

        var simplified = CarpetVectorPathEditor.Simplify(source, toleranceKnots: 0.1);

        Assert.True(simplified.IsClosed);
        Assert.Equal(simplified.Points[0], simplified.Points[^1]);
        Assert.True(simplified.Points.Count >= 4);
        Assert.True(Math.Abs(simplified.SignedArea) > 0);
    }

    [Fact]
    public void RemovePointRejectsDeletingTheLastRequiredVertex()
    {
        var source = OpenPath((0, 0), (1, 0));

        Assert.Throws<InvalidOperationException>(() => CarpetVectorPathEditor.RemovePoint(source, 0));
    }

    private static CarpetVectorPath OpenPath(params (double X, double Y)[] coordinates) =>
        new(1, CarpetVectorPathKind.Fill, false,
            coordinates.Select(point => new CarpetVectorPoint(point.X, point.Y)));
}
