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
        Width = 1180;
        Height = 860;
        MinWidth = 820;
        MinHeight = 620;
        Background = new SolidColorBrush(Color.FromRgb(25, 29, 36));
        Foreground = Brushes.White;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        if (reference.Grid.Width != candidate.Grid.Width ||
            reference.Grid.Height != candidate.Grid.Height)
            throw new ArgumentException(
                "The two projects must have identical knot-grid dimensions. Resize both maps to the same dimensions before comparing.");

        if (!reference.Palette.ToArray().SequenceEqual(candidate.Palette.ToArray()))
            throw new ArgumentException(
                "The two projects must use the same palette colors in the same order. This prevents misleading index-based comparisons.");

        var report = CarpetResizeQualityAnalyzer.Analyze(reference.Grid, candidate.Grid);
        var root = new DockPanel { Margin = new Thickness(18) };
        var heading = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        heading.Children.Add(new TextBlock
        {
            Text = "RESIZE QUALITY REPORT",
            FontSize = 21,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112))
        });
        heading.Children.Add(new TextBlock
        {
            Text = $"Both maps: {reference.Grid.Width:N0} × {reference.Grid.Height:N0} knots  |  Exact palette-index comparison",
            Margin = new Thickness(0, 5, 0, 0),
            Foreground = Brushes.LightGray
        });
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);

        var footer = new TextBlock
        {
            Text = "Note: seam continuity compares color-boundary positions between neighboring rows or columns. It is a structural diagnostic, not an artistic-quality score. Both projects must share identical palette ordering.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.LightGray,
            Margin = new Thickness(0, 12, 0, 0)
        };
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var content = new Grid();
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        content.Children.Add(CreatePreview(reference, referenceLabel, "ORIGINAL / REFERENCE"));
        var candidatePanel = CreatePreview(candidate, candidateLabel, "RESIZED / CANDIDATE");
        Grid.SetColumn(candidatePanel, 1);
        content.Children.Add(candidatePanel);

        var metrics = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        metrics.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (var row = 0; row < 5; row++)
            metrics.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        metrics.Children.Add(Metric("Exact knot match", $"{report.ExactMatchPercent:0.00}%"));
        var border = Metric("Outer border match", $"{report.BorderExactMatchPercent:0.00}%");
        Grid.SetColumn(border, 1);
        metrics.Children.Add(border);

        var horizontal = Metric("Horizontal transitions", $"{report.ReferenceHorizontalTransitions:N0} → {report.CandidateHorizontalTransitions:N0}  (Δ {report.HorizontalTransitionDifference:N0})");
        Grid.SetRow(horizontal, 1);
        metrics.Children.Add(horizontal);
        var vertical = Metric("Vertical transitions", $"{report.ReferenceVerticalTransitions:N0} → {report.CandidateVerticalTransitions:N0}  (Δ {report.VerticalTransitionDifference:N0})");
        Grid.SetRow(vertical, 1);
        Grid.SetColumn(vertical, 1);
        metrics.Children.Add(vertical);

        var horizontalSeams = Metric("Row-to-row motif boundary continuity",
            $"{report.ReferenceHorizontalSeamContinuityPercent:0.0}% → {report.CandidateHorizontalSeamContinuityPercent:0.0}%");
        Grid.SetRow(horizontalSeams, 2);
        metrics.Children.Add(horizontalSeams);
        var verticalSeams = Metric("Column-to-column motif boundary continuity",
            $"{report.ReferenceVerticalSeamContinuityPercent:0.0}% → {report.CandidateVerticalSeamContinuityPercent:0.0}%");
        Grid.SetRow(verticalSeams, 2);
        Grid.SetColumn(verticalSeams, 1);
        metrics.Children.Add(verticalSeams);

        var colors = Metric("Used palette colors", $"{report.ReferenceUsedColors:N0} → {report.CandidateUsedColors:N0}");
        Grid.SetRow(colors, 3);
        Grid.SetColumnSpan(colors, 2);
        metrics.Children.Add(colors);

        var method = Metric("How to read", "Higher continuity means neighboring rows/columns share more boundary positions.");
        Grid.SetRow(method, 4);
        Grid.SetColumnSpan(method, 2);
        metrics.Children.Add(method);

        Grid.SetRow(metrics, 1);
        Grid.SetColumnSpan(metrics, 2);
        content.Children.Add(metrics);

        root.Children.Add(content);
        Content = root;
    }

    private static FrameworkElement CreatePreview(CarpetDocument document, string fileName, string label)
    {
        var panel = new DockPanel { Margin = new Thickness(5) };
        var title = new StackPanel { Margin = new Thickness(4, 0, 4, 6) };
        title.Children.Add(new TextBlock { Text = label, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)) });
        title.Children.Add(new TextBlock { Text = fileName, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = Brushes.LightGray });
        DockPanel.SetDock(title, Dock.Top);
        panel.Children.Add(title);
        var image = new Image
        {
            Source = CarpetRenderer.Render(document),
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(17, 20, 25)),
            Padding = new Thickness(8),
            Child = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = image
            }
        });
        return panel;
    }

    private static Border Metric(string label, string value)
    {
        var stack = new StackPanel();
        stack.Children.Add(new TextBlock { Text = label, Foreground = Brushes.LightGray, FontSize = 12 });
        stack.Children.Add(new TextBlock { Text = value, FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 0) });
        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(39, 44, 53)),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10),
            Margin = new Thickness(4),
            Child = stack
        };
    }
}
