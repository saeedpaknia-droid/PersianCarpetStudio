using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetResizePolicyAdvisorTests
{
    [Theory]
    [InlineData(CarpetRegionKind.Medallion, RegionResizePolicy.PreserveAspect)]
    [InlineData(CarpetRegionKind.Corner, RegionResizePolicy.PreserveAspect)]
    [InlineData(CarpetRegionKind.Border, RegionResizePolicy.RepeatAlongLongAxis)]
    [InlineData(CarpetRegionKind.Motif, RegionResizePolicy.PreserveAspect)]
    [InlineData(CarpetRegionKind.Custom, RegionResizePolicy.Independent)]
    [InlineData(CarpetRegionKind.Field, RegionResizePolicy.FitToBounds)]
    public void Recommend_ReturnsSemanticDefault(CarpetRegionKind kind, RegionResizePolicy expected)
    {
        var recommendation = CarpetResizePolicyAdvisor.Recommend(kind);

        Assert.Equal(kind, recommendation.Kind);
        Assert.Equal(expected, recommendation.Policy);
        Assert.False(string.IsNullOrWhiteSpace(recommendation.Reason));
    }

    [Fact]
    public void ApplyRecommendation_PreservesRegionGeometryAndName()
    {
        var region = new CarpetRegion("Main border", CarpetRegionKind.Border,
            3, 5, 40, 4, RegionResizePolicy.FitToBounds);

        var adjusted = CarpetResizePolicyAdvisor.ApplyRecommendation(region);

        Assert.Equal("Main border", adjusted.Name);
        Assert.Equal(CarpetRegionKind.Border, adjusted.Kind);
        Assert.Equal((3, 5, 40, 4), (adjusted.X, adjusted.Y, adjusted.Width, adjusted.Height));
        Assert.Equal(RegionResizePolicy.RepeatAlongLongAxis, adjusted.ResizePolicy);
        Assert.Equal(RegionResizePolicy.FitToBounds, region.ResizePolicy);
    }

    [Fact]
    public void ApplyRecommendation_FieldUsesFitToBoundsWithoutChangingGeometry()
    {
        var region = new CarpetRegion("Main field", CarpetRegionKind.Field,
            4, 6, 80, 100, RegionResizePolicy.Independent);

        var adjusted = CarpetResizePolicyAdvisor.ApplyRecommendation(region);

        Assert.Equal(RegionResizePolicy.FitToBounds, adjusted.ResizePolicy);
        Assert.Equal((4, 6, 80, 100), (adjusted.X, adjusted.Y, adjusted.Width, adjusted.Height));
        Assert.Equal(RegionResizePolicy.Independent, region.ResizePolicy);
    }

    [Fact]
    public void ApplyRecommendation_DoesNotMutateOriginalRegion()
    {
        var region = new CarpetRegion("Medallion", CarpetRegionKind.Medallion,
            10, 12, 20, 18, RegionResizePolicy.FitToBounds);

        var adjusted = CarpetResizePolicyAdvisor.ApplyRecommendation(region);

        Assert.NotSame(region, adjusted);
        Assert.Equal(RegionResizePolicy.FitToBounds, region.ResizePolicy);
        Assert.Equal(RegionResizePolicy.PreserveAspect, adjusted.ResizePolicy);
    }
}
