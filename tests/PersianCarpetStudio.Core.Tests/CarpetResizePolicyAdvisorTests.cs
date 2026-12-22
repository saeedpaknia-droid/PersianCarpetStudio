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
    public void Recommend_ReturnsSemanticDefault(CarpetRegionKind kind, RegionResizePolicy expected)
    {
        var recommendation = CarpetResizePolicyAdvisor.Recommend(kind);

        Assert.Equal(kind, recommendation.Kind);
        Assert.Equal(expected, recommendation.Policy);
        Assert.False(string.IsNullOrWhiteSpace(recommendation.Reason));
    }

    [Fact]
    public void Recommend_FieldUsesFitToBounds()
    {
        var recommendation = CarpetResizePolicyAdvisor.Recommend(CarpetRegionKind.Field);

        Assert.Equal(RegionResizePolicy.FitToBounds, recommendation.Policy);
        Assert.Contains("field", recommendation.Reason, StringComparison.OrdinalIgnoreCase);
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
