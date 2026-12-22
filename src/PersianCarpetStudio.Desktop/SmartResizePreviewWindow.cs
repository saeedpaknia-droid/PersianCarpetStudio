using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Side-by-side nearest-neighbor preview shown before a smart resize is committed.</summary>
public sealed class SmartResizePreviewWindow : Window
{
    public bool ApplyChanges { get; private set; }
    public IReadOnlyList<CarpetFrameSideResizeRecommendation> FrameResizeSelections => _frameResizeSelections.ToArray();
    private readonly List<CarpetFrameSideResizeRecommendation> _frameResizeSelections = new();

    public SmartResizePreviewWindow(CarpetDocument original, CarpetDocument candidate, IReadOnlyList<CarpetFrameBandSuggestion>? frameBands = null, CarpetDocument? baseline = null, IReadOnlyList<CarpetFrameSideResizeRecommendation>? frameSelections = null)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(candidate);
        Title = "Smart resize preview";
        Width = 1180;
        Height = 820;
        MinWidth = 820;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(25, 29, 36));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(16) };
        var heading = new StackPanel { Margin = new Thickness(4, 0, 4, 12) };
        heading.Children.Add(new TextBlock
        {
            Text = "REVIEW SMART RESIZE BEFORE APPLYING",
            FontSize = 20,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112))
        });
        heading.Children.Add(new TextBlock
        {
            Text = $"Original: {original.Grid.Width:N0} × {original.Grid.Height:N0} knots    →    " +
                   $"New: {candidate.Grid.Width:N0} × {candidate.Grid.Height:N0} knots    |    Palette indices preserved",
            Margin = new Thickness(0, 5, 0, 0),
            Foreground = Brushes.LightGray
        });
        var preflight = CarpetResizePreflightReport.Analyze(original, candidate);
        var preflightLines = new List<string>();
        if (preflight.LostPaletteIndices.Count > 0)
            preflightLines.Add("Palette indices no longer present in the resized map: " +
                string.Join(", ", preflight.LostPaletteIndices));
        preflightLines.AddRange(preflight.RegionRisks.Where(item => item.IsAtRisk)
            .Select(item => $"{item.Name} ({item.Kind}): {item.Reason}"));
        heading.Children.Add(new TextBlock
        {
            Text = preflight.HasWarnings
                ? "RESIZE PREFLIGHT — REVIEW WARNINGS\\n" + string.Join(Environment.NewLine, preflightLines)
                : "RESIZE PREFLIGHT — no palette colors lost and no region is severely reduced.",
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = preflight.HasWarnings
                ? new SolidColorBrush(Color.FromRgb(255, 190, 120))
                : new SolidColorBrush(Color.FromRgb(150, 210, 170)),
            TextWrapping = TextWrapping.Wrap
        });

        if (baseline is not null)
        {
            var changed = CountDifferences(candidate.Grid, baseline.Grid);
            var total = (long)candidate.Grid.Width * candidate.Grid.Height;
            var percent = total == 0 ? 0 : changed * 100d / total;
            heading.Children.Add(new TextBlock
            {
                Text = $"Smart-region and frame result versus ordinary nearest-neighbor: {changed:N0} knots differ ({percent:0.00}%).",
                Margin = new Thickness(0, 4, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(190, 211, 224)),
                TextWrapping = TextWrapping.Wrap
            });
        }

        if (frameSelections is not null)
        {
            var selected = frameSelections
                .Where(item => item.Mode == CarpetFrameSideResizeMode.RepeatPattern)
                .Select(item => $"L{item.LayerIndex} {item.Side}")
                .ToArray();
            var preserved = frameSelections
                .Where(item => item.Mode == CarpetFrameSideResizeMode.Preserve)
                .Select(item => $"L{item.LayerIndex} {item.Side}")
                .ToArray();
            heading.Children.Add(new TextBlock
            {
                Text = "FRAME PLAN REVIEW — repeat requested: " +
                       (selected.Length == 0 ? "none" : string.Join(", ", selected)) +
                       "; preserve: " + (preserved.Length == 0 ? "none" : string.Join(", ", preserved)) +
                       ". Safety checks may skip a requested repeat when the target frame collapses or overlaps another layer.",
                Margin = new Thickness(0, 5, 0, 0),
                Foreground = new SolidColorBrush(Color.FromRgb(235, 205, 155)),
                TextWrapping = TextWrapping.Wrap
            });
        }

        var detectedBands = frameBands ?? Array.Empty<CarpetFrameBandSuggestion>();
        var guidance = detectedBands.Count == 0
            ? "Frame guidance: no reliable repeated frame band detected; no frame-side repetition will be applied."
            : string.Join(Environment.NewLine, detectedBands.Select(band =>
            {
                var sides = CarpetFrameBandResizeAdvisor.Recommend(band);
                var repeated = sides.Where(item => item.Mode == CarpetFrameSideResizeMode.RepeatPattern)
                    .Select(item => item.Side.ToString()).ToArray();
                var preserved = sides.Where(item => item.Mode == CarpetFrameSideResizeMode.Preserve)
                    .Select(item => item.Side.ToString()).ToArray();
                return $"Frame layer {band.LayerIndex}: repeat [{(repeated.Length == 0 ? "none" : string.Join(", ", repeated))}], " +
                       $"preserve [{(preserved.Length == 0 ? "none" : string.Join(", ", preserved))}] " +
                       $"(period {band.RepeatPeriodKnots}, confidence {band.RepeatConfidence:P0}).";
            }));
        heading.Children.Add(new TextBlock
        {
            Text = "DETECTED FRAME GUIDANCE (only checked sides are repeated in the candidate preview)\n" + guidance,
            Margin = new Thickness(0, 8, 0, 0),
            Foreground = new SolidColorBrush(Color.FromRgb(190, 211, 224)),
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 82
        });
        var sideChoices = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        sideChoices.Children.Add(new TextBlock
        {
            Text = "SELECT SIDES TO REPEAT (the next preview shows the actual knot-grid result)",
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)),
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap
        });
        foreach (var band in detectedBands)
        {
            var recommendations = CarpetFrameBandResizeAdvisor.Recommend(band);
            _frameResizeSelections.AddRange(recommendations);
            var choices = new WrapPanel();
            foreach (var recommendation in recommendations)
            {
                var choice = new CheckBox
                {
                    Content = $"{recommendation.Side}: repeat",
                    IsChecked = recommendation.Mode == CarpetFrameSideResizeMode.RepeatPattern,
                    IsEnabled = recommendation.Mode == CarpetFrameSideResizeMode.RepeatPattern,
                    Tag = recommendation,
                    Margin = new Thickness(6, 2, 12, 2),
                    Foreground = Brushes.White,
                    ToolTip = recommendation.Reason
                };
                choice.Checked += (_, _) => UpdateFrameChoice(choice, true);
                choice.Unchecked += (_, _) => UpdateFrameChoice(choice, false);
                choices.Children.Add(choice);
            }
            sideChoices.Children.Add(new GroupBox
            {
                Header = $"Frame layer {band.LayerIndex} — period {band.RepeatPeriodKnots} knots",
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(78, 91, 108)),
                Margin = new Thickness(0, 4, 0, 0),
                Padding = new Thickness(6),
                Content = choices
            });
        }
        if (detectedBands.Count == 0)
            sideChoices.Children.Add(new TextBlock
            {
                Text = "No detected frame side is safe enough to offer for repetition; the ordinary resize remains available.",
                Foreground = Brushes.LightGray,
                Margin = new Thickness(2, 4, 2, 0)
            });
        heading.Children.Add(sideChoices);
        DockPanel.SetDock(heading, Dock.Top);
        root.Children.Add(heading);

        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var cancel = new Button { Content = "Cancel", Padding = new Thickness(18, 8, 18, 8), Margin = new Thickness(6, 0, 0, 0), IsCancel = true };
        cancel.Click += (_, _) => { ApplyChanges = false; DialogResult = false; };
        var apply = new Button { Content = "Apply resize", Padding = new Thickness(18, 8, 18, 8), Margin = new Thickness(6, 0, 0, 0), IsDefault = true };
        apply.Click += (_, _) => { ApplyChanges = true; DialogResult = true; };
        toolbar.Children.Add(cancel);
        toolbar.Children.Add(apply);
        DockPanel.SetDock(toolbar, Dock.Bottom);
        root.Children.Add(toolbar);

        var content = new Grid();
        var panelCount = baseline is null ? 2 : 3;
        for (var index = 0; index < panelCount; index++)
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        content.Children.Add(CreatePanel("ORIGINAL MAP", original));
        if (baseline is not null)
        {
            var standard = CreatePanel("STANDARD NEAREST-NEIGHBOR", baseline);
            Grid.SetColumn(standard, 1);
            content.Children.Add(standard);
        }

        var after = CreatePanel("SMART RESIZE RESULT", candidate);
        Grid.SetColumn(after, baseline is null ? 1 : 2);
        content.Children.Add(after);
        root.Children.Add(content);
        Content = root;
    }

    private void UpdateFrameChoice(CheckBox choice, bool repeat)
    {
        if (choice.Tag is not CarpetFrameSideResizeRecommendation original) return;
        var index = _frameResizeSelections.FindIndex(item => item.LayerIndex == original.LayerIndex && item.Side == original.Side &&
            item.RepeatPeriodKnots == original.RepeatPeriodKnots && item.Reason == original.Reason);
        if (index < 0) return;
        _frameResizeSelections[index] = original with
        {
            Mode = repeat ? CarpetFrameSideResizeMode.RepeatPattern : CarpetFrameSideResizeMode.Preserve
        };
    }

    private static long CountDifferences(KnotGrid first, KnotGrid second)
    {
        if (first.Width != second.Width || first.Height != second.Height)
            throw new ArgumentException("Resize comparison grids must have identical dimensions.");
        long changed = 0;
        for (var y = 0; y < first.Height; y++)
        for (var x = 0; x < first.Width; x++)
            if (first.GetColorIndex(x, y) != second.GetColorIndex(x, y))
                changed++;
        return changed;
    }

    private static FrameworkElement CreatePanel(string title, CarpetDocument document)
    {
        var panel = new DockPanel { Margin = new Thickness(5) };
        var label = new TextBlock
        {
            Text = title,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(220, 184, 112)),
            Margin = new Thickness(4, 0, 4, 8)
        };
        DockPanel.SetDock(label, Dock.Top);
        panel.Children.Add(label);
        var image = new Image
        {
            Source = RenderPreview(document),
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

    private static BitmapSource RenderPreview(CarpetDocument document)
    {
        const int maxSide = 1800;
        var sourceWidth = document.Grid.Width;
        var sourceHeight = document.Grid.Height;
        var scale = Math.Min(1d, Math.Min((double)maxSide / sourceWidth, (double)maxSide / sourceHeight));
        var width = Math.Max(1, (int)Math.Round(sourceWidth * scale));
        var height = Math.Max(1, (int)Math.Round(sourceHeight * scale));
        var stride = checked(width * 4);
        var pixels = new byte[checked(stride * height)];
        var palette = document.Palette.ToArray();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var color = palette[document.Grid.GetColorIndex(
                Math.Min(sourceWidth - 1, (int)((long)x * sourceWidth / width)),
                Math.Min(sourceHeight - 1, (int)((long)y * sourceHeight / height)))];
            var offset = y * stride + x * 4;
            pixels[offset] = color.Blue;
            pixels[offset + 1] = color.Green;
            pixels[offset + 2] = color.Red;
            pixels[offset + 3] = color.Alpha;
        }
        return BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
    }
}
