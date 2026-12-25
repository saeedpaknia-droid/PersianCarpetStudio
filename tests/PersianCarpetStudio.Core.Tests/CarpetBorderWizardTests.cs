using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetBorderWizardTests
{
    [Fact]
    public void Apply_CreatesMultiLayerFrameAndPreservesInteriorAndSource()
    {
        var source = new KnotGrid(20, 16, 0);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            source.SetColorIndex(x, y, (x + y) % 3);
        var original = source.ToArray();
        var options = new CarpetBorderWizardOptions(CarpetBorderSides.All,
        [
            new CarpetBorderWizardLayer(2, 3),
            new CarpetBorderWizardLayer(1, 4)
        ]);

        var result = CarpetBorderWizard.Apply(source, 5, options);

        Assert.Equal(3, result.GetColorIndex(0, 7));
        Assert.Equal(3, result.GetColorIndex(1, 7));
        Assert.Equal(4, result.GetColorIndex(2, 7));
        Assert.Equal(1, result.GetColorIndex(3, 7));
        Assert.Equal(2, result.GetColorIndex(10, 7));
        Assert.Equal(original, source.ToArray());
        Assert.NotSame(source, result);
    }

    [Fact]
    public void Apply_OnlyChangesSelectedSidesAndCanPreserveCorners()
    {
        var source = new KnotGrid(18, 14, 1);
        var options = new CarpetBorderWizardOptions(CarpetBorderSides.Top,
            [new CarpetBorderWizardLayer(2, 2)], PreserveCornerMotifs: true);

        var result = CarpetBorderWizard.Apply(source, 3, options);

        Assert.Equal(1, result.GetColorIndex(0, 0));
        Assert.Equal(1, result.GetColorIndex(1, 1));
        Assert.Equal(2, result.GetColorIndex(8, 0));
        Assert.Equal(2, result.GetColorIndex(8, 1));
        Assert.Equal(1, result.GetColorIndex(8, 2));
        Assert.Equal(1, result.GetColorIndex(8, 13));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public void Apply_AllSidesRespectCornerMotifPreservation(bool preserveCorners, int expectedCornerColor)
    {
        var source = new KnotGrid(18, 18, 1);
        source.SetColorIndex(0, 0, 1);
        source.SetColorIndex(8, 8, 1);

        var result = CarpetBorderWizard.Apply(source, 3,
            new CarpetBorderWizardOptions(CarpetBorderSides.All,
                [new CarpetBorderWizardLayer(2, 2)],
                PreserveCornerMotifs: preserveCorners));

        Assert.Equal(expectedCornerColor, result.GetColorIndex(0, 0));
        Assert.Equal(2, result.GetColorIndex(0, 8));
        Assert.Equal(1, source.GetColorIndex(0, 0));
    }

    [Fact]
    public void Apply_RejectsInvalidLayersAndFramesThatConsumeTheMap()
    {
        var source = new KnotGrid(10, 10);
        Assert.Throws<ArgumentException>(() => CarpetBorderWizard.Apply(source, 2,
            new CarpetBorderWizardOptions(CarpetBorderSides.All, [new CarpetBorderWizardLayer(5, 1)])));
        Assert.Throws<ArgumentException>(() => CarpetBorderWizard.Apply(source, 2,
            new CarpetBorderWizardOptions(CarpetBorderSides.Top, [new CarpetBorderWizardLayer(1, 2)])));
        Assert.Throws<ArgumentException>(() => CarpetBorderWizard.Apply(source, 2,
            new CarpetBorderWizardOptions(CarpetBorderSides.None, [new CarpetBorderWizardLayer(1, 1)])));
    }
}
