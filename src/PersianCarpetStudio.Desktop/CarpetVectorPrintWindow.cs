using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Prints vector toolpaths as clipped, physically scaled sheets.</summary>
public sealed class CarpetVectorPrintWindow : Window
{
    private readonly IReadOnlyList<CarpetVectorPath> _paths;
    private readonly CarpetPalette _palette;
    private readonly int _widthKnots;
    private readonly int _heightKnots;
    private readonly CarpetDensity _density;
    private readonly FlowDocumentReader _viewer = new()
    {
        ViewingMode = FlowDocumentReaderViewingMode.Page,
        IsFindEnabled = true,
        IsPrintEnabled = false,
        IsTwoPageViewEnabled = true,
        IsPageViewEnabled = true,
        Zoom = 85
    };

    private readonly ComboBox _paper = new() { Width = 90, Margin = new Thickness(4) };
    private readonly TextBox _scale = new() { Text = "100", Width = 52, Margin = new Thickness(4) };
    private readonly TextBox _overlap = new() { Text = "5", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _margin = new() { Text = "10", Width = 48, Margin = new Thickness(4) };
    private readonly CheckBox _landscape = new() { Content = "افقی", Margin = new Thickness(5) };
    private readonly CheckBox _showStarts = new() { Content = "نمایش علامت شروع مسیر", Margin = new Thickness(5) };
    private readonly CheckBox _usePaletteColors = new() { Content = "رنگ اصلی هر مسیر", IsChecked = true, Margin = new Thickness(5) };
    private readonly TextBox _lineWidth = new() { Text = "0.12", Width = 55, Margin = new Thickness(4) };

    public CarpetVectorPrintWindow(
        IReadOnlyList<CarpetVectorPath> paths,
        CarpetPalette palette,
        int widthKnots,
        int heightKnots,
        CarpetDensity density)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(density);
        if (widthKnots < 1) throw new ArgumentOutOfRangeException(nameof(widthKnots));
        if (heightKnots < 1) throw new ArgumentOutOfRangeException(nameof(heightKnots));
        if (paths.Count == 0) throw new ArgumentException("ابتدا مسیرهای برداری را بسازید.", nameof(paths));

        _paths = paths.ToArray();
        _palette = palette;
        _widthKnots = widthKnots;
        _heightKnots = heightKnots;
        _density = density;

        foreach (var path in _paths)
        {
            if ((uint)path.PaletteIndex >= (uint)_palette.Count)
                throw new ArgumentException($"مسیر دارای اندیس رنگ نامعتبر {path.PaletteIndex} است.", nameof(paths));
            if (path.Points.Any(point => point.X < 0 || point.Y < 0 ||
                point.X > widthKnots || point.Y > heightKnots))
                throw new ArgumentException("یکی از مسیرها خارج از محدودهٔ نقشه است.", nameof(paths));
        }

        Title = "چاپ برداری مسیرهای فرش";
        Width = 1120;
        Height = 820;
        MinWidth = 820;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));

        _paper.Items.Add(new ComboBoxItem { Content = "A4", Tag = "A4" });
        _paper.Items.Add(new ComboBoxItem { Content = "A3", Tag = "A3" });
        _paper.Items.Add(new ComboBoxItem { Content = "Letter", Tag = "Letter" });
        _paper.SelectedIndex = 0;

        var refresh = new Button { Content = "به‌روزرسانی پیش‌نمایش", Margin = new Thickness(4), Padding = new Thickness(9, 6, 9, 6) };
        refresh.Click += (_, _) => RefreshPreview();
        var print = new Button { Content = "چاپ / ذخیره PDF", Margin = new Thickness(4), Padding = new Thickness(9, 6, 9, 6) };
        print.Click += Print_Click;
        var close = new Button { Content = "بستن", Margin = new Thickness(4), Padding = new Thickness(9, 6, 9, 6) };
        close.Click += (_, _) => Close();

        var toolbar = new WrapPanel { Background = new SolidColorBrush(Color.FromRgb(13, 32, 56)) };
        toolbar.Children.Add(new TextBlock { Text = "کاغذ", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) });
        toolbar.Children.Add(_paper);
        toolbar.Children.Add(new TextBlock { Text = "مقیاس (%)", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) });
        toolbar.Children.Add(_scale);
        toolbar.Children.Add(new TextBlock { Text = "هم‌پوشانی mm", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) });
        toolbar.Children.Add(_overlap);
        toolbar.Children.Add(new TextBlock { Text = "حاشیه mm", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) });
        toolbar.Children.Add(_margin);
        toolbar.Children.Add(new TextBlock { Text = "ضخامت خط (گره)", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6) });
        toolbar.Children.Add(_lineWidth);
        toolbar.Children.Add(_landscape);
        toolbar.Children.Add(_showStarts);
        toolbar.Children.Add(_usePaletteColors);
        toolbar.Children.Add(refresh);
        toolbar.Children.Add(print);
        toolbar.Children.Add(close);

        var root = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        root.Children.Add(toolbar);
        root.Children.Add(_viewer);
        Content = root;
        RefreshPreview();
    }

    private CarpetPrintLayoutOptions ReadOptions()
    {
        var paper = (_paper.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        var isA3 = paper == "A3";
        var isLetter = paper == "Letter";
        if (!double.TryParse(_scale.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var scale))
            throw new ArgumentException("مقیاس چاپ باید عدد معتبر باشد.");
        if (!double.TryParse(_overlap.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var overlap))
            throw new ArgumentException("هم‌پوشانی باید عدد معتبر باشد.");
        if (!double.TryParse(_margin.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var margin))
            throw new ArgumentException("حاشیه باید عدد معتبر باشد.");

        return new CarpetPrintLayoutOptions
        {
            PaperWidthMillimeters = isA3 ? 297 : isLetter ? 215.9 : 210,
            PaperHeightMillimeters = isA3 ? 420 : isLetter ? 279.4 : 297,
            ScalePercent = scale,
            OverlapMillimeters = overlap,
            MarginMillimeters = margin,
            Landscape = _landscape.IsChecked == true
        };
    }

    private void RefreshPreview()
    {
        try
        {
            var options = ReadOptions();
            if (!double.TryParse(_lineWidth.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var lineWidth) ||
                !double.IsFinite(lineWidth) || lineWidth is < 0.01 or > 5)
                throw new ArgumentException("ضخامت خط باید عددی بین ۰٫۰۱ تا ۵ گره باشد.");

            var plan = CarpetPrintLayout.Plan(_widthKnots, _heightKnots, _density, options);
            _viewer.Document = BuildDocument(options, plan, lineWidth,
                _showStarts.IsChecked == true, _usePaletteColors.IsChecked == true);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "تنظیمات چاپ برداری نامعتبر است", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private FlowDocument BuildDocument(
        CarpetPrintLayoutOptions options,
        CarpetPrintLayoutResult plan,
        double lineWidth,
        bool showStarts,
        bool usePaletteColors)
    {
        const double pointsPerMillimeter = 72d / 25.4d;
        var paperWidth = options.Landscape ? options.PaperHeightMillimeters : options.PaperWidthMillimeters;
        var paperHeight = options.Landscape ? options.PaperWidthMillimeters : options.PaperHeightMillimeters;
        var margin = options.MarginMillimeters;
        var document = new FlowDocument
        {
            PageWidth = paperWidth * pointsPerMillimeter,
            PageHeight = paperHeight * pointsPerMillimeter,
            PagePadding = new Thickness(margin * pointsPerMillimeter),
            ColumnWidth = (paperWidth - 2 * margin) * pointsPerMillimeter,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 9,
            Background = Brushes.White
        };

        foreach (var tile in plan.Tiles)
        {
            var drawing = new DrawingGroup
            {
                ClipGeometry = new RectangleGeometry(new Rect(0, 0, tile.WidthKnots, tile.HeightKnots))
            };

            for (var pathIndex = 0; pathIndex < _paths.Count; pathIndex++)
            {
                var path = _paths[pathIndex];
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    var first = path.Points[0];
                    context.BeginFigure(
                        new Point(first.X - tile.StartX, first.Y - tile.StartY),
                        isFilled: false,
                        isClosed: path.IsClosed);
                    for (var pointIndex = 1; pointIndex < path.Points.Count; pointIndex++)
                    {
                        var point = path.Points[pointIndex];
                        context.LineTo(
                            new Point(point.X - tile.StartX, point.Y - tile.StartY),
                            isStroked: true,
                            isSmoothJoin: false);
                    }
                }
                geometry.Freeze();

                Brush pathBrush;
                if (usePaletteColors)
                {
                    var color = _palette[path.PaletteIndex];
                    pathBrush = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue));
                }
                else
                {
                    pathBrush = Brushes.Black;
                }
                var pathThickness = path.Kind == CarpetVectorPathKind.Fill ? lineWidth * 0.55 : lineWidth;
                drawing.Children.Add(new GeometryDrawing(null, new Pen(pathBrush, pathThickness), geometry));

                if (showStarts)
                {
                    var start = path.Points[0];
                    var marker = new EllipseGeometry(
                        new Point(start.X - tile.StartX, start.Y - tile.StartY),
                        Math.Max(0.08, lineWidth * 1.4),
                        Math.Max(0.08, lineWidth * 1.4));
                    drawing.Children.Add(new GeometryDrawing(Brushes.White, new Pen(Brushes.Black, lineWidth * 0.35), marker));
                }
            }

            drawing.Freeze();
            var pageHeading = new Paragraph(new Run("چاپ برداری مسیرهای فرش"))
            {
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                BreakPageBefore = tile.PageNumber > 1,
                Margin = new Thickness(0, 0, 0, 3)
            };
            document.Blocks.Add(pageHeading);
            document.Blocks.Add(new Paragraph(new Run(
                $"صفحه {tile.PageNumber} از {plan.Tiles.Count} | مسیرها: {_paths.Count:N0} | محدودهٔ گره: ستون {tile.StartX + 1} تا {tile.StartX + tile.WidthKnots}، ردیف {tile.StartY + 1} تا {tile.StartY + tile.HeightKnots}"))
            {
                FontSize = 8,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 0, 0, 5)
            });

            var imageWidth = tile.PhysicalWidthMillimeters * pointsPerMillimeter;
            var imageHeight = tile.PhysicalHeightMillimeters * pointsPerMillimeter;
            document.Blocks.Add(new BlockUIContainer(new Image
            {
                Source = new DrawingImage(drawing),
                Width = imageWidth,
                Height = imageHeight,
                Stretch = Stretch.Fill,
                SnapsToDevicePixels = true
            })
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0)
            });

            var legend = _paths
                .GroupBy(path => path.PaletteIndex)
                .OrderBy(group => group.Key)
                .Select(group => $"{group.Key}: {group.Count()} مسیر");
            document.Blocks.Add(new Paragraph(new Run(
                $"مقیاس {options.ScalePercent:0.##}% | ضخامت خط {lineWidth:0.##} گره | رنگ‌ها و تعداد مسیر: {string.Join("، ", legend)}"))
            {
                FontSize = 7,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 4, 0, 0)
            });
            document.Blocks.Add(CreateCalibrationBar());
        }

        return document;
    }

    private static BlockUIContainer CreateCalibrationBar()
    {
        const double width = 50 * 72d / 25.4d;
        var canvas = new Canvas { Width = width, Height = 20, Margin = new Thickness(0, 3, 0, 2) };
        canvas.Children.Add(new System.Windows.Shapes.Line { X1 = 0, Y1 = 4, X2 = width, Y2 = 4, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new System.Windows.Shapes.Line { X1 = 0, Y1 = 0, X2 = 0, Y2 = 8, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new System.Windows.Shapes.Line { X1 = width, Y1 = 0, X2 = width, Y2 = 8, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new TextBlock { Text = "خط‌کش کنترل مقیاس: ۵۰ میلی‌متر", FontSize = 7 });
        Canvas.SetTop(canvas.Children[^1], 9);
        return new BlockUIContainer(canvas);
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (_viewer.Document is null) return;
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            dialog.PrintDocument(((IDocumentPaginatorSource)_viewer.Document).DocumentPaginator, Title);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, exception.Message, "خطای چاپ برداری", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
