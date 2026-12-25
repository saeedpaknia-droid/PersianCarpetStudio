using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Three-way review of the original, categorical baseline, and experimental ONNX output.</summary>
public sealed class AiReconstructionPreviewWindow : Window
{
    public bool ApplyChanges { get; private set; }

    public AiReconstructionPreviewWindow(
        CarpetDocument original,
        CarpetDocument nearestNeighbor,
        CarpetDocument aiCandidate,
        OnnxCarpetReconstructionReport report)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(nearestNeighbor);
        ArgumentNullException.ThrowIfNull(aiCandidate);
        ArgumentNullException.ThrowIfNull(report);

        if (nearestNeighbor.Grid.Width != aiCandidate.Grid.Width ||
            nearestNeighbor.Grid.Height != aiCandidate.Grid.Height ||
            !nearestNeighbor.Palette.ToArray().SequenceEqual(aiCandidate.Palette.ToArray()))
        {
            throw new ArgumentException("نامزد هوش مصنوعی و روش نزدیک‌ترین همسایه باید ابعاد و پالت دقیقاً یکسان داشته باشند.");
        }

        Title = "پیش‌نمایش آزمایشی بازسازی هوشمند";
        Width = 1440;
        Height = 920;
        MinWidth = 900;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(16), FlowDirection = FlowDirection.RightToLeft };
        var heading = new StackPanel { Margin = new Thickness(4, 0, 4, 12) };
        heading.Children.Add(new TextBlock
        {
            Text = "پیش از اعمال، نتیجهٔ هوش مصنوعی را بازبینی کنید",
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112))
        });
        heading.Children.Add(new TextBlock
        {
            Text = $"Original: {original.Grid.Width:N0} × {original.Grid.Height:N0} knots  →  " +
                   $"Target: {aiCandidate.Grid.Width:N0} × {aiCandidate.Grid.Height:N0} knots  |  " +
                   $"شناسه‌های پالت و رنگ‌های RGBA بدون تغییر حفظ می‌شوند.",
            Margin = new Thickness(0, 5, 0, 0),
            Foreground = Brushes.LightGray,
            TextWrapping = TextWrapping.Wrap
        });

        var baselineDifferences = CountDifferences(nearestNeighbor.Grid, aiCandidate.Grid);
        var total = (long)aiCandidate.Grid.Width * aiCandidate.Grid.Height;
        var changedPercent = total == 0 ? 0 : baselineDifferences * 100d / total;
        heading.Children.Add(new TextBlock
        {
            Text = $"AI vs nearest-neighbor: {baselineDifferences:N0} knots differ ({changedPercent:0.00}%). " +
                   $"Colors used: {report.UsedPaletteColorCount}/{report.PaletteSize}. " +
                   $"Regions: {report.PreservedRegionCount}; yarn profiles: {report.PreservedYarnProfileCount}; " +
                   $"stock movements: {report.PreservedStockMovementCount}.",
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = new SolidColorBrush(Color.FromRgb(190, 211, 224)),
            TextWrapping = TextWrapping.Wrap
        });

        var preflight = CarpetResizePreflightReport.Analyze(original, aiCandidate);
        var warnings = new List<string>();
        if (preflight.LostPaletteColorCount > 0)
        {
            const int maximumDisplayedLostIndices = 64;
            var displayedIndices = preflight.LostPaletteIndices
                .Take(maximumDisplayedLostIndices)
                .ToArray();
            var additionalHiddenCount = preflight.LostPaletteColorCount - displayedIndices.Length;
            warnings.Add(
                $"Palette entries not used in the AI result: {preflight.LostPaletteColorCount:N0} total; " +
                $"showing {displayedIndices.Length:N0} indices" +
                (additionalHiddenCount > 0 ? $" ({additionalHiddenCount:N0} not shown)" : "") +
                (displayedIndices.Length > 0 ? ": " + string.Join(", ", displayedIndices) : "."));
        }
        warnings.AddRange(preflight.RegionRisks.Where(item => item.IsAtRisk)
            .Select(item => $"{item.Name} ({item.Kind}): {item.Reason}"));
        heading.Children.Add(new TextBlock
        {
            Text = preflight.HasWarnings
                ? "PREFLIGHT — REVIEW WARNINGS\n" + string.Join(Environment.NewLine, warnings)
                : "PREFLIGHT — no source palette entries lost and no severe region reductions detected.",
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = preflight.HasWarnings
                ? new SolidColorBrush(Color.FromRgb(255, 190, 120))
                : new SolidColorBrush(Color.FromRgb(150, 210, 170)),
            TextWrapping = TextWrapping.Wrap
        });

        if (report.PreservationNotes.Count > 0)
        {
            heading.Children.Add(new TextBlock
            {
                Text = "بازبینی اطلاعات پروژه\n" + string.Join(Environment.NewLine, report.PreservationNotes),
                Margin = new Thickness(0, 6, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(240, 196, 128)),
                TextWrapping = TextWrapping.Wrap
            });
        }

        heading.Children.Add(new TextBlock
        {
            Text = $"شناسهٔ SHA-256 مدل: {report.ModelSha256}",
            Margin = new Thickness(0, 5, 0, 0),
            Foreground = Brushes.LightGray,
            FontSize = 11
        });
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var cancel = new Button
        {
            Content = "انصراف",
            Padding = new Thickness(18, 8, 18, 8),
            Margin = new Thickness(6, 0, 0, 0),
            Isانصراف = true
        };
        cancel.Click += (_, _) => { ApplyChanges = false; DialogResult = false; };
        var apply = new Button
        {
            Content = "اعمال نتیجهٔ هوش مصنوعی",
            Padding = new Thickness(18, 8, 18, 8),
            Margin = new Thickness(6, 0, 0, 0),
            IsDefault = true
        };
        apply.Click += (_, _) => { ApplyChanges = true; DialogResult = true; };
        actions.Children.Add(cancel);
        actions.Children.Add(apply);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var comparison = new Grid { FlowDirection = FlowDirection.LeftToRight };
        for (var index = 0; index < 3; index++)
            comparison.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        comparison.Children.Add(CreatePanel("نقشهٔ اصلی", original));
        var baselinePanel = CreatePanel("مبنای نزدیک‌ترین همسایه", nearestNeighbor);
        Grid.SetColumn(baselinePanel, 1);
        comparison.Children.Add(baselinePanel);
        var aiPanel = CreatePanel("نتیجهٔ آزمایشی هوش مصنوعی", aiCandidate);
        Grid.SetColumn(aiPanel, 2);
        comparison.Children.Add(aiPanel);
        root.Children.Add(comparison);
        Content = root;
    }

    private static long CountDifferences(KnotGrid first, KnotGrid second)
    {
        long changed = 0;
        for (var y = 0; y < first.Height; y++)
        for (var x = 0; x < first.Width; x++)
            if (first.GetColorIndex(x, y) != second.GetColorIndex(x, y))
                changed++;
        return changed;
    }

    private static FrameworkElement CreatePanel(string title, CarpetDocument document)
    {
        var panel = new DockPanel { Margin = new Thickness(5), FlowDirection = FlowDirection.RightToLeft };
        var label = new TextBlock
        {
            Text = $"{title}\n{document.Grid.Width:N0} × {document.Grid.Height:N0}",
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)),
            Margin = new Thickness(4, 0, 4, 8),
            TextWrapping = TextWrapping.Wrap
        };
        DockPanel.SetDock(label, Dock.Top);
        panel.Children.Add(label);

        var image = new Image
        {
            Source = CarpetRenderer.Render(document),
            Stretch = Stretch.Uniform,
            SnapsToDevicePixels = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(13, 32, 56)),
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
}
