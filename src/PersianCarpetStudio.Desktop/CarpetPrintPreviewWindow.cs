using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Paginated print preview for a carpet map, with poster-style tiled pages.</summary>
public sealed class CarpetPrintPreviewWindow : Window
{
    private readonly FlowDocument _document;

    public CarpetPrintPreviewWindow(CarpetDocument carpet)
    {
        ArgumentNullException.ThrowIfNull(carpet);
        Title = $"پیش‌نمایش چاپ — {carpet.Name}";
        Width = 1120;
        Height = 820;
        MinWidth = 760;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));

        _document = BuildDocument(carpet);
        var viewer = new FlowDocumentReader
        {
            FlowDirection = FlowDirection.RightToLeft,
            Document = _document,
            ViewingMode = FlowDocumentReaderViewingMode.Page,
            IsFindEnabled = true,
            IsPrintEnabled = false,
            IsTwoPageViewEnabled = true,
            IsPageViewEnabled = true,
            Zoom = 85,
            Background = new SolidColorBrush(Color.FromRgb(7, 20, 38))
        };

        var printButton = new Button
        {
            Content = "چاپ / ذخیره به‌صورت PDF",
            Padding = new Thickness(16, 8, 16, 8),
            Margin = new Thickness(8),
            MinWidth = 150
        };
        printButton.Click += Print_Click;
        var closeButton = new Button
        {
            Content = "بستن",
            Padding = new Thickness(16, 8, 16, 8),
            Margin = new Thickness(8)
        };
        closeButton.Click += (_, _) => Close();

        var toolbar = new DockPanel { LastChildFill = false, FlowDirection = FlowDirection.RightToLeft, Background = new SolidColorBrush(Color.FromRgb(13, 32, 56)) };
        DockPanel.SetDock(closeButton, Dock.Right);
        toolbar.Children.Add(closeButton);
        toolbar.Children.Add(printButton);

        var layout = new DockPanel { FlowDirection = FlowDirection.RightToLeft };
        DockPanel.SetDock(toolbar, Dock.Top);
        layout.Children.Add(toolbar);
        layout.Children.Add(viewer);
        Content = layout;
    }

    private static FlowDocument BuildDocument(CarpetDocument carpet)
    {
        var source = CarpetRenderer.Render(carpet);
        const int tileWidth = 1500;
        const int tileHeight = 1900;
        const double pageWidth = 816;
        const double pageHeight = 1056;
        const double imageWidth = 720;
        const double imageHeight = 900;

        var columns = Math.Max(1, (int)Math.Ceiling(source.PixelWidth / (double)tileWidth));
        var rows = Math.Max(1, (int)Math.Ceiling(source.PixelHeight / (double)tileHeight));
        var pageCount = columns * rows;
        var document = new FlowDocument
        {
            PageWidth = pageWidth,
            PageHeight = pageHeight,
            PagePadding = new Thickness(42),
            ColumnWidth = pageWidth - 84,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            Background = Brushes.White
        };

        var pageNumber = 0;
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
        {
            pageNumber++;
            var x = column * tileWidth;
            var y = row * tileHeight;
            var width = Math.Min(tileWidth, source.PixelWidth - x);
            var height = Math.Min(tileHeight, source.PixelHeight - y);
            var crop = new CroppedBitmap(source, new Int32Rect(x, y, width, height));

            var heading = new Paragraph(new Run(carpet.Name))
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 5),
                BreakPageBefore = pageNumber > 1
            };
            document.Blocks.Add(heading);
            document.Blocks.Add(new Paragraph(new Run(
                $"نقشهٔ فرش: {carpet.Grid.Width:N0} × {carpet.Grid.Height:N0} گره    " +
                $"بخش {row + 1},{column + 1} — صفحهٔ {pageNumber} از {pageCount}"))
            {
                FontSize = 9,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 0, 0, 10)
            });

            var image = new Image
            {
                Source = crop,
                Width = imageWidth,
                Height = imageHeight,
                Stretch = Stretch.Uniform,
                SnapsToDevicePixels = true
            };
            document.Blocks.Add(new BlockUIContainer(image)
            {
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0)
            });
            document.Blocks.Add(new Paragraph(new Run(
                $"بخش {pageNumber}/{pageCount} • ابعاد اصلی نقشه: {source.PixelWidth:N0} × {source.PixelHeight:N0} پیکسل"))
            {
                FontSize = 8,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 6, 0, 0)
            });
        }

        return document;
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            dialog.PrintDocument(((IDocumentPaginatorSource)_document).DocumentPaginator, Title);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or
                                   IOException or UnauthorizedAccessException or
                                   System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this,
                $"ارسال صفحه‌های فرش به چاپگر یا PDF انتخاب‌شده انجام نشد.\n\n{ex.Message}",
                "خطا در چاپ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
