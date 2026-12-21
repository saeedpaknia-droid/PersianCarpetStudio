namespace PersianCarpetStudio.Core;

/// <summary>Exact palette-index symmetry scores used as structural evidence for smart resizing.</summary>
public sealed record CarpetSymmetryResult(double HorizontalPercent, double VerticalPercent);

public static class CarpetSymmetryAnalyzer
{
    public static CarpetSymmetryResult Analyze(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var grid = document.Grid;
        long horizontalMatches = 0;
        long horizontalPairs = 0;
        long verticalMatches = 0;
        long verticalPairs = 0;

        for (var y = 0; y < grid.Height; y++)
        for (var x = 0; x < grid.Width / 2; x++)
        {
            horizontalPairs++;
            if (grid.GetColorIndex(x, y) == grid.GetColorIndex(grid.Width - 1 - x, y))
                horizontalMatches++;
        }

        for (var y = 0; y < grid.Height / 2; y++)
        for (var x = 0; x < grid.Width; x++)
        {
            verticalPairs++;
            if (grid.GetColorIndex(x, y) == grid.GetColorIndex(x, grid.Height - 1 - y))
                verticalMatches++;
        }

        return new CarpetSymmetryResult(
            horizontalPairs == 0 ? 100 : horizontalMatches * 100d / horizontalPairs,
            verticalPairs == 0 ? 100 : verticalMatches * 100d / verticalPairs);
    }
}
