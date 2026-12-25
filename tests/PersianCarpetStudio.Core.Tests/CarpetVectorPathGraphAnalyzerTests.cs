using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetVectorPathGraphAnalyzerTests
{
    [Fact]
    public void Analyze_JoinsEndpointsWithinToleranceAndFindsDanglingAndJunctionNodes()
    {
        var paths = new[]
        {
            Open(0, 0, 1, 0),
            Open(1.005, 0, 2, 0),
            Open(1, 0.004, 1, 1),
            Open(5, 0, 6, 0),
            Closed()
        };

        var graph = CarpetVectorPathGraphAnalyzer.Analyze(paths, 0.01);

        Assert.Equal(5, graph.PathCount);
        Assert.Equal(4, graph.OpenPathCount);
        Assert.Equal(1, graph.ClosedPathCount);
        Assert.Equal(7, graph.NodeCount);
        Assert.Equal(3, graph.ConnectedComponentCount);
        Assert.Equal(6, graph.DanglingNodeCount);
        Assert.Equal(1, graph.JunctionNodeCount);
        Assert.Contains(graph.Nodes, node => node.Degree == 3 && node.PathIndices.Count == 3);
    }

    [Fact]
    public void Analyze_UsesToleranceAndLeavesSeparatedEndpointsDisconnected()
    {
        var paths = new[] { Open(0, 0, 1, 0), Open(1.1, 0, 2, 0) };

        var graph = CarpetVectorPathGraphAnalyzer.Analyze(paths, 0.05);

        Assert.Equal(4, graph.NodeCount);
        Assert.Equal(2, graph.ConnectedComponentCount);
        Assert.Equal(4, graph.DanglingNodeCount);
        Assert.Equal(0, graph.JunctionNodeCount);
    }

    [Fact]
    public void Analyze_RejectsInvalidTolerance()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetVectorPathGraphAnalyzer.Analyze([], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetVectorPathGraphAnalyzer.Analyze([], double.NaN));
    }

    private static CarpetVectorPath Open(double x1, double y1, double x2, double y2) =>
        new(0, CarpetVectorPathKind.Fill, false,
            [new CarpetVectorPoint(x1, y1), new CarpetVectorPoint(x2, y2)]);

    private static CarpetVectorPath Closed() =>
        new(0, CarpetVectorPathKind.Outline, true,
        [
            new CarpetVectorPoint(10, 10),
            new CarpetVectorPoint(11, 10),
            new CarpetVectorPoint(10, 10)
        ]);
}
