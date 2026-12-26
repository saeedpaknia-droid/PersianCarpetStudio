using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Physical-scale, poster-tiled print preview with knot grid and color legend.</summary>
public sealed class CarpetPrintPreviewWindow : Window
{
    private readonly CarpetDocument _carpet;
    private readonly FlowDocumentReader _viewer;
    private readonly ComboBox _paper = new() { Width = 110, Margin = new Thickness(4) };
    private readonly TextBox _scale = new() { Text = "100", Width = 58, Margin = new Thickness(4) };
    private readonly TextBox _overlap = new() { Text = "5", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _marginTop = new() { Text = "10.2", Width = 42, Margin = new Thickness(3) };
    private readonly TextBox _marginBottom = new() { Text = "5", Width = 42, Margin = new Thickness(3) };
    private readonly TextBox _marginLeft = new() { Text = "5", Width = 42, Margin = new Thickness(3) };
    private readonly TextBox _marginRight = new() { Text = "5", Width = 42, Margin = new Thickness(3) };
    private readonly CheckBox _landscape = new() { Content = "افقی", Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox _grid = new() { Content = "نمایش شبکهٔ گره‌ها", IsChecked = true, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox _tenGrid = new() { Content = "نمایش شبکهٔ ضخیم", IsChecked = true, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox _majorColumns = CreateGridIntervalSelector();
    private readonly ComboBox _majorRows = CreateGridIntervalSelector();

    private static ComboBox CreateGridIntervalSelector()
    {
        var selector = new ComboBox { Width = 62, IsEditable = true, Text = "10", Margin = new Thickness(3), VerticalAlignment = VerticalAlignment.Center };
        foreach (var value in new[] { 1, 2, 5, 10, 15, 20, 25, 50, 100 })
            selector.Items.Add(value.ToString(CultureInfo.InvariantCulture));
        selector.SelectedItem = "10";
        return selector;
    }
    private readonly CheckBox _legend = new() { Content = "راهنمای کلی رنگ", IsChecked = true, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };
    private readonly CheckBox _tileLegend = new() { Content = "مصرف رنگ هر صفحه", IsChecked = true, Margin = new Thickness(6), VerticalAlignment = VerticalAlignment.Center };

    public CarpetPrintPreviewWindow(CarpetDocument carpet)
    {
        ArgumentNullException.ThrowIfNull(carpet);
        _carpet = carpet;
        Title = $"پیش‌نمایش چاپ نقشه — {carpet.Name}";
        Width = 1200;
        Height = 860;
        MinWidth = 820;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));

        _paper.Items.Add(new ComboBoxItem { Content = "A4", Tag = "A4" });
        _paper.Items.Add(new ComboBoxItem { Content = "Letter", Tag = "Letter" });
        _paper.Items.Add(new ComboBoxItem { Content = "A3", Tag = "A3" });
        _paper.SelectedIndex = 0;

        _viewer = new FlowDocumentReader
        {
            ViewingMode = FlowDocumentReaderViewingMode.Page,
            IsFindEnabled = true,
            IsPrintEnabled = false,
            IsTwoPageViewEnabled = true,
            IsPageViewEnabled = true,
            Zoom = 85,
            Background = new SolidColorBrush(Color.FromRgb(7, 20, 38))
        };

        var updateButton = new Button { Content = "به‌روزرسانی پیش‌نمایش", Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(4) };
        updateButton.Click += (_, _) => RefreshPreview();
        var advancedButton = new Button { Content = "چاپ پیشرفته / امکانات Booria", Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(4) };
        advancedButton.Click += (_, _) => new CarpetPrintAdvancedWindow(_carpet) { Owner = this }.ShowDialog();
        var printButton = new Button { Content = "چاپ / ذخیره PDF", Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(4) };
        printButton.Click += Print_Click;
        var closeButton = new Button { Content = "بستن", Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(4) };
        closeButton.Click += (_, _) => Close();

        var toolbar = new WrapPanel { Background = new SolidColorBrush(Color.FromRgb(13, 32, 56)), VerticalAlignment = VerticalAlignment.Center };
        toolbar.Children.Add(new TextBlock { Text = "کاغذ", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 4, 0, 4) });
        toolbar.Children.Add(_paper);
        toolbar.Children.Add(new TextBlock { Text = "مقیاس واقعی (%)", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 4, 0, 4) });
        toolbar.Children.Add(_scale);
        toolbar.Children.Add(new TextBlock { Text = "هم‌پوشانی (mm)", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 4, 0, 4) });
        toolbar.Children.Add(_overlap);
        AddMarginControl(toolbar, "بالا", _marginTop);
        AddMarginControl(toolbar, "پایین", _marginBottom);
        AddMarginControl(toolbar, "چپ", _marginLeft);
        AddMarginControl(toolbar, "راست", _marginRight);
        toolbar.Children.Add(_landscape);
        toolbar.Children.Add(_grid);
        toolbar.Children.Add(_tenGrid);
        toolbar.Children.Add(new TextBlock { Text = "خط ضخیم عمودی هر چند ستون؟", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 4, 0, 4) });
        toolbar.Children.Add(_majorColumns);
        toolbar.Children.Add(new TextBlock { Text = "افقی هر چند ردیف؟", Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 4, 0, 4) });
        toolbar.Children.Add(_majorRows);
        toolbar.Children.Add(_legend);
        toolbar.Children.Add(_tileLegend);
        toolbar.Children.Add(advancedButton);
        toolbar.Children.Add(updateButton);
        toolbar.Children.Add(printButton);
        toolbar.Children.Add(closeButton);

        var layout = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        layout.Children.Add(toolbar);
        layout.Children.Add(_viewer);
        Content = layout;
        RefreshPreview();
    }

    private CarpetPrintLayoutOptions ReadOptions()
    {
        var paper = (_paper.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        var scaleText = _scale.Text.Trim().Replace(',', '.');
        var overlapText = _overlap.Text.Trim().Replace(',', '.');
        if (!double.TryParse(scaleText, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale))
            throw new ArgumentException("مقیاس چاپ باید عدد معتبر باشد.");
        if (!double.TryParse(overlapText, NumberStyles.Float, CultureInfo.InvariantCulture, out var overlap))
            throw new ArgumentException("مقدار هم‌پوشانی باید عدد معتبر باشد.");
        var marginTop = ReadMargin(_marginTop, "بالا");
        var marginBottom = ReadMargin(_marginBottom, "پایین");
        var marginLeft = ReadMargin(_marginLeft, "چپ");
        var marginRight = ReadMargin(_marginRight, "راست");

        var isLetter = paper == "Letter";
        var isA3 = paper == "A3";
        return new CarpetPrintLayoutOptions
        {
            PaperWidthMillimeters = isA3 ? 297 : isLetter ? 215.9 : 210,
            PaperHeightMillimeters = isA3 ? 420 : isLetter ? 279.4 : 297,
            TopMarginMillimeters = marginTop,
            BottomMarginMillimeters = marginBottom,
            LeftMarginMillimeters = marginLeft,
            RightMarginMillimeters = marginRight,
            OverlapMillimeters = overlap,
            ScalePercent = scale,
            Landscape = _landscape.IsChecked == true
        };
    }

    private static void AddMarginControl(Panel toolbar, string label, TextBox input)
    {
        toolbar.Children.Add(new TextBlock
        {
            Text = $"حاشیه {label} (mm)",
            Foreground = Brushes.White,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(5, 4, 0, 4)
        });
        toolbar.Children.Add(input);
    }

    private static double ReadMargin(TextBox input, string label)
    {
        var text = input.Text.Trim().Replace(',', '.');
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var margin) ||
            !double.IsFinite(margin) || margin < 0)
            throw new ArgumentException($"حاشیهٔ {label} باید عددی معتبر و نامنفی باشد.");
        return margin;
    }

    private static int ReadGridInterval(ComboBox selector, string label)
    {
        var text = (selector.Text ?? string.Empty).Trim();
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var interval) ||
            interval is < 1 or > 1000)
            throw new ArgumentException($"{label} باید عددی بین ۱ تا ۱۰۰۰ گره باشد.");
        return interval;
    }
    private void RefreshPreview()
    {
        try
        {
            var options = ReadOptions();
            var plan = CarpetPrintLayout.Plan(_carpet.Grid.Width, _carpet.Grid.Height, _carpet.Density, options);
            var majorColumns = ReadGridInterval(_majorColumns, "فاصلهٔ خطوط عمودی");
            var majorRows = ReadGridInterval(_majorRows, "فاصلهٔ خطوط افقی");
            _viewer.Document = BuildDocument(_carpet, options, plan, _grid.IsChecked == true,
                _tenGrid.IsChecked == true, majorColumns, majorRows,
                _legend.IsChecked == true, _tileLegend.IsChecked == true);
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException or InvalidOperationException)
        {
            MessageBox.Show(this, exception.Message, "تنظیمات چاپ نامعتبر است", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static FlowDocument BuildDocument(
        CarpetDocument carpet,
        CarpetPrintLayoutOptions options,
        CarpetPrintLayoutResult plan,
        bool showGrid,
        bool showTenGrid,
        int majorColumnInterval,
        int majorRowInterval,
        bool showLegend,
        bool showTileLegend)
    {
        var source = CarpetRenderer.Render(carpet);
        source.Freeze();
        var paperWidthMm = options.Landscape
            ? options.PaperHeightMillimeters : options.PaperWidthMillimeters;
        var paperHeightMm = options.Landscape
            ? options.PaperWidthMillimeters : options.PaperHeightMillimeters;
        const double pointsPerMillimeter = 72d / 25.4d;
        var pageWidth = paperWidthMm * pointsPerMillimeter;
        var pageHeight = paperHeightMm * pointsPerMillimeter;
        var marginLeft = options.EffectiveLeftMarginMillimeters * pointsPerMillimeter;
        var marginTop = options.EffectiveTopMarginMillimeters * pointsPerMillimeter;
        var marginRight = options.EffectiveRightMarginMillimeters * pointsPerMillimeter;
        var marginBottom = options.EffectiveBottomMarginMillimeters * pointsPerMillimeter;
        var document = new FlowDocument
        {
            PageWidth = pageWidth,
            PageHeight = pageHeight,
            PagePadding = new Thickness(marginLeft, marginTop, marginRight, marginBottom),
            ColumnWidth = pageWidth - marginLeft - marginRight,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 9,
            Background = Brushes.White
        };

        foreach (var tile in plan.Tiles)
        {
            var crop = new CroppedBitmap(source,
                new Int32Rect(tile.StartX, tile.StartY, tile.WidthKnots, tile.HeightKnots));
            crop.Freeze();
            var drawing = new DrawingGroup();
            drawing.Children.Add(new ImageDrawing(crop,
                new Rect(0, 0, tile.WidthKnots, tile.HeightKnots)));
            if (showGrid || showTenGrid)
            {
                // Major lines use global knot coordinates so tile boundaries never reset the pattern.
                var minorGeometry = new GeometryGroup();
                var majorGeometry = new GeometryGroup();
                if (showGrid)
                {
                    var interval = (long)tile.WidthKnots * tile.HeightKnots <= 2_000_000 ? 1 : 5;
                    for (var x = 0; x <= tile.WidthKnots; x += interval)
                    {
                        if (showTenGrid && (tile.StartX + x) % majorColumnInterval == 0) continue;
                        minorGeometry.Children.Add(new LineGeometry(new Point(x, 0), new Point(x, tile.HeightKnots)));
                    }
                    for (var y = 0; y <= tile.HeightKnots; y += interval)
                    {
                        if (showTenGrid && (tile.StartY + y) % majorRowInterval == 0) continue;
                        minorGeometry.Children.Add(new LineGeometry(new Point(0, y), new Point(tile.WidthKnots, y)));
                    }
                }
                if (showTenGrid)
                {
                    var firstGlobalX = ((tile.StartX + majorColumnInterval - 1) / majorColumnInterval) * majorColumnInterval;
                    for (var globalX = firstGlobalX; globalX <= tile.StartX + tile.WidthKnots; globalX += majorColumnInterval)
                    {
                        var x = globalX - tile.StartX;
                        majorGeometry.Children.Add(new LineGeometry(new Point(x, 0), new Point(x, tile.HeightKnots)));
                    }
                    var firstGlobalY = ((tile.StartY + majorRowInterval - 1) / majorRowInterval) * majorRowInterval;
                    for (var globalY = firstGlobalY; globalY <= tile.StartY + tile.HeightKnots; globalY += majorRowInterval)
                    {
                        var y = globalY - tile.StartY;
                        majorGeometry.Children.Add(new LineGeometry(new Point(0, y), new Point(tile.WidthKnots, y)));
                    }
                }
                if (minorGeometry.Children.Count > 0)
                    drawing.Children.Add(new GeometryDrawing(null,
                        new Pen(new SolidColorBrush(Color.FromArgb(80, 35, 35, 35)), 0.035), minorGeometry));
                if (majorGeometry.Children.Count > 0)
                    drawing.Children.Add(new GeometryDrawing(null,
                        new Pen(new SolidColorBrush(Color.FromArgb(190, 15, 15, 15)), 0.12), majorGeometry));
            }
            var registration = new GeometryGroup();
            var markLength = Math.Max(2, Math.Min(tile.WidthKnots, tile.HeightKnots) * 0.015);
            AddCross(registration, 0, 0, markLength);
            AddCross(registration, tile.WidthKnots, 0, markLength);
            AddCross(registration, 0, tile.HeightKnots, markLength);
            AddCross(registration, tile.WidthKnots, tile.HeightKnots, markLength);
            drawing.Children.Add(new GeometryDrawing(null,
                new Pen(Brushes.Black, 0.12), registration));
            drawing.Children.Add(new GeometryDrawing(null,
                new Pen(Brushes.Black, 0.08),
                new RectangleGeometry(new Rect(0, 0, tile.WidthKnots, tile.HeightKnots))));
            drawing.Freeze();

            var heading = new Paragraph(new Run(carpet.Name))
            {
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 3),
                BreakPageBefore = tile.PageNumber > 1
            };
            document.Blocks.Add(heading);
            document.Blocks.Add(new Paragraph(new Run(
                $"نقشهٔ {carpet.Grid.Width:N0} × {carpet.Grid.Height:N0} گره | اندازهٔ واقعی: {carpet.Grid.Width / carpet.Density.Horizontal * 7:0.##} × {carpet.Grid.Height / carpet.Density.Vertical * 7:0.##} cm | صفحه {tile.PageNumber} از {plan.Tiles.Count} | ردیف {tile.Row}، ستون {tile.Column}"))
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

            document.Blocks.Add(new Paragraph(new Run(
                $"مقیاس: {options.ScalePercent:0.##}% | اندازهٔ قطعه: {tile.WidthKnots} × {tile.HeightKnots} گره | " +
                $"ستون‌های گره: {tile.StartX + 1} تا {tile.StartX + tile.WidthKnots} | " +
                $"ردیف‌های گره: {tile.StartY + 1} تا {tile.StartY + tile.HeightKnots} | " +
                $"شبکهٔ ضخیم: هر {majorColumnInterval} ستون و هر {majorRowInterval} ردیف | " +
                $"هم‌پوشانی: {options.OverlapMillimeters:0.##} mm"))
            {
                FontSize = 7,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 4, 0, 0)
            });

            document.Blocks.Add(CreateScaleCalibrationBar());
            if (showTileLegend)
                AddTileColorLegend(document, carpet, tile);
        }

        if (showLegend)
            AddColorLegend(document, carpet);
        return document;
    }

    private static BlockUIContainer CreateScaleCalibrationBar()
    {
        const double pointsPerMillimeter = 72d / 25.4d;
        const double barWidth = 50 * pointsPerMillimeter;
        var canvas = new Canvas
        {
            Width = barWidth,
            Height = 22,
            Margin = new Thickness(0, 3, 0, 2),
            Background = Brushes.Transparent
        };
        canvas.Children.Add(new Line
        {
            X1 = 0, Y1 = 5, X2 = barWidth, Y2 = 5,
            Stroke = Brushes.Black, StrokeThickness = 1.1
        });
        canvas.Children.Add(new Line
        {
            X1 = 0, Y1 = 1, X2 = 0, Y2 = 10,
            Stroke = Brushes.Black, StrokeThickness = 1
        });
        canvas.Children.Add(new Line
        {
            X1 = barWidth, Y1 = 1, X2 = barWidth, Y2 = 10,
            Stroke = Brushes.Black, StrokeThickness = 1
        });
        canvas.Children.Add(new TextBlock
        {
            Text = "خط‌کش کنترل مقیاس: ۵۰ میلی‌متر",
            FontSize = 7,
            Foreground = Brushes.Black
        });
        Canvas.SetTop(canvas.Children[^1], 10);
        return new BlockUIContainer(canvas) { Margin = new Thickness(0) };
    }

    private static void AddCross(GeometryGroup geometry, double x, double y, double length)
    {
        geometry.Children.Add(new LineGeometry(
            new Point(x - length, y), new Point(x + length, y)));
        geometry.Children.Add(new LineGeometry(
            new Point(x, y - length), new Point(x, y + length)));
    }

    private static void AddTileColorLegend(
        FlowDocument document,
        CarpetDocument carpet,
        CarpetPrintTile tile)
    {
        var analysis = CarpetPrintTileAnalyzer.Analyze(carpet, tile);
        document.Blocks.Add(new Paragraph(new Run(
            $"مصرف رنگ همین صفحه — {analysis.TotalKnots:N0} گره، {analysis.Colors.Count:N0} رنگ"))
        {
            FontSize = 8,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 3, 0, 2)
        });

        var table = new Table { CellSpacing = 0 };
        foreach (var width in new[] { 22d, 32d, 72d, 48d, 48d, 48d, 48d, 38d })
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        var header = new TableRow();
        foreach (var label in new[] { "رنگ", "اندیس", "جنس نخ", "تعداد گره", "مصرف g", "موجودی g", "خرید g", "درصد" })
            header.Cells.Add(new TableCell(new Paragraph(new Run(label)))
            {
                FontWeight = FontWeights.Bold,
                FontSize = 7,
                Padding = new Thickness(2)
            });
        group.Rows.Add(header);

        foreach (var usage in analysis.Colors)
        {
            var color = Color.FromArgb(usage.Color.Alpha, usage.Color.Red, usage.Color.Green, usage.Color.Blue);
            var row = new TableRow();
            row.Cells.Add(new TableCell(new Paragraph(new Run(" ")))
            {
                Background = new SolidColorBrush(color),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(0.5),
                Padding = new Thickness(2)
            });
            row.Cells.Add(new TableCell(new Paragraph(new Run(usage.PaletteIndex.ToString(CultureInfo.InvariantCulture)))));

            if (carpet.YarnProfiles.TryGetValue(usage.PaletteIndex, out var profile))
            {
                var grams = usage.KnotCount * profile.GramsPerThousandKnots / 1000d;
                var stock = YarnStockLedger.GetBalance(
                    profile.InventoryGrams, carpet.YarnStockMovements, usage.PaletteIndex);
                var purchase = Math.Max(0, grams - stock);
                row.Cells.Add(new TableCell(new Paragraph(new Run(profile.MaterialName))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(usage.KnotCount.ToString("N0", CultureInfo.InvariantCulture)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(grams.ToString("0.##", CultureInfo.InvariantCulture)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(stock.ToString("0.##", CultureInfo.InvariantCulture)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(purchase.ToString("0.##", CultureInfo.InvariantCulture)))));
            }
            else
            {
                row.Cells.Add(new TableCell(new Paragraph(new Run("بدون کالیبراسیون"))));
                row.Cells.Add(new TableCell(new Paragraph(new Run(usage.KnotCount.ToString("N0", CultureInfo.InvariantCulture)))));
                row.Cells.Add(new TableCell(new Paragraph(new Run("—"))));
                row.Cells.Add(new TableCell(new Paragraph(new Run("—"))));
                row.Cells.Add(new TableCell(new Paragraph(new Run("—"))));
            }

            row.Cells.Add(new TableCell(new Paragraph(new Run(usage.Percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"))));
            foreach (var cell in row.Cells)
            {
                cell.FontSize = 7;
                cell.Padding = new Thickness(2, 0, 2, 0);
            }
            group.Rows.Add(row);
        }
        document.Blocks.Add(table);
        if (analysis.Colors.Any(usage => !carpet.YarnProfiles.ContainsKey(usage.PaletteIndex)))
        {
            document.Blocks.Add(new Paragraph(new Run(
                "توجه: برای رنگ‌های فاقد کالیبراسیون نخ، مقدار مصرف و خرید محاسبه نشده است."))
            {
                FontSize = 7,
                Foreground = Brushes.DarkRed,
                Margin = new Thickness(0, 2, 0, 0)
            });
        }
    }

    private static void AddColorLegend(FlowDocument document, CarpetDocument carpet)
    {
        var analysis = CarpetAnalyzer.Analyze(carpet, 4096);
        var heading = new Paragraph(new Run("راهنمای رنگ و مصرف گره‌ها"))
        {
            FontSize = 15,
            FontWeight = FontWeights.Bold,
            BreakPageBefore = true
        };
        document.Blocks.Add(heading);
        document.Blocks.Add(new Paragraph(new Run(
            $"تعداد کل گره‌ها: {analysis.TotalKnots:N0} | رنگ‌های استفاده‌شده: {analysis.UsedColorCount:N0}"))
        {
            FontSize = 9
        });

        if (analysis.OmittedColorCount > 0)
        {
            document.Blocks.Add(new Paragraph(new Run(
                $"به دلیل محدودیت گزارش تفصیلی، جزئیات {analysis.OmittedColorCount:N0} رنگ نمایش داده نشد."))
            {
                Foreground = Brushes.DarkRed
            });
            return;
        }

        var table = new Table { CellSpacing = 0 };
        table.Columns.Add(new TableColumn { Width = new GridLength(35) });
        table.Columns.Add(new TableColumn { Width = new GridLength(90) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });
        table.Columns.Add(new TableColumn { Width = new GridLength(100) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        var header = new TableRow();
        foreach (var title in new[] { "رنگ", "اندیس", "تعداد گره", "درصد", "کد رنگ" })
            header.Cells.Add(new TableCell(new Paragraph(new Run(title))) { FontWeight = FontWeights.Bold });
        group.Rows.Add(header);

        foreach (var usage in analysis.Colors)
        {
            var color = Color.FromArgb(usage.Color.Alpha, usage.Color.Red, usage.Color.Green, usage.Color.Blue);
            var swatch = new TableCell(new Paragraph(new Run(" ")))
            {
                Background = new SolidColorBrush(color),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(0.5)
            };
            var row = new TableRow();
            row.Cells.Add(swatch);
            row.Cells.Add(new TableCell(new Paragraph(new Run(usage.PaletteIndex.ToString(CultureInfo.InvariantCulture)))));
            row.Cells.Add(new TableCell(new Paragraph(new Run(usage.KnotCount.ToString("N0", CultureInfo.InvariantCulture)))));
            row.Cells.Add(new TableCell(new Paragraph(new Run(usage.Percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"))));
            row.Cells.Add(new TableCell(new Paragraph(new Run($"#{usage.Color.Red:X2}{usage.Color.Green:X2}{usage.Color.Blue:X2}"))));
            group.Rows.Add(row);
        }
        document.Blocks.Add(table);
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            dialog.PrintDocument(((IDocumentPaginatorSource)_viewer.Document).DocumentPaginator, Title);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   IOException or UnauthorizedAccessException or
                                   System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this,
                $"ارسال نقشه به چاپگر یا PDF ناموفق بود.\n\n{ex.Message}",
                "خطای چاپ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
