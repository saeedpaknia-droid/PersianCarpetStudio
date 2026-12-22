using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetFrameBandResizeAdvisorTests
{
    [Fact]
    public void Recommend_RepeatsOnlyConfirmedTopAndBottomSides()
    {
        var band = new CarpetFrameBandSuggestion(8, 3, 0.9, "test",
            RepeatPeriodKnots: 4, RepeatConfidence: 0.88, RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);

        var recommendations = CarpetFrameBandResizeAdvisor.Recommend(band);

        Assert.Equal(4, recommendations.Count);
        Assert.Equal(CarpetFrameSideResizeMode.RepeatPattern, Get(recommendations, CarpetFrameBandRepeatSides.Top).Mode);
        Assert.Equal(CarpetFrameSideResizeMode.RepeatPattern, Get(recommendations, CarpetFrameBandRepeatSides.Bottom).Mode);
        Assert.Equal(CarpetFrameSideResizeMode.Preserve, Get(recommendations, CarpetFrameBandRepeatSides.Left).Mode);
        Assert.Equal(CarpetFrameSideResizeMode.Preserve, Get(recommendations, CarpetFrameBandRepeatSides.Right).Mode);
        Assert.Equal(4, Get(recommendations, CarpetFrameBandRepeatSides.Top).RepeatPeriodKnots);
        Assert.Equal(0, Get(recommendations, CarpetFrameBandRepeatSides.Left).RepeatPeriodKnots);
    }

    [Fact]
    public void Recommend_InsufficientConfidencePreservesEverySide()
    {
        var band = new CarpetFrameBandSuggestion(8, 3, 0.9, "test",
            RepeatPeriodKnots: 4, RepeatConfidence: 0.71, RepeatSideCount: 2,
            RepeatSides: CarpetFrameBandRepeatSides.Top | CarpetFrameBandRepeatSides.Bottom);

        var recommendations = CarpetFrameBandResizeAdvisor.Recommend(band);

        Assert.All(recommendations, item => Assert.Equal(CarpetFrameSideResizeMode.Preserve, item.Mode));
    }

    [Fact]
    public void Recommend_OneSupportingSideIsNotEnoughToRepeat()
    {
        var band = new CarpetFrameBandSuggestion(8, 3, 0.9, "test",
            RepeatPeriodKnots: 4, RepeatConfidence: 0.95, RepeatSideCount: 1,
            RepeatSides: CarpetFrameBandRepeatSides.Top);

        var recommendations = CarpetFrameBandResizeAdvisor.Recommend(band);

        Assert.All(recommendations, item => Assert.Equal(CarpetFrameSideResizeMode.Preserve, item.Mode));
    }

    [Fact]
    public void Recommend_NoDetectedRepeatPreservesAllSides()
    {
        var band = new CarpetFrameBandSuggestion(8, 3, 0.9, "test");

        var recommendations = CarpetFrameBandResizeAdvisor.Recommend(band);

        Assert.All(recommendations, item => Assert.Equal(CarpetFrameSideResizeMode.Preserve, item.Mode));
    }

    private static CarpetFrameSideResizeRecommendation Get(
        IReadOnlyList<CarpetFrameSideResizeRecommendation> recommendations,
        CarpetFrameBandRepeatSides side) =>
        Assert.Single(recommendations.Where(item => item.Side == side));
}
