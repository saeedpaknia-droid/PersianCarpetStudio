using PersianCarpetStudio.Core;
using Xunit;

namespace PersianCarpetStudio.Core.Tests;

public sealed class CarpetSelectionClipboardTests
{
    [Fact]
    public void Copy_CreatesIndependentIndexedPatch()
    {
        var source = new KnotGrid(4, 3);
        source.SetColorIndex(1, 1, 2);
        source.SetColorIndex(2, 1, 1);
        var selection = KnotSelection.FromDrag(source, 1, 1, 2, 1);

        var patch = CarpetSelectionClipboard.Copy(source, selection);
        source.SetColorIndex(1, 1, 0);

        Assert.Equal(2, patch.Width);
        Assert.Equal(1, patch.Height);
        Assert.Equal(2, patch.GetColorIndex(0, 0));
        Assert.Equal(1, patch.GetColorIndex(1, 0));
    }

    [Fact]
    public void Transform_CanMirrorAndRotateNonSquareSelection()
    {
        var patch = new KnotGrid(2, 3);
        patch.SetColorIndex(0, 0, 0);
        patch.SetColorIndex(1, 0, 1);
        patch.SetColorIndex(0, 1, 2);
        patch.SetColorIndex(1, 1, 3);
        patch.SetColorIndex(0, 2, 4);
        patch.SetColorIndex(1, 2, 5);

        var transformed = CarpetSelectionClipboard.Transform(patch,
            mirrorHorizontal: true, clockwiseDegrees: 90);

        Assert.Equal(3, transformed.Width);
        Assert.Equal(2, transformed.Height);
        Assert.Equal(new[] { 5, 3, 1, 4, 2, 0 }, transformed.ToArray());
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, patch.ToArray());
    }

    [Fact]
    public void Transform_RejectsUnsupportedRotation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSelectionClipboard.Transform(new KnotGrid(2, 2), clockwiseDegrees: 45));
    }

    [Fact]
    public void Paste_CopiesExactIndicesAndLeavesSourceMapsUnchanged()
    {
        var destination = new KnotGrid(5, 4, 0);
        var patch = new KnotGrid(2, 2);
        patch.SetColorIndex(0, 0, 1);
        patch.SetColorIndex(1, 0, 2);
        patch.SetColorIndex(0, 1, 2);
        patch.SetColorIndex(1, 1, 1);

        var result = CarpetSelectionClipboard.Paste(destination, patch, 3,
            new CarpetSelectionPasteOptions(2, 1));

        Assert.Equal(4, result.ChangedKnotCount);
        Assert.Equal(4, result.PastedKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(2, 1));
        Assert.Equal(2, result.Grid.GetColorIndex(3, 1));
        Assert.Equal(0, destination.GetColorIndex(2, 1));
        Assert.Equal(1, patch.GetColorIndex(0, 0));
    }

    [Fact]
    public void Paste_SupportsColorKeyTransparencyAndReportsSkippedKnots()
    {
        var destination = new KnotGrid(3, 2, 2);
        var patch = new KnotGrid(2, 2);
        patch.SetColorIndex(0, 0, 1);
        patch.SetColorIndex(1, 0, 0);
        patch.SetColorIndex(0, 1, 0);
        patch.SetColorIndex(1, 1, 1);

        var result = CarpetSelectionClipboard.Paste(destination, patch, 3,
            new CarpetSelectionPasteOptions(0, 0, TransparentPaletteIndex: 0));

        Assert.Equal(2, result.ChangedKnotCount);
        Assert.Equal(2, result.PastedKnotCount);
        Assert.Equal(2, result.TransparentKnotCount);
        Assert.Equal(1, result.Grid.GetColorIndex(0, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(1, 0));
        Assert.Equal(2, result.Grid.GetColorIndex(0, 1));
        Assert.Equal(1, result.Grid.GetColorIndex(1, 1));
    }

    [Fact]
    public void Paste_RequiresFullFitUnlessClippingIsEnabled()
    {
        var destination = new KnotGrid(3, 2);
        var patch = new KnotGrid(2, 2, 1);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CarpetSelectionClipboard.Paste(destination, patch, 2,
                new CarpetSelectionPasteOptions(2, 0)));

        var clipped = CarpetSelectionClipboard.Paste(destination, patch, 2,
            new CarpetSelectionPasteOptions(2, 0, ClipToBounds: true));

        Assert.Equal(2, clipped.PastedKnotCount);
        Assert.Equal(2, clipped.ClippedKnotCount);
        Assert.Equal(1, clipped.Grid.GetColorIndex(2, 0));
        Assert.Equal(1, clipped.Grid.GetColorIndex(2, 1));
    }

    [Fact]
    public void Paste_RejectsPaletteIndicesOutsideActivePalette()
    {
        var destination = new KnotGrid(2, 2);
        var patch = new KnotGrid(1, 1, 3);

        Assert.Throws<ArgumentException>(() =>
            CarpetSelectionClipboard.Paste(destination, patch, 3,
                new CarpetSelectionPasteOptions(0, 0)));
    }
}
