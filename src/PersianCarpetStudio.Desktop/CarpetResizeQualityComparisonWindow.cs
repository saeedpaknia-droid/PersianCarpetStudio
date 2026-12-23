using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Side-by-side visual and structural comparison of two saved carpet projects.</summary>
public sealed class CarpetResizeQualityComparisonWindow : Window
{
    public CarpetResizeQualityComparisonWindow(
        CarpetDocument reference, CarpetDocument candidate,
        string referenceLabel, string candidateLabel)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(candidate);
        Title = "Carpet resize quality comparison";
        Width = 1180; Height = 860; MinWidth = 820; MinHeight = 620;
        Background = new SolidColorBrush(Color.FromRgb(25, 29, 36));
        Foreground = Brushes.White;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        if (reference.Grid.Width != candidate.Grid.Width || reference.Grid.Height != candidate.Grid.Height)
            throw new ArgumentException("The two projects must have identical knot-grid dimensions. Resize both maps to the same dimensions before comparing.");
        if (!reference.Palette.ToArray().SequenceEqual(candidate.Palette.ToArray()))
            throw new ArgumentException("The two projects must use the same palette colors in the same order.");

        // Automatically inferred regions are shown as review-only proposals. Saved regions remain
        // authoritative; identical proposals are not duplicated in the report.
        var suggestions = CarpetRegionDetector.Suggest(reference)
            .Where(suggestion => !reference.Regions.Any(saved =>
                saved.Name == suggestion.Region.Name && saved.Kind == suggestion.Region.Kind &&
                saved.X == suggestion.Region.X && saved.Y == suggestion.Region.Y &&
                saved.Width == suggestion.Region.Width && saved.Height == suggestion.Region.Height))
            .ToArray();
        var suggestedKeys = suggestions.Select(s => (
            s.Region.Name, s.Region.Kind, s.Region.X, s.Region.Y, s.Region.Width, s.Region.Height)).ToHashSet();
        var regionsForReport = reference.Regions.Concat(suggestions.Select(s => s.Region));
        var report = CarpetResizeQualityAnalyzer.Analyze(reference.Grid, candidate.Grid, 1, regionsForReport);
        var root = new DockPanel { Margin = new Thickness(18) };
        var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        heading.Children.Add(new TextBlock { Text = "RESIZE QUALITY REPORT", FontSize = 21, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)) });
        heading.Children.Add(new TextBlock { Text = $"Both maps: {reference.Grid.Width:N0} × {reference.Grid.Height:N0} knots | Exact palette-index comparison", Margin = new Thickness(0, 5, 0, 0), Foreground = Brushes.LightGray });
        DockPanel.SetDock(heading, Dock.Top); root.Children.Add(heading);

        var footer = new TextBlock { Text = "Regional scores compare identical knot coordinates in each map. Boundary continuity is a structural diagnostic, not an artistic-quality score. Suggested regions should be visually reviewed.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.LightGray, Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);

        var content = new Grid();
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.Children.Add(CreatePreview(reference, referenceLabel, "ORIGINAL / REFERENCE"));
        var candidatePanel = CreatePreview(candidate, candidateLabel, "RESIZED / CANDIDATE");
        Grid.SetColumn(candidatePanel, 1); content.Children.Add(candidatePanel);

        var metrics = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var row = 0; row < 5; row++) metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddMetric(metrics, 0, 0, "Exact knot match", $"{report.ExactMatchPercent:0.00}%");
        AddMetric(metrics, 0, 1, "Outer border match", $"{report.BorderExactMatchPercent:0.00}%");
        AddMetric(metrics, 1, 0, "Horizontal transitions", $"{report.ReferenceHorizontalTransitions:N0} → {report.CandidateHorizontalTransitions:N0} (Δ {report.HorizontalTransitionDifference:N0})");
        AddMetric(metrics, 1, 1, "Vertical transitions", $"{report.ReferenceVerticalTransitions:N0} → {report.CandidateVerticalTransitions:N0} (Δ {report.VerticalTransitionDifference:N0})");
        AddMetric(metrics, 2, 0, "Row-to-row boundary continuity", $"{report.ReferenceHorizontalSeamContinuityPercent:0.0}% → {report.CandidateHorizontalSeamContinuityPercent:0.0}%");
        AddMetric(metrics, 2, 1, "Column-to-column boundary continuity", $"{report.ReferenceVerticalSeamContinuityPercent:0.0}% → {report.CandidateVerticalSeamContinuityPercent:0.0}%");
        AddMetric(metrics, 3, 0, "Used palette colors", $"{report.ReferenceUsedColors:N0} → {report.CandidateUsedColors:N0}", 2);

        var regionalPanel = new StackPanel { Margin = new Thickness(4) };
        regionalPanel.Children.Add(new TextBlock { Text = "REGIONAL QUALITY", Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)), FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 8, 2, 4) });
        if (report.RegionMetrics.Count == 0)
            regionalPanel.Children.Add(new TextBlock { Text = "No saved semantic regions. Add or accept region suggestions to enable this breakdown.", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap });
        foreach (var region in report.RegionMetrics)
        {
            var key = (region.Name, region.Kind, region.X, region.Y, region.Width, region.Height);
            var isSuggested = suggestedKeys.Contains(key);
            var prefix = isSuggested ? "SUGGESTED — REVIEW: " : "SAVED REGION: ";
            regionalPanel.Children.Add(new TextBlock
            {
                Text = $"{prefix}{region.Name} ({region.Kind}) — exact match {region.ExactMatchPercent:0.0}% | H transitions {region.ReferenceHorizontalTransitions:N0} → {region.CandidateHorizontalTransitions:N0} | V transitions {region.ReferenceVerticalTransitions:N0} → {region.CandidateVerticalTransitions:N0}",
                Foreground = isSuggested ? new SolidColorBrush(Color.FromRgb(230, 190, 115)) : Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(2, 3, 2, 3)
            });
            if (isSuggested)
            {
                var suggestion = suggestions.First(s => s.Region.Name == region.Name &&
                    s.Region.Kind == region.Kind && s.Region.X == region.X && s.Region.Y == region.Y &&
                    s.Region.Width == region.Width && s.Region.Height == region.Height);
                regionalPanel.Children.Add(new TextBlock
                {
                    Text = $"Heuristic confidence: {suggestion.Confidence:P0}. {suggestion.Evidence}",
                    Foreground = Brushes.LightGray,
                    FontSize = 11,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(12, 0, 2, 5)
                });
            }
        }
        Grid.SetRow(regionalPanel, 4); Grid.SetColumnSpan(regionalPanel, 2); metrics.Children.Add(regionalPanel);
        Grid.SetRow(metrics, 1); Grid.SetColumnSpan(metrics, 2); content.Children.Add(metrics);
        root.Children.Add(content); Content = root;
    }

    private static void AddMetric(Grid grid, int row, int column, string label, string value, int columnSpan = 1)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, Foreground = Brushes.LightGray, FontSize = 12 });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 0) });
        var border = new Border { Background = new SolidColorBrush(Color.FromRgb(39, 44, 53)), CornerRadius = new CornerRadius(6), Padding = new Thickness(10), Margin = new Thickness(4), Child = stack };
        Grid.SetRow(border, row); Grid.SetColumn(border, column); Grid.SetColumnSpan(border, columnSpan); grid.Children.Add(border);
    }

    private static FrameworkElement CreatePreview(CarpetDocument document, string fileName, string label)
    {
        var panel = new DockPanel { Margin = new Thickness(5) };
        var title = new StackPanel { Margin = new Thickness(4, 0, 4, 6) };
        title.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)) });
        title.Children.Add(new TextBlock { Text = fileName, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Brushes.LightGray });
        DockPanel.SetDock(title, Dock.Top); panel.Children.Add(title);
        var image = new Image { Source = CarpetRenderer.Render(document), Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(17, 20, 25)), Padding = new Thickness(8), Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = image } });
        return panel;
    }
}
