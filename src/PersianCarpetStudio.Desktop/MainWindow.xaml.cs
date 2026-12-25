using Microsoft.Win32;
using PersianCarpetStudio.Application;
using PersianCarpetStudio.Core;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace PersianCarpetStudio.Desktop;

public partial class MainWindow : Window
{
    private CarpetDocument? _currentDocument;
    private KnotEditHistory? _history;
    private int _selectedColorIndex;
    private bool _pencilEnabled = true;
    private bool _fillEnabled;
    private bool _selectionEnabled;
    private bool _eyedropperEnabled;
    private Point? _selectionStart;
    private KnotSelection? _selection;
    private KnotGrid? _selectionClipboard;
    private int _clipboardX;
    private int _clipboardY;
    private string? _currentProjectPath;
    private readonly ScaleTransform _zoomTransform = new(1, 1);
    private int _renderRequestId;
    private CancellationTokenSource? _renderCancellation;
    private readonly List<CarpetRegion> _regions = new();
    private IReadOnlyList<CarpetRegionSuggestion> _regionSuggestions = Array.Empty<CarpetRegionSuggestion>();
    private int _activeRegionDragIndex = -1;
    private string _activeRegionDragHandle = "";
    private Point _regionDragStart;
    private CarpetRegion? _regionDragOriginal;
    private readonly Dictionary<int, YarnMaterialProfile> _yarnProfiles = new();
    private readonly DispatcherTimer _thumbnailRefreshTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public MainWindow()
    {
        InitializeComponent();
        CarpetPreview.LayoutTransform = _zoomTransform;
        SelectionOverlay.LayoutTransform = _zoomTransform;
        RegionOverlay.LayoutTransform = _zoomTransform;
        _thumbnailRefreshTimer.Tick += (_, _) =>
        {
            _thumbnailRefreshTimer.Stop();
            if (_currentDocument is not null)
                Carpet3DThumbnailHost.Content = CarpetMini3DPreview.Create(_currentDocument);
        };
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox) return;
        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            switch (e.Key)
            {
                case Key.C: CopySelection_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.X: CutSelection_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.V: PasteSelection_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.Z: Undo_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.Y: Redo_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.D0: case Key.NumPad0: FitMap_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.OemPlus: case Key.Add: ZoomIn_Click(this, new RoutedEventArgs()); e.Handled = true; return;
                case Key.OemMinus: case Key.Subtract: ZoomOut_Click(this, new RoutedEventArgs()); e.Handled = true; return;
            }
        }

        if (_currentDocument is null) return;

        // Alt+Shift+Arrow moves the selected semantic region by one knot.
        if (Keyboard.Modifiers == (ModifierKeys.Alt | ModifierKeys.Shift) &&
            RegionListBox.SelectedIndex >= 0)
        {
            var regionIndex = RegionListBox.SelectedIndex;
            var region = _regions[regionIndex];
            var (regionDx, regionDy) = e.Key switch
            {
                Key.Left => (-1, 0),
                Key.Right => (1, 0),
                Key.Up => (0, -1),
                Key.Down => (0, 1),
                _ => (0, 0)
            };
            if (regionDx != 0 || regionDy != 0)
            {
                var nextX = Math.Clamp(region.X + regionDx, 0, _currentDocument.Grid.Width - region.Width);
                var nextY = Math.Clamp(region.Y + regionDy, 0, _currentDocument.Grid.Height - region.Height);
                if (nextX != region.X || nextY != region.Y)
                {
                    _regions[regionIndex] = new CarpetRegion(region.Name, region.Kind, nextX, nextY,
                        region.Width, region.Height, region.ResizePolicy);
                    RenderRegions();
                    RegionListBox.SelectedIndex = regionIndex;
                    RefreshProperties();
                    StatusText.Text = $"Moved region '{region.Name}' to ({nextX}, {nextY}). Save project to keep the change.";
                }
                else
                {
                    StatusText.Text = "The selected region is already at that map boundary.";
                }
                e.Handled = true;
            }
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Alt) == 0 || _selection is null || _history is null)
            return;

        var (dx, dy) = e.Key switch
        {
            Key.Left => (-1, 0),
            Key.Right => (1, 0),
            Key.Up => (0, -1),
            Key.Down => (0, 1),
            _ => (0, 0)
        };
        if (dx == 0 && dy == 0) return;

        var destinationX = _selection.Left + dx;
        var destinationY = _selection.Top + dy;
        try
        {
            var changed = _history.MoveSelection(_selection, destinationX, destinationY);
            _selection = KnotSelection.FromDrag(_currentDocument.Grid, destinationX, destinationY,
                destinationX + _selection.Width - 1, destinationY + _selection.Height - 1);
            _selectionStart = new Point(_selection.Left, _selection.Top);
            UpdateSelectionPreview(_selection.Right, _selection.Bottom);
            RenderPreview();
            StatusText.Text = $"Moved selection by ({dx}, {dy}) knot(s); {changed:N0} knots changed. Ctrl+Z reverses the move.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Move selection failed", ex);
        }
        e.Handled = true;
    }

    private void OpenImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open a carpet map image",
            Filter = "Carpet map images (*.bmp;*.png)|*.bmp;*.png|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var imported = CarpetImageImporter.Load(dialog.FileName);
            SetDocument(imported);
            _currentProjectPath = null;
            StatusText.Text = $"Imported {dialog.SafeFileName}; exact decoded RGBA colors retained.";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidOperationException or FormatException or System.Runtime.InteropServices.COMException or OutOfMemoryException)
        {
            ShowError("Import failed", ex);
        }
    }

    private async void OpenProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Persian Carpet Studio (*.pcstudio)|*.pcstudio|JSON files (*.json)|*.json", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var document = await CarpetProjectFile.LoadAsync(dialog.FileName);
            SetDocument(document);
            _currentProjectPath = dialog.FileName;
            StatusText.Text = $"Opened project: {dialog.SafeFileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException or NotSupportedException or System.Text.Json.JsonException)
        {
            ShowError("Open project failed", ex);
        }
    }

    private async void SaveProject_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var dialog = new SaveFileDialog
        {
            Filter = "Persian Carpet Studio (*.pcstudio)|*.pcstudio",
            DefaultExt = ".pcstudio",
            FileName = _currentProjectPath is null ? _currentDocument.Name + ".pcstudio" : Path.GetFileName(_currentProjectPath)
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var documentToSave = new CarpetDocument(_currentDocument.Name, _currentDocument.Grid,
                _currentDocument.Palette, _currentDocument.Density, _regions, _yarnProfiles,
                _currentDocument.YarnStockMovements);
            await CarpetProjectFile.SaveAsync(documentToSave, dialog.FileName);
            _currentDocument = documentToSave;
            _currentProjectPath = dialog.FileName;
            StatusText.Text = $"Saved: {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            ShowError("Save failed", ex);
        }
    }

    private void ExportImage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var dialog = new SaveFileDialog
        {
            Filter = "PNG image (*.png)|*.png|BMP image (*.bmp)|*.bmp",
            DefaultExt = ".png",
            FileName = _currentDocument.Name + ".png"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var isBitmap = Path.GetExtension(dialog.FileName).Equals(".bmp", StringComparison.OrdinalIgnoreCase);
            BitmapSource exportSource = isBitmap
                ? CreateIndexedBitmapSource(_currentDocument)
                : CarpetRenderer.Render(_currentDocument);
            BitmapEncoder encoder = isBitmap ? new BmpBitmapEncoder() : new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(exportSource));
            using var stream = File.Create(dialog.FileName);
            encoder.Save(stream);
            StatusText.Text = isBitmap
                ? $"Exported indexed-color BMP with {_currentDocument.Palette.Count} palette entries: {dialog.FileName}"
                : $"Exported pixel grid PNG: {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ShowError("Export failed", ex);
        }
    }

    private static BitmapSource CreateIndexedBitmapSource(CarpetDocument document)
    {
        if (document.Palette.Count is < 1 or > 256)
            throw new InvalidOperationException("Indexed BMP export requires between 1 and 256 palette colors.");

        CarpetBitmapLimits.ValidateDimensions(document.Grid.Width, document.Grid.Height);
        var colors = document.Palette.ToArray()
            .Select(color => Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue))
            .ToArray();
        var bitmapPalette = new BitmapPalette(colors);
        var bitmap = new WriteableBitmap(
            document.Grid.Width, document.Grid.Height, 96, 96,
            PixelFormats.Indexed8, bitmapPalette);
        var pixels = PaletteIndexRasterizer.ToIndexed8(document.Grid, document.Palette.Count);
        bitmap.WritePixels(new Int32Rect(0, 0, document.Grid.Width, document.Grid.Height),
            pixels, document.Grid.Width, 0);
        bitmap.Freeze();
        return bitmap;
    }

    private void ExportSelection_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || _selection is null)
        {
            StatusText.Text = "Select a rectangular area before exporting it.";
            return;
        }

        try
        {
            var selectedGrid = _selection.CopyFrom(_currentDocument.Grid);
            var selectedDocument = new CarpetDocument(
                $"{_currentDocument.Name}_selection",
                selectedGrid,
                _currentDocument.Palette,
                _currentDocument.Density);

            var dialog = new SaveFileDialog
            {
                Title = "Export selected carpet area",
                Filter = "PNG image (*.png)|*.png|BMP image (*.bmp)|*.bmp",
                DefaultExt = ".png",
                FileName = $"{_currentDocument.Name}_selection.png"
            };
            if (dialog.ShowDialog(this) != true) return;

            var isBitmap = Path.GetExtension(dialog.FileName)
                .Equals(".bmp", StringComparison.OrdinalIgnoreCase);
            BitmapSource exportSource = isBitmap
                ? CreateIndexedBitmapSource(selectedDocument)
                : CarpetRenderer.Render(selectedDocument);
            BitmapEncoder encoder = isBitmap ? new BmpBitmapEncoder() : new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(exportSource));
            using var stream = File.Create(dialog.FileName);
            encoder.Save(stream);
            StatusText.Text = isBitmap
                ? $"Exported indexed-color selection ({selectedDocument.Palette.Count} palette entries): {dialog.FileName}"
                : $"Exported selection ({_selection.Width:N0} × {_selection.Height:N0} knots): {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ShowError("Selection export failed", ex);
        }
    }

    private void ExportAllRegions_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || _regions.Count == 0)
        {
            StatusText.Text = "Create at least one carpet region before exporting regions.";
            return;
        }

        var dialog = new OpenFolderDialog
        {
            Title = "Choose a folder for the region images and JSON manifest",
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var directory = dialog.FolderName;
            if (string.IsNullOrWhiteSpace(directory))
                throw new IOException("The destination folder could not be determined.");

            Directory.CreateDirectory(directory);
            var exportedRegions = new List<object>();
            for (var i = 0; i < _regions.Count; i++)
            {
                var region = _regions[i];
                var regionGrid = new KnotGrid(region.Width, region.Height);
                for (var y = 0; y < region.Height; y++)
                for (var x = 0; x < region.Width; x++)
                    regionGrid.SetColorIndex(x, y,
                        _currentDocument.Grid.GetColorIndex(region.X + x, region.Y + y));

                var regionDocument = new CarpetDocument(
                    region.Name, regionGrid, _currentDocument.Palette, _currentDocument.Density);
                var safeName = string.Concat(region.Name.Select(ch =>
                    Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)).Trim();
                if (string.IsNullOrWhiteSpace(safeName)) safeName = "region";

                var fileName = $"{i + 1:00}_{safeName}.png";
                var outputPath = Path.Combine(directory, fileName);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(CarpetRenderer.Render(regionDocument)));
                using (var stream = File.Create(outputPath))
                    encoder.Save(stream);

                exportedRegions.Add(new
                {
                    index = i + 1,
                    name = region.Name,
                    kind = region.Kind.ToString(),
                    resizePolicy = region.ResizePolicy.ToString(),
                    x = region.X,
                    y = region.Y,
                    width = region.Width,
                    height = region.Height,
                    image = fileName
                });
            }

            var manifest = new
            {
                format = "PersianCarpetStudio.RegionExport",
                version = 1,
                projectName = _currentDocument.Name,
                sourceGrid = new { width = _currentDocument.Grid.Width, height = _currentDocument.Grid.Height },
                density = new { horizontal = _currentDocument.Density.Horizontal, vertical = _currentDocument.Density.Vertical },
                exportedAtUtc = DateTimeOffset.UtcNow,
                regions = exportedRegions
            };
            var manifestPath = Path.Combine(directory, "regions-manifest.json");
            var json = System.Text.Json.JsonSerializer.Serialize(manifest,
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(manifestPath, json, System.Text.Encoding.UTF8);

            StatusText.Text = $"Exported {_regions.Count} region image(s) and metadata manifest to: {directory}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
        {
            ShowError("Region batch export failed", ex);
        }
    }

    private void PrintPreview_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before opening print preview.";
            return;
        }

        try
        {
            var preview = new CarpetPrintPreviewWindow(_currentDocument) { Owner = this };
            preview.ShowDialog();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Print preview failed", ex);
        }
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            var image = new Image { Source = CarpetRenderer.Render(_currentDocument), Stretch = Stretch.Uniform };
            var page = new Viewbox
            {
                Width = dialog.PrintableAreaWidth,
                Height = dialog.PrintableAreaHeight,
                Stretch = Stretch.Uniform,
                Child = image
            };
            dialog.PrintVisual(page, _currentDocument.Name);
            StatusText.Text = "Print job sent. Choose Microsoft Print to PDF to create a PDF file.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ShowError("Print failed", ex);
        }
    }

    private void SetDocument(CarpetDocument document)
    {
        _currentDocument = document;
        _regionSuggestions = Array.Empty<CarpetRegionSuggestion>();
        _regions.Clear();
        _regions.AddRange(document.Regions);
        _yarnProfiles.Clear();
        foreach (var pair in document.YarnProfiles) _yarnProfiles.Add(pair.Key, pair.Value);
        _history = new KnotEditHistory(document.Grid);
        _selectedColorIndex = 0;
        _selectionClipboard = null;
        RefreshMap();
        RefreshProperties();
        RefreshPalette();
    }

    private async void RenderPreview()
    {
        if (_currentDocument is null) return;
        var cancellation = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _renderCancellation, cancellation);
        previous?.Cancel();
        previous?.Dispose();
        var requestId = Interlocked.Increment(ref _renderRequestId);
        try
        {
            // Coalesce rapid paint/drag events so only the newest preview is rendered.
            await Task.Delay(45, cancellation.Token);
            var bitmap = await CarpetRenderer.RenderAsync(_currentDocument, cancellation.Token);
            if (requestId != Volatile.Read(ref _renderRequestId)) return;
            CarpetPreview.Source = bitmap;
            RefreshPrintSheetStrip(bitmap);
            _thumbnailRefreshTimer.Stop();
            _thumbnailRefreshTimer.Start();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is ArgumentException or InvalidDataException or InvalidOperationException or OutOfMemoryException)
        {
            if (requestId == Volatile.Read(ref _renderRequestId))
                StatusText.Text = $"Preview rendering failed: {ex.Message}";
        }
        finally
        {
            if (ReferenceEquals(Interlocked.CompareExchange(ref _renderCancellation, null, cancellation), cancellation))
                cancellation.Dispose();
        }
    }

    private void RefreshPrintSheetStrip(BitmapSource source)
    {
        PrintSheetPanel.Children.Clear();
        if (_currentDocument is null)
        {
            PrintSheetSummary.Text = "ابتدا یک نقشه باز کنید";
            return;
        }

        try
        {
            var options = new CarpetPrintLayoutOptions
            {
                PaperWidthMillimeters = 210,
                PaperHeightMillimeters = 297,
                MarginMillimeters = 10,
                OverlapMillimeters = 5,
                ScalePercent = 100,
                Landscape = false
            };
            var plan = CarpetPrintLayout.Plan(
                _currentDocument.Grid.Width,
                _currentDocument.Grid.Height,
                _currentDocument.Density,
                options);

            const int visibleTileLimit = 32;
            foreach (var tile in plan.Tiles.Take(visibleTileLimit))
            {
                var crop = new CroppedBitmap(source,
                    new Int32Rect(tile.StartX, tile.StartY, tile.WidthKnots, tile.HeightKnots));
                crop.Freeze();
                var preview = new Image
                {
                    Source = crop,
                    Width = 104,
                    Height = 54,
                    Stretch = Stretch.Uniform,
                    SnapsToDevicePixels = true
                };
                RenderOptions.SetBitmapScalingMode(preview, BitmapScalingMode.Fant);
                var content = new StackPanel { Width = 112, Margin = new Thickness(2) };
                content.Children.Add(preview);
                content.Children.Add(new TextBlock
                {
                    Text = $"صفحه {tile.PageNumber}  •  {tile.WidthKnots}×{tile.HeightKnots} گره",
                    FontSize = 9,
                    TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Color.FromRgb(32, 54, 72)),
                    Margin = new Thickness(0, 3, 0, 0)
                });
                var button = new Button
                {
                    Content = content,
                    Padding = new Thickness(4),
                    Margin = new Thickness(2),
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.FromRgb(205, 216, 225)),
                    ToolTip = $"مبدأ قطعه: X={tile.StartX + 1}, Y={tile.StartY + 1}. برای تنظیم چاپ کلیک کنید."
                };
                button.Click += PrintPreview_Click;
                PrintSheetPanel.Children.Add(button);
            }

            var remaining = Math.Max(0, plan.Tiles.Count - visibleTileLimit);
            PrintSheetSummary.Text = remaining > 0
                ? $"{plan.Tiles.Count:N0} برگه A4 در مقیاس ۱۰۰٪ • نمایش {visibleTileLimit} برگهٔ نخست • {remaining:N0} برگهٔ دیگر"
                : $"{plan.Tiles.Count:N0} برگه A4 در مقیاس ۱۰۰٪ • برای تنظیمات کامل چاپ روی هر برگه کلیک کنید";
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException or InvalidOperationException)
        {
            PrintSheetSummary.Text = $"محاسبهٔ برگه‌های چاپ ممکن نیست: {exception.Message}";
        }
    }

    private void RefreshMap()
    {
        if (_currentDocument is null) return;
        RenderPreview();
        CarpetPreview.Width = _currentDocument.Grid.Width;
        CarpetPreview.Height = _currentDocument.Grid.Height;
        RegionOverlay.Width = _currentDocument.Grid.Width;
        RegionOverlay.Height = _currentDocument.Grid.Height;
        SelectionOverlay.Width = _currentDocument.Grid.Width;
        SelectionOverlay.Height = _currentDocument.Grid.Height;
        SelectionOverlay.Children.Clear();
        RenderRegions();
        _selection = null;
        _selectionStart = null;
        CarpetPreview.Visibility = Visibility.Visible;
        EmptyState.Visibility = Visibility.Collapsed;
        _thumbnailRefreshTimer.Stop();
        _thumbnailRefreshTimer.Start();
    }

    private void RefreshProperties()
    {
        if (_currentDocument is null) return;
        ProjectNameValue.Text = _currentDocument.Name;
        WidthValue.Text = _currentDocument.Grid.Width.ToString("N0");
        HeightValue.Text = _currentDocument.Grid.Height.ToString("N0");
        PaletteValue.Text = _currentDocument.Palette.Count.ToString("N0");
        DensityValue.Text = $"{_currentDocument.Density.Horizontal:0.##} × {_currentDocument.Density.Vertical:0.##}";
        RegionCountValue.Text = $"Regions: {_regions.Count}";
        RefreshResizePreflight();
    }

    private void RefreshResizePreflight()
    {
        if (_currentDocument is null)
        {
            ResizePreflightText.Text = "Open a carpet map to inspect resize regions.";
            return;
        }

        var active = _regions.Where(region => region.ResizePolicy != RegionResizePolicy.Independent).ToArray();
        var fields = active.Count(region => region.Kind == CarpetRegionKind.Field);
        var foreground = active.Count(region => region.Kind != CarpetRegionKind.Field);
        var conflicts = SmartCarpetResizer.FindResizeConflicts(_regions).Count;
        ResizePreflightText.Text = conflicts > 0
            ? $"Preflight: {active.Length} active region(s), {fields} field/background, {foreground} foreground; {conflicts} overlap conflict(s) need correction."
            : $"Preflight: {active.Length} active region(s), {fields} field/background, {foreground} foreground; no active-region overlap conflicts.";
    }

    private void RefreshPalette()
    {
        PalettePanel.Children.Clear();
        PaletteOverviewPanel.Children.Clear();
        if (_currentDocument is null)
        {
            PaletteOverviewSummary.Text = "Open a map to inspect its colors.";
            return;
        }

        for (var i = 0; i < _currentDocument.Palette.Count; i++)
        {
            var color = _currentDocument.Palette[i];
            var brush = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue));
            var button = new Button
            {
                Width = 29,
                Height = 29,
                Margin = new Thickness(2),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(i == _selectedColorIndex ? 3 : 1),
                BorderBrush = i == _selectedColorIndex ? new SolidColorBrush(Color.FromRgb(240, 199, 119)) : Brushes.Gray,
                Background = brush,
                ToolTip = $"Palette index {i}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2}{color.Alpha:X2}",
                Tag = i
            };
            System.Windows.Automation.AutomationProperties.SetName(button, $"Select palette color index {i}, RGB {color.Red}, {color.Green}, {color.Blue}");
            button.Click += PaletteColor_Click;
            PalettePanel.Children.Add(button);

            var overviewSwatch = new Button
            {
                Width = 24,
                Height = 24,
                Margin = new Thickness(2),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(i == _selectedColorIndex ? 2 : 1),
                BorderBrush = i == _selectedColorIndex ? new SolidColorBrush(Color.FromRgb(240, 199, 119)) : new SolidColorBrush(Color.FromRgb(75, 91, 112)),
                Background = brush,
                ToolTip = $"Index {i}  •  #{color.Red:X2}{color.Green:X2}{color.Blue:X2}{color.Alpha:X2}",
                Tag = i,
                MinWidth = 24,
                MinHeight = 24
            };
            System.Windows.Automation.AutomationProperties.SetName(overviewSwatch, $"Select palette color index {i}, RGB {color.Red}, {color.Green}, {color.Blue}");
            overviewSwatch.Click += PaletteColor_Click;
            PaletteOverviewPanel.Children.Add(overviewSwatch);
        }

        PaletteOverviewSummary.Text = $"{_currentDocument.Palette.Count} palette entries  •  selected index {_selectedColorIndex}";
        var selected = _currentDocument.Palette[_selectedColorIndex];
        SelectedColorText.Text = $"Selected #{selected.Red:X2}{selected.Green:X2}{selected.Blue:X2} (index {_selectedColorIndex})";
        if (PaletteHexBox is not null) PaletteHexBox.Text = $"#{selected.Red:X2}{selected.Green:X2}{selected.Blue:X2}";
    }

    private bool TryReadPaletteHex(out PaletteColor color)
    {
        color = default;
        var value = PaletteHexBox.Text.Trim().TrimStart('#');
        if (value.Length != 6 || !byte.TryParse(value[..2], System.Globalization.NumberStyles.HexNumber, null, out var red) ||
            !byte.TryParse(value.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var green) ||
            !byte.TryParse(value.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var blue))
            return false;
        color = new PaletteColor(red, green, blue);
        return true;
    }

    private void ApplyPaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        if (!TryReadPaletteHex(out var color))
        {
            MessageBox.Show(this, "Enter a color as #RRGGBB (for example #B58A42).", "Invalid color", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            _currentDocument = CarpetPaletteEditor.ReplaceColor(_currentDocument, _selectedColorIndex, color);
            RefreshPalette(); RefreshMap(); RefreshProperties();
            StatusText.Text = $"Palette color {_selectedColorIndex} updated. All knots using this index changed together.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ShowError("Palette update failed", ex); }
    }

    private void AddPaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        if (!TryReadPaletteHex(out var color))
        {
            MessageBox.Show(this, "Enter a color as #RRGGBB (for example #B58A42).", "Invalid color", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var result = CarpetPaletteEditor.AddColor(_currentDocument, color);
            _currentDocument = result.Document; _selectedColorIndex = result.Index;
            RefreshPalette(); RefreshProperties();
            StatusText.Text = $"Palette color added or selected at index {_selectedColorIndex}.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ShowError("Add palette color failed", ex); }
    }

    private void RemoveUnusedPaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        try
        {
            _currentDocument = CarpetPaletteEditor.RemoveUnusedColor(_currentDocument, _selectedColorIndex);
            _selectedColorIndex = Math.Clamp(_selectedColorIndex, 0, _currentDocument.Palette.Count - 1);
            _regions.Clear(); _regions.AddRange(_currentDocument.Regions);
            _yarnProfiles.Clear();
            foreach (var pair in _currentDocument.YarnProfiles) _yarnProfiles[pair.Key] = pair.Value;
            _history = new KnotEditHistory(_currentDocument.Grid);
            RefreshPalette(); RefreshMap(); RefreshProperties();
            StatusText.Text = "Unused palette entry removed; higher knot indices and yarn profiles were remapped.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { ShowError("Remove palette color failed", ex); }
    }

    private void PaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int index }) return;
        _selectedColorIndex = index;
        RefreshPalette();
    }

    private void CarpetPreview_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_currentDocument is null || _history is null) return;
        if (_eyedropperEnabled)
        {
            if (TryGetKnot(e.GetPosition(CarpetPreview), out var sampleX, out var sampleY))
            {
                _selectedColorIndex = _currentDocument.Grid.GetColorIndex(sampleX, sampleY);
                RefreshPalette();
                StatusText.Text = $"Sampled palette color {_selectedColorIndex} at knot ({sampleX}, {sampleY}).";
            }
            return;
        }
        if (_selectionEnabled)
        {
            var point = e.GetPosition(CarpetPreview);
            if (!TryGetKnot(point, out var x, out var y)) return;
            _selectionStart = new Point(x, y);
            CarpetPreview.CaptureMouse();
            UpdateSelectionPreview(x, y);
            StatusText.Text = "Drag to select a rectangular knot region.";
            return;
        }
        if (_fillEnabled)
        {
            var point = e.GetPosition(CarpetPreview);
            var x = (int)point.X;
            var y = (int)point.Y;
            if ((uint)x >= (uint)_currentDocument.Grid.Width || (uint)y >= (uint)_currentDocument.Grid.Height) return;
            try
            {
                var changed = _history.FloodFill(x, y, _selectedColorIndex);
                if (changed > 0) RefreshMap();
                StatusText.Text = changed == 0 ? "Flood fill: region already has the selected color." : $"Flood fill changed {changed:N0} knots. One Undo reverses the whole fill.";
            }
            catch (InvalidOperationException ex) { ShowError("Flood fill stopped safely", ex); }
            return;
        }
        if (!_pencilEnabled) return;
        CarpetPreview.CaptureMouse();
        PaintAt(e.GetPosition(CarpetPreview));
    }

    private void CarpetPreview_MouseMove(object sender, MouseEventArgs e)
    {
        if (!CarpetPreview.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
        var point = e.GetPosition(CarpetPreview);
        if (_selectionEnabled && _selectionStart is Point start)
        {
            if (TryGetKnot(point, out var x, out var y)) UpdateSelectionPreview(x, y);
            return;
        }
        PaintAt(point);
    }

    private void CarpetPreview_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_selectionEnabled && _selectionStart is Point start && _currentDocument is not null)
        {
            if (TryGetKnot(e.GetPosition(CarpetPreview), out var x, out var y))
            {
                _selection = KnotSelection.FromDrag(_currentDocument.Grid, (int)start.X, (int)start.Y, x, y);
                UpdateSelectionPreview(x, y);
                StatusText.Text = $"Selected {_selection.KnotCount:N0} knots ({_selection.Width:N0} × {_selection.Height:N0}).";
            }
            _selectionStart = null;
        }
        if (CarpetPreview.IsMouseCaptured) CarpetPreview.ReleaseMouseCapture();
    }

    private bool TryGetKnot(Point point, out int x, out int y)
    {
        x = (int)Math.Floor(point.X);
        y = (int)Math.Floor(point.Y);
        return _currentDocument is not null &&
            (uint)x < (uint)_currentDocument.Grid.Width &&
            (uint)y < (uint)_currentDocument.Grid.Height;
    }

    private void UpdateSelectionPreview(int endX, int endY)
    {
        if (_selectionStart is not Point start) return;
        var left = Math.Min((int)start.X, endX);
        var top = Math.Min((int)start.Y, endY);
        var width = Math.Abs(endX - (int)start.X) + 1;
        var height = Math.Abs(endY - (int)start.Y) + 1;
        SelectionOverlay.Children.Clear();
        var outline = new Rectangle
        {
            Width = width,
            Height = height,
            Stroke = Brushes.Gold,
            StrokeThickness = 1,
            Fill = new SolidColorBrush(Color.FromArgb(45, 255, 215, 0)),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(outline, left);
        Canvas.SetTop(outline, top);
        SelectionOverlay.Children.Add(outline);
    }

    private void Selection_Click(object sender, RoutedEventArgs e)
    {
        _selectionEnabled = !_selectionEnabled;
        _fillEnabled = false;
        _eyedropperEnabled = false;
        _pencilEnabled = !_selectionEnabled;
        if (!_selectionEnabled)
        {
            _selectionStart = null;
            SelectionOverlay.Children.Clear();
        }
        StatusText.Text = _selectionEnabled
            ? "Rectangle selection active: drag on the map to select knots."
            : "Knot pencil selected.";
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        _selection = null;
        _selectionStart = null;
        SelectionOverlay.Children.Clear();
        StatusText.Text = "Selection cleared. Shortcuts: Ctrl+C copy, Ctrl+X cut, Ctrl+V paste, Alt+Arrow move, Ctrl+Z undo, Ctrl+Y redo.";
    }

    private void FillSelection_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is null || _history is null) return;
        try
        {
            var changed = _history.FillSelection(_selection, _selectedColorIndex);
            RefreshMap();
            StatusText.Text = changed == 0
                ? "Selection already has the selected color."
                : $"Filled selection: {changed:N0} knots. One Undo reverses the operation.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Selection fill failed", ex);
        }
    }

    private void RepeatSelection_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || _history is null || _selection is null)
        {
            StatusText.Text = "Open a carpet map and select a rectangular pattern first.";
            return;
        }

        if (!int.TryParse(RepeatCountBox.Text, out var count) ||
            !int.TryParse(RepeatGapBox.Text, out var gap))
        {
            MessageBox.Show(this, "Enter whole numbers for copy count and gap.",
                "Invalid repeat settings", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var horizontal = RepeatDirectionBox.SelectedIndex == 0;
        try
        {
            var changed = _history.RepeatSelection(_selection, count, gap, horizontal);
            RefreshMap();
            StatusText.Text = changed == 0
                ? "The repeated pattern already matches the destination knots."
                : $"Repeated the selected pattern {count} time(s) {(horizontal ? "horizontally" : "vertically")}; {changed:N0} knots changed. Ctrl+Z reverses all copies.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("Repeat selection failed", ex);
        }
    }


    private void RepeatBorderPattern_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || _history is null || _selection is null)
        { StatusText.Text = "Open a carpet map and select a rectangular motif first."; return; }
        if (!int.TryParse(BorderGapBox.Text, out var gap) || gap < 0 ||
            !int.TryParse(BorderRowsBox.Text, out var rows) || rows < 1 ||
            !int.TryParse(BorderRowGapBox.Text, out var rowGap) || rowGap < 0)
        { MessageBox.Show(this, "Enter a valid motif gap, row count (1–100), and row gap.", "Invalid border settings", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        var sides=CarpetBorderSides.None;
        if(BorderTopCheckBox.IsChecked==true) sides|=CarpetBorderSides.Top;
        if(BorderBottomCheckBox.IsChecked==true) sides|=CarpetBorderSides.Bottom;
        if(BorderLeftCheckBox.IsChecked==true) sides|=CarpetBorderSides.Left;
        if(BorderRightCheckBox.IsChecked==true) sides|=CarpetBorderSides.Right;
        try { var changed=_history.RepeatMultiRowBorderPattern(_selection,sides,rows,gap,rowGap); RefreshMap(); StatusText.Text=$"Multi-row border placed ({rows} rows): {changed:N0} knots changed. Ctrl+Z reverses the complete operation."; }
        catch(Exception ex) when(ex is ArgumentException or InvalidOperationException or OverflowException) { ShowError("Border pattern placement failed",ex); }
    }

    private void MirrorSelectionHorizontal_Click(object sender, RoutedEventArgs e) => MirrorSelection(true);

    private void MirrorSelectionVertical_Click(object sender, RoutedEventArgs e) => MirrorSelection(false);

    private void MirrorSelection(bool horizontal)
    {
        if (_selection is null || _history is null)
        {
            StatusText.Text = "Select a rectangular area before mirroring.";
            return;
        }

        try
        {
            var changed = _history.MirrorSelection(_selection, horizontal);
            RefreshMap();
            StatusText.Text = changed == 0
                ? "The selected area is already symmetrical in that direction."
                : $"Mirrored selection {(horizontal ? "horizontally" : "vertically")}: {changed:N0} knots changed. Ctrl+Z reverses the operation.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Mirror selection failed", ex);
        }
    }

    private void RotateSelection90_Click(object sender, RoutedEventArgs e) => RotateSelection(90);
    private void RotateSelection180_Click(object sender, RoutedEventArgs e) => RotateSelection(180);
    private void RotateSelection270_Click(object sender, RoutedEventArgs e) => RotateSelection(270);

    private void RotateSelection(int degrees)
    {
        if (_currentDocument is null || _selection is null || _history is null)
        {
            StatusText.Text = "Select a rectangular area before rotating it.";
            return;
        }
        try
        {
            var oldSelection = _selection;
            var changed = _history.RotateSelection(oldSelection, degrees);
            var newWidth = degrees == 180 ? oldSelection.Width : oldSelection.Height;
            var newHeight = degrees == 180 ? oldSelection.Height : oldSelection.Width;
            _selection = KnotSelection.FromDrag(_currentDocument.Grid, oldSelection.Left, oldSelection.Top,
                oldSelection.Left + newWidth - 1, oldSelection.Top + newHeight - 1);
            _selectionStart = new Point(_selection.Left, _selection.Top);
            RenderPreview();
            SelectionOverlay.Children.Clear();
            UpdateSelectionPreview(_selection.Right, _selection.Bottom);
            StatusText.Text = changed == 0
                ? $"Rotation {degrees}° did not change the selected colors."
                : $"Rotated selection {degrees}° clockwise; {changed:N0} knots changed. Ctrl+Z reverses the operation.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Rotate selection failed", ex);
        }
    }

    private void CopyMirroredHorizontal_Click(object sender, RoutedEventArgs e) =>
        CopyTransformedSelection(horizontal: true, clockwiseDegrees: null);

    private void CopyMirroredVertical_Click(object sender, RoutedEventArgs e) =>
        CopyTransformedSelection(horizontal: false, clockwiseDegrees: null);

    private void CopyRotated90_Click(object sender, RoutedEventArgs e) =>
        CopyTransformedSelection(horizontal: null, clockwiseDegrees: 90);

    private void CopyRotated180_Click(object sender, RoutedEventArgs e) =>
        CopyTransformedSelection(horizontal: null, clockwiseDegrees: 180);

    private void CopyRotated270_Click(object sender, RoutedEventArgs e) =>
        CopyTransformedSelection(horizontal: null, clockwiseDegrees: 270);

    private void CopyTransformedSelection(bool? horizontal, int? clockwiseDegrees)
    {
        if (_selection is null || _currentDocument is null)
        {
            StatusText.Text = "Select a rectangular area before creating a transformed copy.";
            return;
        }

        try
        {
            _selectionClipboard = horizontal.HasValue
                ? _selection.MirrorCopy(_currentDocument.Grid, horizontal.Value)
                : _selection.RotateCopy(_currentDocument.Grid, clockwiseDegrees!.Value);
            _clipboardX = _selection.Left;
            _clipboardY = _selection.Top;

            var operation = horizontal.HasValue
                ? horizontal.Value ? "horizontal mirror" : "vertical mirror"
                : $"clockwise rotation {clockwiseDegrees}°";
            StatusText.Text = $"Created a non-destructive {operation} copy ({_selectionClipboard.Width} × {_selectionClipboard.Height} knots). Select a destination area and choose Paste selection.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Create transformed copy failed", ex);
        }
    }

    private void CopySelection_Click(object sender, RoutedEventArgs e)    {
        if (_selection is null || _currentDocument is null) return;
        try
        {
            _selectionClipboard = _selection.CopyFrom(_currentDocument.Grid);
            _clipboardX = _selection.Left;
            _clipboardY = _selection.Top;
            StatusText.Text = $"Copied {_selection.KnotCount:N0} knots to the in-app clipboard.";
        }
        catch (ArgumentException ex) { ShowError("Copy selection failed", ex); }
    }

    private void CutSelection_Click(object sender, RoutedEventArgs e)
    {
        if (_selection is null || _history is null) return;
        try
        {
            _clipboardX = _selection.Left;
            _clipboardY = _selection.Top;
            _selectionClipboard = _history.CutSelection(_selection);
            RefreshMap();
            StatusText.Text = $"Cut {_selectionClipboard.Width:N0} × {_selectionClipboard.Height:N0} knots. Undo restores the original area.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Cut selection failed", ex);
        }
    }

    private void PasteSelection_Click(object sender, RoutedEventArgs e)
    {
        if (_selectionClipboard is null || _currentDocument is null || _history is null)
        {
            StatusText.Text = "Copy or cut a selection before pasting.";
            return;
        }

        var destinationX = _selection?.Left ?? _clipboardX;
        var destinationY = _selection?.Top ?? _clipboardY;
        var maxColorIndex = _selectionClipboard.ToArray().Max();
        if (maxColorIndex >= _currentDocument.Palette.Count)
        {
            ShowError("Paste failed", new ArgumentException("The copied region uses palette indices that do not exist in this project's palette."));
            return;
        }

        try
        {
            var changed = _history.PasteSelection(_selectionClipboard, destinationX, destinationY);
            RefreshMap();
            StatusText.Text = $"Pasted {_selectionClipboard.Width:N0} × {_selectionClipboard.Height:N0} knots ({changed:N0} changed). One Undo reverses the paste.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Paste failed", ex);
        }
    }

    private void PaintAt(Point point)
    {
        if (!_pencilEnabled || _currentDocument is null || _history is null) return;
        var x = (int)point.X;
        var y = (int)point.Y;
        if ((uint)x >= (uint)_currentDocument.Grid.Width || (uint)y >= (uint)_currentDocument.Grid.Height) return;
        var horizontal = MirrorHorizontalCheckBox.IsChecked == true;
        var vertical = MirrorVerticalCheckBox.IsChecked == true;
        var changed = _history.PaintSymmetric(x, y, _selectedColorIndex, horizontal, vertical);
        if (changed == 0) return;
        RenderPreview();
        var symmetry = horizontal && vertical ? "both axes" : horizontal ? "left/right" : vertical ? "top/bottom" : "off";
        StatusText.Text = $"Painted knot ({x}, {y}) with palette index {_selectedColorIndex}; symmetry: {symmetry}; {changed} knots changed. Ctrl+Z reverses the stroke point.";
    }

    private void FitMap_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        MapScrollViewer.UpdateLayout();
        var availableWidth = MapScrollViewer.ViewportWidth;
        var availableHeight = MapScrollViewer.ViewportHeight;
        if (!double.IsFinite(availableWidth) || !double.IsFinite(availableHeight) ||
            availableWidth <= 0 || availableHeight <= 0)
        {
            StatusText.Text = "The map viewport is not ready yet. Try Fit map again.";
            return;
        }

        var widthScale = availableWidth / _currentDocument.Grid.Width;
        var heightScale = availableHeight / _currentDocument.Grid.Height;
        var fitScale = Math.Clamp(Math.Min(widthScale, heightScale), 0.01, 16);
        _zoomTransform.ScaleX = fitScale;
        _zoomTransform.ScaleY = fitScale;
        StatusText.Text = $"Map fitted to viewport: {fitScale:P0}. Source knot indices are unchanged.";
    }

    private void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(_zoomTransform.ScaleX * 1.2);

    private void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(_zoomTransform.ScaleX / 1.2);

    private void SetZoom(double value)
    {
        var next = Math.Clamp(value, 0.01, 16);
        _zoomTransform.ScaleX = next;
        _zoomTransform.ScaleY = next;
        StatusText.Text = $"Zoom: {next:P0}";
    }

    private void Map_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_currentDocument is null) return;
        var factor = e.Delta > 0 ? 1.2 : 1 / 1.2;
        SetZoom(_zoomTransform.ScaleX * factor);
        e.Handled = true;
    }

    private void ResetZoom_Click(object sender, RoutedEventArgs e)
    {
        _zoomTransform.ScaleX = 1;
        _zoomTransform.ScaleY = 1;
        StatusText.Text = "Zoom reset to 100%.";
    }

    private void FloodFill_Click(object sender, RoutedEventArgs e)
    {
        _fillEnabled = !_fillEnabled;
        _selectionEnabled = false;
        _eyedropperEnabled = false;
        _selectionStart = null;
        _selection = null;
        SelectionOverlay.Children.Clear();
        _pencilEnabled = !_fillEnabled;
        StatusText.Text = _fillEnabled ? "Flood fill selected: click a region to replace its connected color." : "Knot pencil selected.";
    }

    private void Pencil_Click(object sender, RoutedEventArgs e)
    {
        _pencilEnabled = true;
        _fillEnabled = false;
        _selectionEnabled = false;
        _eyedropperEnabled = false;
        _selectionStart = null;
        _selection = null;
        SelectionOverlay.Children.Clear();
        StatusText.Text = "Knot pencil selected.";
    }

    private void Eyedropper_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before sampling a color.";
            return;
        }

        _eyedropperEnabled = !_eyedropperEnabled;
        _pencilEnabled = !_eyedropperEnabled;
        _fillEnabled = false;
        _selectionEnabled = false;
        _selectionStart = null;
        _selection = null;
        SelectionOverlay.Children.Clear();
        StatusText.Text = _eyedropperEnabled
            ? "Color picker active: click any knot on the map to select its exact palette color."
            : "Knot pencil selected.";
        if (!_eyedropperEnabled) _pencilEnabled = true;
    }

    private void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (_history?.Undo() == true) { RefreshMap(); StatusText.Text = "Undo completed."; }
    }

    private void Redo_Click(object sender, RoutedEventArgs e)
    {
        if (_history?.Redo() == true) { RefreshMap(); StatusText.Text = "Redo completed."; }
    }

    private void Resize_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        if (!int.TryParse(ResizeWidthBox.Text, out var width) || !int.TryParse(ResizeHeightBox.Text, out var height) ||
            width <= 0 || height <= 0 || (long)width * height > CarpetGridLimits.MaximumKnotCount)
        {
            MessageBox.Show(this, "Enter positive dimensions. The safety limit is 40 million knots.", "Invalid dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            _currentDocument = CarpetResizer.ResizeNearestNeighbor(_currentDocument, width, height, PreservePhysicalSizeCheckBox.IsChecked == true);
            _regions.Clear();
            _regions.AddRange(_currentDocument.Regions);
            _history = new KnotEditHistory(_currentDocument.Grid);
            RefreshMap();
            RefreshProperties();
            RefreshPalette();
            StatusText.Text = $"Resized to {width:N0} × {height:N0} using nearest-neighbor sampling. Save to keep the new dimensions.";
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or OverflowException)
        {
            ShowError("Resize failed", ex);
        }
    }



    private void ConvertToKnotMap_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        if (!int.TryParse(ResizeWidthBox.Text, out var width) ||
            !int.TryParse(ResizeHeightBox.Text, out var height) ||
            !int.TryParse(MaxPaletteColorsBox.Text, out var maximumColors) ||
            width <= 0 || height <= 0 || (long)width * height > CarpetGridLimits.MaximumKnotCount ||
            maximumColors is < 1 or > 256)
        {
            MessageBox.Show(this, "Enter valid dimensions (up to 40 million knots) and a palette limit from 1 to 256.",
                "Invalid conversion settings", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var hadYarnProfiles = _currentDocument.YarnProfiles.Count > 0;
            _currentDocument = CarpetMapConverter.Convert(_currentDocument, width, height, maximumColors);
            var yarnProfilesWereReset = hadYarnProfiles && _currentDocument.YarnProfiles.Count == 0;
            _regions.Clear();
            _regions.AddRange(_currentDocument.Regions);
            _yarnProfiles.Clear();
            foreach (var pair in _currentDocument.YarnProfiles) _yarnProfiles[pair.Key] = pair.Value;
            _history = new KnotEditHistory(_currentDocument.Grid);
            RefreshMap();
            RefreshProperties();
            RefreshPalette();
            StatusText.Text = yarnProfilesWereReset
                ? $"Knot map created at {width:N0} × {height:N0} with at most {maximumColors} colors. Color consolidation reset per-color yarn profiles; recalibrate them."
                : $"Knot map created at {width:N0} × {height:N0}; yarn profiles retained.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OutOfMemoryException or OverflowException)
        {
            ShowError("Knot map conversion failed", ex);
        }
    }

    private void SmartResize_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        if (!int.TryParse(ResizeWidthBox.Text, out var width) ||
            !int.TryParse(ResizeHeightBox.Text, out var height) ||
            width <= 0 || height <= 0 || (long)width * height > CarpetGridLimits.MaximumKnotCount)
        {
            MessageBox.Show(this, "Enter positive dimensions. The safety limit is 40 million knots.",
                "Invalid dimensions", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var original = _currentDocument;
            var preservePhysicalSize = PreservePhysicalSizeCheckBox.IsChecked == true;
            var candidate = SmartCarpetResizer.Resize(original, width, height, preservePhysicalSize);
            var baseline = CarpetResizer.ResizeNearestNeighbor(original, width, height, preservePhysicalSize);
            var frameBands = CarpetFrameBandDetector.Suggest(original.Grid);
            var preview = new SmartResizePreviewWindow(original, candidate, frameBands, baseline) { Owner = this };
            if (preview.ShowDialog() != true || !preview.ApplyChanges)
            {
                StatusText.Text = "Smart resize cancelled; the original map was not changed.";
                return;
            }

            var frameSelections = preview.FrameResizeSelections;
            var selectedFramePlan = frameSelections
                .Where(item => item.Mode == CarpetFrameSideResizeMode.RepeatPattern)
                .GroupBy(item => item.LayerIndex)
                .Select(group => $"L{group.Key}: {string.Join("/", group.Select(item => item.Side))}")
                .ToArray();

            var frameRepeatWasApplied = false;
            string[] sideExecutionReport = Array.Empty<string>();
            if (selectedFramePlan.Length > 0)
            {
                var standardResizeGrid = candidate.Grid;
                var repeatedGrid = CarpetFrameBandRepeater.Apply(original.Grid, standardResizeGrid, frameBands, frameSelections);
                frameRepeatWasApplied = !repeatedGrid.ToArray().SequenceEqual(standardResizeGrid.ToArray());
                sideExecutionReport = frameSelections
                    .Where(item => item.Mode == CarpetFrameSideResizeMode.RepeatPattern)
                    .Select(item =>
                    {
                        var band = frameBands.FirstOrDefault(candidateBand => candidateBand.LayerIndex == item.LayerIndex);
                        var changed = band is null ? 0 : CountFrameSideDifferences(
                            standardResizeGrid, repeatedGrid, band, item.Side, original.Grid.Width, original.Grid.Height);
                        return $"L{item.LayerIndex} {item.Side}: " +
                               (changed > 0
                                   ? $"{changed:N0} knot(s) changed by frame repeat"
                                   : "no knot difference from standard resize");
                    }).ToArray();
                candidate = new CarpetDocument(candidate.Name, repeatedGrid, candidate.Palette,
                    candidate.Density, candidate.Regions, candidate.YarnProfiles,
                    candidate.YarnStockMovements);

                // Show the actual transformed knot grid and require a final confirmation.
                var resultPreview = new SmartResizePreviewWindow(original, candidate, null, baseline, frameSelections) { Owner = this };
                if (resultPreview.ShowDialog() != true || !resultPreview.ApplyChanges)
                {
                    StatusText.Text = "Smart resize cancelled after frame-repeat preview; the original map was not changed.";
                    return;
                }
            }

            _currentDocument = candidate;
            _regions.Clear();
            _regions.AddRange(_currentDocument.Regions);
            _history = new KnotEditHistory(_currentDocument.Grid);
            RefreshMap();
            RefreshProperties();
            RefreshPalette();
            var frameReport = selectedFramePlan.Length == 0
                ? "No frame sides selected for repetition."
                : string.Join("; ", sideExecutionReport);
            StatusText.Text = $"Smart resize complete: {width:N0} × {height:N0}. " +
                (frameRepeatWasApplied
                    ? "Frame-side repetition changed the candidate knot grid. "
                    : "Frame-side repetition produced no knot differences from the standard resize. ") +
                frameReport + " Save to keep the resize.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OutOfMemoryException or OverflowException)
        {
            ShowError("Smart resize failed", ex);
        }
    }

    private static long CountFrameSideDifferences(
        KnotGrid baseline, KnotGrid result, CarpetFrameBandSuggestion band,
        CarpetFrameBandRepeatSides side, int sourceWidth, int sourceHeight)
    {
        if (baseline.Width != result.Width || baseline.Height != result.Height ||
            sourceWidth <= 0 || sourceHeight <= 0)
            return 0;

        static int Scale(int value, int target, int source) =>
            (int)Math.Clamp(Math.Round((double)value * target / source,
                MidpointRounding.AwayFromZero), 0, target);

        var x0 = Scale(band.Inset, baseline.Width, sourceWidth);
        var x1 = Scale(sourceWidth - band.Inset, baseline.Width, sourceWidth);
        var y0 = Scale(band.Inset, baseline.Height, sourceHeight);
        var y1 = Scale(sourceHeight - band.Inset, baseline.Height, sourceHeight);
        var thicknessX = Math.Max(1, Scale(band.Inset + band.Thickness, baseline.Width, sourceWidth) - x0);
        var thicknessY = Math.Max(1, Scale(band.Inset + band.Thickness, baseline.Height, sourceHeight) - y0);
        var (left, top, right, bottom) = side switch
        {
            CarpetFrameBandRepeatSides.Top => (x0 + thicknessX, y0, x1 - thicknessX, y0 + thicknessY),
            CarpetFrameBandRepeatSides.Bottom => (x0 + thicknessX, y1 - thicknessY, x1 - thicknessX, y1),
            CarpetFrameBandRepeatSides.Left => (x0, y0 + thicknessY, x0 + thicknessX, y1 - thicknessY),
            CarpetFrameBandRepeatSides.Right => (x1 - thicknessX, y0 + thicknessY, x1, y1 - thicknessY),
            _ => (0, 0, 0, 0)
        };
        left = Math.Clamp(left, 0, baseline.Width);
        right = Math.Clamp(right, left, baseline.Width);
        top = Math.Clamp(top, 0, baseline.Height);
        bottom = Math.Clamp(bottom, top, baseline.Height);

        long changed = 0;
        for (var y = top; y < bottom; y++)
        for (var x = left; x < right; x++)
            if (baseline.GetColorIndex(x, y) != result.GetColorIndex(x, y))
                changed++;
        return changed;
    }

    private void SuggestRegions_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var suggestions = CarpetRegionDetector.Suggest(_currentDocument);
        _regionSuggestions = suggestions;
        RefreshSuggestionReviewList();
        var frameBands = CarpetFrameBandDetector.Suggest(_currentDocument.Grid);
        if (suggestions.Count == 0 && frameBands.Count == 0)
        {
            StatusText.Text = "No reliable region or inner-frame suggestions were found for this map.";
            return;
        }

        var added = 0;
        foreach (var suggestion in suggestions.Where(item => item.Confidence >= 0.5))
        {
            var region = suggestion.Region;
            if (_regions.Any(existing => existing.Kind == region.Kind &&
                existing.X == region.X && existing.Y == region.Y &&
                existing.Width == region.Width && existing.Height == region.Height))
                continue;

            var name = region.Name;
            var suffix = 2;
            while (_regions.Any(existing => string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase)))
                name = $"{region.Name} ({suffix++})";
            _regions.Add(new CarpetRegion(name, region.Kind, region.X, region.Y,
                region.Width, region.Height, region.ResizePolicy));
            added++;
        }

        _regionSuggestions = _regionSuggestions.Where(suggestion =>
        {
            var candidate = suggestion.Region;
            return !_regions.Any(existing => existing.Kind == candidate.Kind &&
                existing.X == candidate.X && existing.Y == candidate.Y &&
                existing.Width == candidate.Width && existing.Height == candidate.Height);
        }).ToArray();
        RefreshSuggestionReviewList();
        RenderRegions();
        RefreshProperties();
        var summary = suggestions.Count == 0
            ? "No rectangular resize regions were proposed."
            : string.Join(Environment.NewLine, suggestions.Select(item =>
                $"{item.Region.Name}: {item.Confidence:P0} — {item.Evidence}"));
        var frameSummary = frameBands.Count == 0
            ? "No distinct nested frame bands detected."
            : string.Join(Environment.NewLine, frameBands.Select(item =>
                $"Layer {item.LayerIndex} ({FrameBandRoleLabel(item.Role)}): inset {item.Inset}, thickness {item.Thickness} knots, confidence {item.Confidence:P0} — {item.Evidence}"));
        MessageBox.Show(this,
            $"Added {added} non-duplicate resize-region suggestions. Review every rectangle manually; these are heuristic proposals, not trained AI recognition.\n\nResize regions:\n{summary}\n\nNested frame bands (reference only; not added as overlapping resize regions):\n{frameSummary}",
            "Carpet region and frame suggestions", MessageBoxButton.OK, MessageBoxImage.Information);
        StatusText.Text = $"Region suggestions: {added} added; {frameBands.Count} nested frame band(s) detected for review.";
    }

    private static string FrameBandRoleLabel(CarpetFrameBandRole role) => role switch
    {
        CarpetFrameBandRole.OuterFrame => "outer border frame",
        CarpetFrameBandRole.InnerFrame => "inner frame",
        CarpetFrameBandRole.InnerAccent => "inner accent frame",
        _ => "frame"
    };

    private void AcceptRegionSuggestion_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionSuggestionListBox.SelectedIndex < 0 ||
            RegionSuggestionListBox.SelectedIndex >= _regionSuggestions.Count)
        {
            StatusText.Text = "Select a detected suggestion to accept it.";
            return;
        }

        var suggestionIndex = RegionSuggestionListBox.SelectedIndex;
        var suggestion = _regionSuggestions[suggestionIndex];
        var proposed = suggestion.Region;
        if (_regions.Any(existing => existing.Kind == proposed.Kind &&
            existing.X == proposed.X && existing.Y == proposed.Y &&
            existing.Width == proposed.Width && existing.Height == proposed.Height))
        {
            StatusText.Text = "This suggestion matches an existing region and cannot be added twice.";
            return;
        }

        var name = proposed.Name;
        var suffix = 2;
        while (_regions.Any(existing => string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase)))
            name = $"{proposed.Name} ({suffix++})";

        _regions.Add(new CarpetRegion(name, proposed.Kind, proposed.X, proposed.Y,
            proposed.Width, proposed.Height, proposed.ResizePolicy));
        _regionSuggestions = _regionSuggestions.Where((_, index) => index != suggestionIndex).ToArray();
        RefreshSuggestionReviewList();
        RenderRegions();
        RegionListBox.SelectedIndex = _regions.Count - 1;
        RefreshProperties();
        StatusText.Text = $"Accepted '{name}' ({suggestion.Confidence:P0}). Review its boundary and save the project.";
    }

    private void RefreshSuggestionReviewList()
    {
        RegionSuggestionListBox.Items.Clear();
        foreach (var suggestion in _regionSuggestions)
            RegionSuggestionListBox.Items.Add(
                $"{suggestion.Region.Name} · {suggestion.Confidence:P0} · {suggestion.Region.Width}×{suggestion.Region.Height}");
    }

    private void AddRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || _selection is null)
        {
            StatusText.Text = "First use Rectangle select to mark an area on the carpet.";
            return;
        }
        var name = RegionNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "Enter a name for this region.", "Region name", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var kind = (CarpetRegionKind)Math.Clamp(RegionKindBox.SelectedIndex, 0, 5);
        var policy = GetResizePolicy(kind);
        try
        {
            _regions.Add(new CarpetRegion(name, kind, _selection.Left, _selection.Top,
                _selection.Width, _selection.Height, policy));
            RenderRegions();
            RefreshProperties();
            StatusText.Text = $"Region '{name}' added. Save project to keep it.";
        }
        catch (ArgumentException ex) { ShowError("Add region failed", ex); }
    }

    private static RegionResizePolicy GetResizePolicy(CarpetRegionKind kind) => kind switch
    {
        CarpetRegionKind.Border => RegionResizePolicy.RepeatPattern,
        CarpetRegionKind.Corner => RegionResizePolicy.FitToBounds,
        CarpetRegionKind.Custom => RegionResizePolicy.Independent,
        CarpetRegionKind.Field => RegionResizePolicy.FitToBounds,
        _ => RegionResizePolicy.PreserveAspect
    };

    private void RegionOverlay_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_currentDocument is null || sender is not FrameworkElement element ||
            element.Tag is not ValueTuple<int, string> dragInfo ||
            (uint)dragInfo.Item1 >= (uint)_regions.Count)
            return;

        _activeRegionDragIndex = dragInfo.Item1;
        _activeRegionDragHandle = dragInfo.Item2;
        _regionDragOriginal = _regions[_activeRegionDragIndex];
        _regionDragStart = e.GetPosition(RegionOverlay);
        RegionListBox.SelectedIndex = _activeRegionDragIndex;
        element.CaptureMouse();
        e.Handled = true;
        StatusText.Text = _activeRegionDragHandle == "move"
            ? "Dragging region. Release to save its new position."
            : "Resizing region. Release to apply the new knot bounds.";
    }

    private void RegionOverlay_MouseMove(object sender, MouseEventArgs e)
    {
        if (_activeRegionDragIndex < 0 || _regionDragOriginal is null ||
            _currentDocument is null || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(RegionOverlay);
        var dx = (int)Math.Round(current.X - _regionDragStart.X);
        var dy = (int)Math.Round(current.Y - _regionDragStart.Y);
        var original = _regionDragOriginal;
        var x = original.X;
        var y = original.Y;
        var width = original.Width;
        var height = original.Height;
        var maxWidth = _currentDocument.Grid.Width;
        var maxHeight = _currentDocument.Grid.Height;

        if (_activeRegionDragHandle == "move")
        {
            x = Math.Clamp(original.X + dx, 0, maxWidth - width);
            y = Math.Clamp(original.Y + dy, 0, maxHeight - height);
        }
        else
        {
            if (_activeRegionDragHandle.Contains('w'))
            {
                var right = original.X + original.Width;
                x = Math.Clamp(original.X + dx, 0, right - 1);
                width = right - x;
            }
            if (_activeRegionDragHandle.Contains('e'))
                width = Math.Clamp(original.Width + dx, 1, maxWidth - original.X);
            if (_activeRegionDragHandle.Contains('n'))
            {
                var bottom = original.Y + original.Height;
                y = Math.Clamp(original.Y + dy, 0, bottom - 1);
                height = bottom - y;
            }
            if (_activeRegionDragHandle.Contains('s'))
                height = Math.Clamp(original.Height + dy, 1, maxHeight - original.Y);
        }

        var preview = new CarpetRegion(original.Name, original.Kind, x, y, width, height, original.ResizePolicy);
        _regions[_activeRegionDragIndex] = preview;
        RegionXBox.Text = x.ToString();
        RegionYBox.Text = y.ToString();
        RegionWidthBox.Text = width.ToString();
        RegionHeightBox.Text = height.ToString();

        foreach (var shape in RegionOverlay.Children.OfType<FrameworkElement>())
        {
            if (shape.Tag is not ValueTuple<int, string> tag || tag.Item1 != _activeRegionDragIndex)
                continue;
            if (tag.Item2 == "move")
            {
                if (shape is Rectangle outline)
                {
                    outline.Width = width;
                    outline.Height = height;
                    Canvas.SetLeft(outline, x);
                    Canvas.SetTop(outline, y);
                }
            }
            else if (shape is Rectangle grip)
            {
                var name = tag.Item2;
                var left = name.Contains('w') ? x - 4 :
                    name.Contains('e') ? x + width - 4 : x + width / 2d - 4;
                var top = name.Contains('n') ? y - 4 :
                    name.Contains('s') ? y + height - 4 : y + height / 2d - 4;
                Canvas.SetLeft(grip, left);
                Canvas.SetTop(grip, top);
            }
        }
        e.Handled = true;
    }

    private void RegionOverlay_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_activeRegionDragIndex < 0 || sender is not UIElement element) return;
        element.ReleaseMouseCapture();
        var index = _activeRegionDragIndex;
        _activeRegionDragIndex = -1;
        _activeRegionDragHandle = "";
        _regionDragOriginal = null;
        RenderRegions();
        RegionListBox.SelectedIndex = index;
        RefreshProperties();
        StatusText.Text = "Region bounds updated on the knot map. Save the project to keep the change.";
        e.Handled = true;
    }

    private void ApplyRecommendedRegionPolicy_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a carpet region before applying a recommended resize policy.";
            return;
        }

        var index = RegionListBox.SelectedIndex;
        var current = _regions[index];
        var adjusted = CarpetResizePolicyAdvisor.ApplyRecommendation(current);
        _regions[index] = adjusted;
        RenderRegions();
        RegionListBox.SelectedIndex = index;
        RefreshProperties();
        StatusText.Text = $"Recommended policy for '{adjusted.Name}': {adjusted.ResizePolicy}. {CarpetResizePolicyAdvisor.Recommend(adjusted.Kind).Reason} Save project to keep the change.";
    }

    private void RegionListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var index = RegionListBox.SelectedIndex;
        if ((uint)index >= (uint)_regions.Count) return;
        var region = _regions[index];
        RegionNameBox.Text = region.Name;
        RegionKindBox.SelectedIndex = (int)region.Kind;
        RegionResizePolicyBox.SelectedIndex = (int)region.ResizePolicy;
        RegionXBox.Text = region.X.ToString();
        RegionYBox.Text = region.Y.ToString();
        RegionWidthBox.Text = region.Width.ToString();
        RegionHeightBox.Text = region.Height.ToString();
    }

    private void UpdateRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a region from the list before editing it.";
            return;
        }
        if (!int.TryParse(RegionXBox.Text, out var x) ||
            !int.TryParse(RegionYBox.Text, out var y) ||
            !int.TryParse(RegionWidthBox.Text, out var width) ||
            !int.TryParse(RegionHeightBox.Text, out var height) ||
            x < 0 || y < 0 || width <= 0 || height <= 0)
        {
            MessageBox.Show(this, "Enter valid non-negative X/Y coordinates and positive width/height.", "Invalid region bounds", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var name = RegionNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "Enter a name for this region.", "Region name", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var kind = (CarpetRegionKind)Math.Clamp(RegionKindBox.SelectedIndex, 0, 4);
        try
        {
            var policy = (RegionResizePolicy)Math.Clamp(RegionResizePolicyBox.SelectedIndex, 0, 4);
            var updated = new CarpetRegion(name, kind, x, y, width, height, policy);
            updated.ValidateAgainst(_currentDocument.Grid);
            var index = RegionListBox.SelectedIndex;
            _regions[index] = updated;
            RenderRegions();
            RegionListBox.SelectedIndex = index;
            RefreshProperties();
            StatusText.Text = $"Updated region '{name}'. Save project to keep the change.";
        }
        catch (ArgumentException ex)
        {
            ShowError("Update region failed", ex);
        }
    }

    private void DuplicateRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a region before duplicating it.";
            return;
        }

        var source = _regions[RegionListBox.SelectedIndex];
        var grid = _currentDocument.Grid;
        var x = source.X;
        var y = source.Y;

        // Prefer a one-knot offset while keeping the copy fully inside the map.
        if ((long)x + source.Width < grid.Width) x++;
        else if (x > 0) x--;
        if ((long)y + source.Height < grid.Height) y++;
        else if (y > 0) y--;

        var baseName = $"Copy of {source.Name}";
        var name = baseName;
        var suffix = 2;
        while (_regions.Any(region => string.Equals(region.Name, name, StringComparison.OrdinalIgnoreCase)))
            name = $"{baseName} ({suffix++})";

        try
        {
            var copy = new CarpetRegion(name, source.Kind, x, y, source.Width, source.Height,
                source.ResizePolicy);
            copy.ValidateAgainst(grid);
            _regions.Add(copy);
            RenderRegions();
            RegionListBox.SelectedIndex = _regions.Count - 1;
            RefreshProperties();
            StatusText.Text = $"Duplicated '{source.Name}' as '{name}'. Adjust its position and size, then save the project.";
        }
        catch (ArgumentException ex)
        {
            ShowError("Duplicate region failed", ex);
        }
    }

    private void CenterRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a region before centering it.";
            return;
        }

        var index = RegionListBox.SelectedIndex;
        var region = _regions[index];
        var grid = _currentDocument.Grid;
        var centeredX = (grid.Width - region.Width) / 2;
        var centeredY = (grid.Height - region.Height) / 2;

        _regions[index] = new CarpetRegion(region.Name, region.Kind, centeredX, centeredY,
            region.Width, region.Height, region.ResizePolicy);
        RenderRegions();
        RegionListBox.SelectedIndex = index;
        RefreshProperties();
        StatusText.Text = $"Centered region '{region.Name}' at ({centeredX}, {centeredY}). Save project to keep the change.";
    }

    private void FlipRegionHorizontal_Click(object sender, RoutedEventArgs e)
    {
        TransformSelectedRegion(horizontal: true);
    }

    private void FlipRegionVertical_Click(object sender, RoutedEventArgs e)
    {
        TransformSelectedRegion(horizontal: false);
    }

    private void TransformSelectedRegion(bool horizontal)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a region before mirroring it.";
            return;
        }

        var index = RegionListBox.SelectedIndex;
        var region = _regions[index];
        var grid = _currentDocument.Grid;
        var x = horizontal ? grid.Width - region.X - region.Width : region.X;
        var y = horizontal ? region.Y : grid.Height - region.Y - region.Height;

        _regions[index] = new CarpetRegion(region.Name, region.Kind, x, y,
            region.Width, region.Height, region.ResizePolicy);
        RenderRegions();
        RegionListBox.SelectedIndex = index;
        RefreshProperties();
        var direction = horizontal ? "horizontally" : "vertically";
        StatusText.Text = $"Mirrored region '{region.Name}' {direction}. Save project to keep the change.";
    }

    private void CreateFourCorners_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a corner region before creating the four-corner set.";
            return;
        }

        var source = _regions[RegionListBox.SelectedIndex];
        if (source.Kind != CarpetRegionKind.Corner)
        {
            StatusText.Text = "The selected region must have the Corner type.";
            return;
        }

        var grid = _currentDocument.Grid;
        var positions = new[]
        {
            (X: 0, Y: 0, Suffix: "Top-left"),
            (X: grid.Width - source.Width, Y: 0, Suffix: "Top-right"),
            (X: 0, Y: grid.Height - source.Height, Suffix: "Bottom-left"),
            (X: grid.Width - source.Width, Y: grid.Height - source.Height, Suffix: "Bottom-right")
        };

        var added = 0;
        foreach (var position in positions)
        {
            var alreadyExists = _regions.Any(region =>
                region.Kind == CarpetRegionKind.Corner &&
                region.X == position.X && region.Y == position.Y &&
                region.Width == source.Width && region.Height == source.Height);
            if (alreadyExists) continue;

            var baseName = $"{source.Name} — {position.Suffix}";
            var name = baseName;
            var suffix = 2;
            while (_regions.Any(region =>
                string.Equals(region.Name, name, StringComparison.OrdinalIgnoreCase)))
                name = $"{baseName} ({suffix++})";

            var corner = new CarpetRegion(name, CarpetRegionKind.Corner,
                position.X, position.Y, source.Width, source.Height, source.ResizePolicy);
            corner.ValidateAgainst(grid);
            _regions.Add(corner);
            added++;
        }

        RenderRegions();
        if (_regions.Count > 0) RegionListBox.SelectedIndex = _regions.Count - 1;
        RefreshProperties();
        StatusText.Text = added == 0
            ? "All four corner positions already have matching regions."
            : $"Created {added} corner region(s). Review the four corners and save the project.";
    }

    private void CreateFourSideBorder_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a border region before creating the four-side border.";
            return;
        }

        var source = _regions[RegionListBox.SelectedIndex];
        if (source.Kind != CarpetRegionKind.Border)
        {
            StatusText.Text = "The selected region must have the Border type.";
            return;
        }

        var grid = _currentDocument.Grid;
        var positions = new[]
        {
            (X: 0, Y: 0, Width: grid.Width, Height: source.Height, Suffix: "Top"),
            (X: 0, Y: grid.Height - source.Height, Width: grid.Width, Height: source.Height, Suffix: "Bottom"),
            (X: 0, Y: 0, Width: source.Width, Height: grid.Height, Suffix: "Left"),
            (X: grid.Width - source.Width, Y: 0, Width: source.Width, Height: grid.Height, Suffix: "Right")
        };

        var added = 0;
        foreach (var position in positions)
        {
            var exists = _regions.Any(region =>
                region.Kind == CarpetRegionKind.Border &&
                region.X == position.X && region.Y == position.Y &&
                region.Width == position.Width && region.Height == position.Height);
            if (exists) continue;

            var baseName = $"{source.Name} — {position.Suffix}";
            var name = baseName;
            var suffix = 2;
            while (_regions.Any(region =>
                string.Equals(region.Name, name, StringComparison.OrdinalIgnoreCase)))
                name = $"{baseName} ({suffix++})";

            var border = new CarpetRegion(name, CarpetRegionKind.Border,
                position.X, position.Y, position.Width, position.Height,
                RegionResizePolicy.RepeatPattern);
            border.ValidateAgainst(grid);
            _regions.Add(border);
            added++;
        }

        RenderRegions();
        if (_regions.Count > 0) RegionListBox.SelectedIndex = _regions.Count - 1;
        RefreshProperties();
        StatusText.Text = added == 0
            ? "All four border sides already exist."
            : $"Created {added} border side(s). Review the frame and save the project.";
    }

    private void CreateInnerFrame_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null || RegionListBox.SelectedIndex < 0)
        {
            StatusText.Text = "Select a region to use as the inner frame boundary.";
            return;
        }

        if (!int.TryParse(InnerFrameThicknessBox.Text, out var thickness) || thickness <= 0)
        {
            MessageBox.Show(this, "Enter a positive frame thickness in knots.", "Invalid frame thickness",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var source = _regions[RegionListBox.SelectedIndex];
        if ((long)thickness * 2 >= source.Width || (long)thickness * 2 >= source.Height)
        {
            MessageBox.Show(this, "The selected region must be wider and taller than twice the frame thickness.",
                "Region too small", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var innerHeight = source.Height - 2 * thickness;
        var positions = new[]
        {
            (X: source.X, Y: source.Y, Width: source.Width, Height: thickness, Suffix: "Top"),
            (X: source.X, Y: source.Y + source.Height - thickness, Width: source.Width, Height: thickness, Suffix: "Bottom"),
            (X: source.X, Y: source.Y + thickness, Width: thickness, Height: innerHeight, Suffix: "Left"),
            (X: source.X + source.Width - thickness, Y: source.Y + thickness, Width: thickness, Height: innerHeight, Suffix: "Right")
        };

        var added = 0;
        foreach (var position in positions)
        {
            var exists = _regions.Any(region =>
                region.Kind == CarpetRegionKind.Border &&
                region.X == position.X && region.Y == position.Y &&
                region.Width == position.Width && region.Height == position.Height);
            if (exists) continue;

            var baseName = $"{source.Name} — Inner {position.Suffix}";
            var name = baseName;
            var suffix = 2;
            while (_regions.Any(region =>
                string.Equals(region.Name, name, StringComparison.OrdinalIgnoreCase)))
                name = $"{baseName} ({suffix++})";

            var frameSide = new CarpetRegion(name, CarpetRegionKind.Border,
                position.X, position.Y, position.Width, position.Height,
                RegionResizePolicy.RepeatPattern);
            frameSide.ValidateAgainst(_currentDocument.Grid);
            _regions.Add(frameSide);
            added++;
        }

        RenderRegions();
        if (_regions.Count > 0) RegionListBox.SelectedIndex = _regions.Count - 1;
        RefreshProperties();
        StatusText.Text = added == 0
            ? "Matching inner frame sides already exist."
            : $"Created {added} inner frame side(s), {thickness} knot(s) thick. Review and save the project.";
    }

    private void RemoveRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_regions.Count == 0) return;
        var index = RegionListBox.SelectedIndex >= 0 ? RegionListBox.SelectedIndex : _regions.Count - 1;
        var removed = _regions[index].Name;
        _regions.RemoveAt(index);
        RenderRegions();
        RefreshProperties();
        StatusText.Text = $"Removed region '{removed}'. Save project to keep the change.";
    }

    private void RenderRegions()
    {
        RegionOverlay.Children.Clear();
        var previousSelection = RegionListBox.SelectedIndex;
        RegionListBox.Items.Clear();
        for (var index = 0; index < _regions.Count; index++)
        {
            var region = _regions[index];
            RegionListBox.Items.Add($"{index + 1}. {region.Name} — {region.Kind} · {region.ResizePolicy} ({region.Width} × {region.Height})");
            var color = region.Kind switch
            {
                CarpetRegionKind.Medallion => Brushes.Gold,
                CarpetRegionKind.Corner => Brushes.DeepSkyBlue,
                CarpetRegionKind.Border => Brushes.Orange,
                CarpetRegionKind.Motif => Brushes.LimeGreen,
                _ => Brushes.Violet
            };
            var outline = new Rectangle
            {
                Width = region.Width,
                Height = region.Height,
                Stroke = color,
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)),
                Cursor = Cursors.SizeAll,
                Tag = (index, "move"),
                ToolTip = $"{region.Name} — {region.Kind}. Drag inside to move; drag a square handle to resize."
            };
            outline.MouseLeftButtonDown += RegionOverlay_MouseLeftButtonDown;
            outline.MouseMove += RegionOverlay_MouseMove;
            outline.MouseLeftButtonUp += RegionOverlay_MouseLeftButtonUp;
            Canvas.SetLeft(outline, region.X);
            Canvas.SetTop(outline, region.Y);
            RegionOverlay.Children.Add(outline);

            // Eight resize grips let the user adjust the region directly on the knot map.
            foreach (var grip in new[] { "nw", "n", "ne", "e", "se", "s", "sw", "w" })
            {
                var handle = new Rectangle
                {
                    Width = 8,
                    Height = 8,
                    Fill = color,
                    Stroke = Brushes.Black,
                    StrokeThickness = 0.7,
                    Cursor = grip is "n" or "s" ? Cursors.SizeNS :
                        grip is "e" or "w" ? Cursors.SizeWE :
                        grip is "nw" or "se" ? Cursors.SizeNWSE : Cursors.SizeNESW,
                    Tag = (index, grip),
                    ToolTip = $"Resize {region.Name}"
                };
                handle.MouseLeftButtonDown += RegionOverlay_MouseLeftButtonDown;
                handle.MouseMove += RegionOverlay_MouseMove;
                handle.MouseLeftButtonUp += RegionOverlay_MouseLeftButtonUp;
                var left = grip.Contains('w') ? region.X - 4 :
                    grip.Contains('e') ? region.X + region.Width - 4 : region.X + region.Width / 2d - 4;
                var top = grip.Contains('n') ? region.Y - 4 :
                    grip.Contains('s') ? region.Y + region.Height - 4 : region.Y + region.Height / 2d - 4;
                Canvas.SetLeft(handle, left);
                Canvas.SetTop(handle, top);
                RegionOverlay.Children.Add(handle);
            }
        }

        // Lower-confidence proposals remain visible as dashed review overlays.
        foreach (var suggestion in _regionSuggestions.Where(item => item.Confidence < 0.5))
        {
            var region = suggestion.Region;
            var alreadySaved = _regions.Any(existing => existing.Kind == region.Kind &&
                existing.X == region.X && existing.Y == region.Y &&
                existing.Width == region.Width && existing.Height == region.Height);
            if (alreadySaved) continue;

            var color = region.Kind switch
            {
                CarpetRegionKind.Medallion => Brushes.Gold,
                CarpetRegionKind.Corner => Brushes.DeepSkyBlue,
                CarpetRegionKind.Border => Brushes.Orange,
                CarpetRegionKind.Motif => Brushes.LimeGreen,
                _ => Brushes.Violet
            };
            var candidate = new Rectangle
            {
                IsHitTestVisible = false,
                Width = region.Width,
                Height = region.Height,
                Stroke = color,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 5, 3 },
                Fill = Brushes.Transparent,
                ToolTip = $"Review suggestion: {region.Name} — {suggestion.Confidence:P0}. {suggestion.Evidence}"
            };
            Canvas.SetLeft(candidate, region.X);
            Canvas.SetTop(candidate, region.Y);
            RegionOverlay.Children.Add(candidate);

            var label = new TextBlock
            {
                Text = $"? {region.Name} ({suggestion.Confidence:P0})",
                Foreground = color,
                Background = new SolidColorBrush(Color.FromArgb(205, 24, 28, 35)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(3, 1, 3, 1),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(label, region.X);
            Canvas.SetTop(label, region.Y);
            RegionOverlay.Children.Add(label);
        }

        if (_regions.Count > 0)
            RegionListBox.SelectedIndex = Math.Clamp(previousSelection, 0, _regions.Count - 1);
    }


    private void RecordYarnConsumption_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before recording project yarn consumption.";
            return;
        }

        if (!double.TryParse(YarnWastePercentBox.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out var wastePercent) ||
            !double.IsFinite(wastePercent) || wastePercent < 0 || wastePercent > 500)
        {
            MessageBox.Show(this, "Enter a waste allowance from 0 to 500 percent.",
                "Invalid waste allowance", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var snapshot = new CarpetDocument(_currentDocument.Name, _currentDocument.Grid,
                _currentDocument.Palette, _currentDocument.Density, _regions, _yarnProfiles,
                _currentDocument.YarnStockMovements);
            YarnConsumptionEstimate estimate;
            if (_yarnProfiles.Count > 0)
            {
                estimate = YarnConsumptionEstimator.Estimate(snapshot, _yarnProfiles, wastePercent);
            }
            else
            {
                if (!double.TryParse(YarnGramsPerThousandBox.Text,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var calibration) ||
                    !double.IsFinite(calibration) || calibration <= 0)
                {
                    MessageBox.Show(this,
                        "Set per-color yarn profiles or enter a shared grams-per-1,000-knots calibration first.",
                        "Yarn calibration required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                estimate = YarnConsumptionEstimator.Estimate(snapshot, calibration, wastePercent);
            }

            var dialog = new YarnConsumptionPostingWindow(snapshot, estimate) { Owner = this };
            if (dialog.ShowDialog() != true) return;

            _currentDocument = new CarpetDocument(snapshot.Name, snapshot.Grid, snapshot.Palette,
                snapshot.Density, snapshot.Regions, _yarnProfiles, dialog.Movements);
            StatusText.Text = $"Recorded yarn consumption for {_currentDocument.Name}: " +
                $"{dialog.Movements.Count - snapshot.YarnStockMovements.Count} movement(s) added.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Yarn consumption posting failed", ex);
        }
    }

    private void ManageYarnStockLedger_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before recording yarn stock movements.";
            return;
        }

        try
        {
            var snapshot = new CarpetDocument(_currentDocument.Name, _currentDocument.Grid,
                _currentDocument.Palette, _currentDocument.Density, _regions, _yarnProfiles,
                _currentDocument.YarnStockMovements);
            var dialog = new YarnStockLedgerWindow(snapshot) { Owner = this };
            if (dialog.ShowDialog() != true) return;

            _currentDocument = new CarpetDocument(snapshot.Name, snapshot.Grid, snapshot.Palette,
                snapshot.Density, snapshot.Regions, _yarnProfiles, dialog.Movements);
            StatusText.Text = $"Yarn stock ledger updated: {dialog.Movements.Count} movement(s) recorded.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Yarn stock ledger update failed", ex);
        }
    }

    private void ManageYarnProfiles_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before managing yarn profiles.";
            return;
        }

        var analysis = CarpetAnalyzer.Analyze(_currentDocument);
        if (analysis.OmittedColorCount > 0)
        {
            MessageBox.Show(this,
                $"This project uses {analysis.UsedColorCount:N0} distinct colors, above the interactive yarn-profile limit of {CarpetAnalyzer.MaximumDetailedColorCount:N0}. Convert the image to a 1–256 color weaving palette before assigning yarn profiles.",
                "Too many colors for yarn profiles",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            StatusText.Text = "Yarn profiles not opened: reduce the source image to a weaving palette first.";
            return;
        }

        var usedColors = analysis.Colors.Where(color => color.KnotCount > 0).ToArray();
        var dialog = new Window
        {
            Title = "Yarn profiles and inventory",
            Owner = this,
            Width = 820,
            Height = 650,
            MinWidth = 600,
            MinHeight = 400,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = new SolidColorBrush(Color.FromRgb(32, 36, 44)),
            Foreground = Brushes.White
        };

        var root = new DockPanel { Margin = new Thickness(14) };
        var help = new TextBlock
        {
            Text = "For each used color, enter material, grams per 1,000 knots, stock, price per kilogram, and package weight in grams. Use 0 for package weight to inherit the shared package weight.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        };
        DockPanel.SetDock(help, Dock.Top);
        root.Children.Add(help);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };
        var save = new Button { Content = "Save profiles", Padding = new Thickness(14, 7, 14, 7), MinWidth = 110 };
        var cancel = new Button { Content = "Cancel", Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(8, 0, 0, 0) };
        footer.Children.Add(save);
        footer.Children.Add(cancel);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var fields = new Dictionary<int, (TextBox Material, TextBox Calibration, TextBox Stock, TextBox Price, TextBox Package)>();
        var columnLabels = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        columnLabels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
        for (var i = 0; i < 4; i++)
            columnLabels.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var labels = new[] { "Material", "g / 1,000 knots", "Stock (g)", "Price / kg", "Pack (g)" };
        for (var i = 0; i < labels.Length; i++)
        {
            var label = new TextBlock
            {
                Text = labels[i],
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.LightGray,
                Margin = new Thickness(0, 0, 5, 0),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(label, i);
            columnLabels.Children.Add(label);
        }
        var rows = new StackPanel();
        foreach (var usage in usedColors)
        {
            _yarnProfiles.TryGetValue(usage.PaletteIndex, out var existing);
            var color = usage.Color;
            var section = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            var title = new TextBlock
            {
                Text = $"Palette {usage.PaletteIndex}  #{color.Red:X2}{color.Green:X2}{color.Blue:X2}  —  {usage.KnotCount:N0} knots",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 5)
            };
            section.Children.Add(title);
            var row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var material = new TextBox { Text = existing?.MaterialName ?? "Wool", Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(5) };
            var calibration = new TextBox { Text = existing?.GramsPerThousandKnots.ToString(System.Globalization.CultureInfo.CurrentCulture) ?? "", ToolTip = "grams per 1,000 knots", Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(5) };
            var stock = new TextBox { Text = (existing?.InventoryGrams ?? 0).ToString(System.Globalization.CultureInfo.CurrentCulture), ToolTip = "available stock in grams", Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(5) };
            var price = new TextBox { Text = (existing?.PricePerKilogram ?? 0).ToString(System.Globalization.CultureInfo.CurrentCulture), ToolTip = "purchase price per kilogram", Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(5) };
            var package = new TextBox { Text = (existing?.PackageWeightGrams ?? 0).ToString(System.Globalization.CultureInfo.CurrentCulture), ToolTip = "package weight in grams; 0 inherits shared default", Padding = new Thickness(5) };
            Grid.SetColumn(material, 0);
            Grid.SetColumn(calibration, 1);
            Grid.SetColumn(stock, 2);
            Grid.SetColumn(price, 3);
            Grid.SetColumn(package, 4);
            row.Children.Add(material);
            row.Children.Add(calibration);
            row.Children.Add(stock);
            row.Children.Add(price);
            row.Children.Add(package);
            section.Children.Add(row);
            rows.Children.Add(section);
            fields.Add(usage.PaletteIndex, (material, calibration, stock, price, package));
        }

        var rowsHost = new StackPanel();
        rowsHost.Children.Add(columnLabels);
        rowsHost.Children.Add(rows);
        root.Children.Add(new ScrollViewer
        {
            Content = rowsHost,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        dialog.Content = root;
        cancel.Click += (_, _) => dialog.DialogResult = false;
        save.Click += (_, _) =>
        {
            var updated = new Dictionary<int, YarnMaterialProfile>();
            foreach (var pair in fields)
            {
                var value = pair.Value;
                if (string.IsNullOrWhiteSpace(value.Material.Text) ||
                    !double.TryParse(value.Calibration.Text, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var grams) ||
                    !double.IsFinite(grams) || grams <= 0 ||
                    !double.TryParse(value.Stock.Text, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var inventory) ||
                    !double.IsFinite(inventory) || inventory < 0 ||
                    !double.TryParse(value.Price.Text, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var pricePerKilogram) ||
                    !double.IsFinite(pricePerKilogram) || pricePerKilogram < 0 ||
                    !double.TryParse(value.Package.Text, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var packageWeight) ||
                    !double.IsFinite(packageWeight) || packageWeight < 0)
                {
                    MessageBox.Show(dialog,
                        $"Check material, calibration, stock, price, and package weight (zero or greater) for palette index {pair.Key}.",
                        "Invalid yarn profile", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                updated[pair.Key] = new YarnMaterialProfile(value.Material.Text.Trim(), grams, inventory, pricePerKilogram, packageWeight);
            }

            _yarnProfiles.Clear();
            foreach (var pair in updated) _yarnProfiles.Add(pair.Key, pair.Value);
            dialog.DialogResult = true;
        };

        if (dialog.ShowDialog() == true)
            StatusText.Text = $"Saved yarn profiles for {_yarnProfiles.Count} used palette color(s).";
    }

    private bool TryGetYarnPackageWeight(out double packageGrams)
    {
        if (double.TryParse(YarnPackageGramsBox.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out packageGrams) &&
            double.IsFinite(packageGrams) && packageGrams > 0)
            return true;

        MessageBox.Show(this, "Enter a package or skein weight greater than zero grams.",
            "Invalid yarn package weight", MessageBoxButton.OK, MessageBoxImage.Warning);
        YarnPackageGramsBox.Focus();
        return false;
    }

    private (YarnColorEstimate Color, YarnPurchasePlan Plan)[] BuildYarnPackagePlans(
        YarnConsumptionEstimate estimate, double defaultPackageGrams)
    {
        return estimate.Colors.Select(color =>
        {
            _yarnProfiles.TryGetValue(color.PaletteIndex, out var profile);
            var plan = YarnPurchasePlanner.PlanForMaterial(
                color.PurchaseGrams, defaultPackageGrams, profile);
            return (Color: color, Plan: plan);
        }).ToArray();
    }

    private void CalculateYarn_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before calculating yarn consumption.";
            return;
        }

        if (!double.TryParse(YarnWastePercentBox.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out var wastePercent) ||
            !double.IsFinite(wastePercent) || wastePercent < 0 || wastePercent > 500)
        {
            MessageBox.Show(this, "Enter a waste allowance from 0 to 500 percent.",
                "Invalid waste allowance", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            YarnConsumptionEstimate estimate;
            var hasProfiles = _yarnProfiles.Count > 0;
            if (hasProfiles)
            {
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, _yarnProfiles, wastePercent);
            }
            else
            {
                if (!double.TryParse(YarnGramsPerThousandBox.Text,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var gramsPerThousand) ||
                    !double.IsFinite(gramsPerThousand) || gramsPerThousand <= 0)
                {
                    MessageBox.Show(this,
                        "Enter one shared calibration, or use Manage yarn profiles and stock to set a separate value for each used color.",
                        "Yarn calibration required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, gramsPerThousand, wastePercent);
            }

            if (!double.TryParse(YarnPackageGramsBox.Text,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.CurrentCulture, out var packageGrams) ||
                !double.IsFinite(packageGrams) || packageGrams <= 0)
            {
                MessageBox.Show(this, "Enter a package weight greater than zero grams.",
                    "Invalid yarn package weight", MessageBoxButton.OK, MessageBoxImage.Warning);
                YarnPackageGramsBox.Focus();
                return;
            }

            var packagePlans = BuildYarnPackagePlans(estimate, packageGrams);
            var totalPackages = packagePlans.Sum(item => item.Plan.PackagesToBuy);
            var totalPurchased = packagePlans.Sum(item => item.Plan.PurchasedGrams);
            var totalSurplus = packagePlans.Sum(item => item.Plan.SurplusGrams);
            var packageCost = packagePlans.Sum(item => item.Plan.EstimatedCost);
            var colorLines = packagePlans
                .OrderByDescending(item => item.Plan.RequiredGrams)
                .Select(item => $"#{item.Color.Color.Red:X2}{item.Color.Color.Green:X2}{item.Color.Color.Blue:X2} " +
                    $"({item.Color.MaterialName}): need {item.Plan.RequiredGrams:N1} g; " +
                    $"buy {item.Plan.PackagesToBuy} × {item.Plan.PackageGrams:N0} g = {item.Plan.PurchasedGrams:N1} g; " +
                    $"surplus {item.Plan.SurplusGrams:N1} g; cost {item.Plan.EstimatedCost:N0}");
            var message = $"Total knots: {estimate.TotalKnots:N0}\n" +
                $"Base yarn: {estimate.BaseGrams:N1} g\n" +
                $"Waste allowance ({wastePercent:0.##}%): {estimate.WasteGrams:N1} g\n" +
                $"Estimated total: {estimate.TotalGrams:N1} g ({estimate.TotalGrams / 1000d:N3} kg)\n" +
                $"Available stock: {estimate.TotalInventoryGrams:N1} g\n" +
                $"Net purchase requirement: {estimate.TotalPurchaseGrams:N1} g\n" +
                $"Shared default package size: {packageGrams:N1} g; packages to buy: {totalPackages:N0}\n" +
                $"Purchased mass: {totalPurchased:N1} g; surplus: {totalSurplus:N1} g\n" +
                $"Package-based estimated cost: {packageCost:N0} (currency follows entered price)\n\n" +
                "Purchase plan by palette color:\n" + string.Join("\n", colorLines);
            MessageBox.Show(this, message, "Yarn consumption and stock estimate",
                MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = $"Yarn estimate: {estimate.TotalGrams:N1} g; packages to buy {totalPackages:N0}; package-based cost {packageCost:N0}.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Yarn calculation failed", ex);
        }
    }

    private void PrintYarnReport_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before printing a yarn report.";
            return;
        }

        if (!double.TryParse(YarnWastePercentBox.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out var wastePercent) ||
            !double.IsFinite(wastePercent) || wastePercent < 0 || wastePercent > 500)
        {
            MessageBox.Show(this, "Enter a waste allowance from 0 to 500 percent.",
                "Invalid waste allowance", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        YarnConsumptionEstimate estimate;
        try
        {
            if (_yarnProfiles.Count > 0)
            {
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, _yarnProfiles, wastePercent);
            }
            else
            {
                if (!double.TryParse(YarnGramsPerThousandBox.Text,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var calibration) ||
                    !double.IsFinite(calibration) || calibration <= 0)
                {
                    MessageBox.Show(this,
                        "Set yarn profiles for each used color, or enter a shared grams-per-1,000-knots calibration.",
                        "Yarn calibration required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, calibration, wastePercent);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Yarn report calculation failed", ex);
            return;
        }

        if (!TryGetYarnPackageWeight(out var packageGrams)) return;
        var packagePlans = BuildYarnPackagePlans(estimate, packageGrams);
        var totalPackages = packagePlans.Sum(item => item.Plan.PackagesToBuy);
        var totalPurchasedGrams = packagePlans.Sum(item => item.Plan.PurchasedGrams);
        var totalSurplusGrams = packagePlans.Sum(item => item.Plan.SurplusGrams);
        var packageBasedCost = packagePlans.Sum(item => item.Plan.EstimatedCost);

        var currencyUnit = YarnCurrencyUnitBox.Text.Trim();
        if (packageBasedCost > 0 && string.IsNullOrWhiteSpace(currencyUnit))
        {
            MessageBox.Show(this, "Enter the currency name used for the purchase prices (for example, toman or euro).",
                "Currency unit required", MessageBoxButton.OK, MessageBoxImage.Warning);
            YarnCurrencyUnitBox.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(currencyUnit)) currencyUnit = "not specified";

        var analysis = CarpetAnalyzer.Analyze(_currentDocument);
        var document = new FlowDocument
        {
            PagePadding = new Thickness(36),
            ColumnWidth = 1000,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 10
        };
        document.Blocks.Add(new Paragraph(new Run("PERSIAN CARPET STUDIO — YARN & MATERIAL COST REPORT"))
        {
            FontSize = 17,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 12)
        });
        document.Blocks.Add(new Paragraph(new Run($"Project: {_currentDocument.Name}"))
        {
            FontSize = 13,
            FontWeight = FontWeights.SemiBold
        });
        document.Blocks.Add(new Paragraph(new Run(
            $"Map: {analysis.WidthKnots:N0} × {analysis.HeightKnots:N0} knots    " +
            $"Approx. size: {analysis.WidthCentimeters:0.0} × {analysis.HeightCentimeters:0.0} cm    " +
            $"Density: {_currentDocument.Density.Horizontal:0.##} × {_currentDocument.Density.Vertical:0.##} knots / 7 cm"))
        {
            Margin = new Thickness(0, 0, 0, 10)
        });

        var table = new Table { CellSpacing = 0 };
        var headers = new[] { "Color", "Material", "Knots", "Base (g)", "Waste (g)", "Stock (g)", "Need (g)", "Pack (g)", "Packages", "Bought (g)", "Surplus (g)", "Price/kg", $"Package cost ({currencyUnit})" };
        foreach (var _ in headers) table.Columns.Add(new TableColumn());
        var headerGroup = new TableRowGroup();
        var headerRow = new TableRow { Background = System.Windows.Media.Brushes.LightGray };
        foreach (var header in headers)
            headerRow.Cells.Add(new TableCell(new Paragraph(new Run(header)) { FontWeight = FontWeights.Bold, Margin = new Thickness(3) }));
        headerGroup.Rows.Add(headerRow);
        table.RowGroups.Add(headerGroup);

        var rows = new TableRowGroup();
        foreach (var item in packagePlans.OrderByDescending(item => item.Plan.RequiredGrams))
        {
            var color = item.Color;
            _yarnProfiles.TryGetValue(color.PaletteIndex, out var profile);
            var hex = $"#{color.Color.Red:X2}{color.Color.Green:X2}{color.Color.Blue:X2}";
            var row = new TableRow();
            var values = new[]
            {
                hex, color.MaterialName, color.KnotCount.ToString("N0"),
                color.Grams.ToString("N1"), (color.Grams * wastePercent / 100d).ToString("N1"),
                color.InventoryGrams.ToString("N1"), item.Plan.RequiredGrams.ToString("N1"),
                item.Plan.PackageGrams.ToString("N1"), item.Plan.PackagesToBuy.ToString("N0"), item.Plan.PurchasedGrams.ToString("N1"),
                item.Plan.SurplusGrams.ToString("N1"), (profile?.PricePerKilogram ?? 0).ToString("N0"),
                item.Plan.EstimatedCost.ToString("N0")
            };
            foreach (var value in values)
                row.Cells.Add(new TableCell(new Paragraph(new Run(value)) { Margin = new Thickness(3) }));
            rows.Rows.Add(row);
        }
        table.RowGroups.Add(rows);
        document.Blocks.Add(table);

        document.Blocks.Add(new Paragraph(new Run(
            $"TOTALS    Knots: {estimate.TotalKnots:N0}    Base yarn: {estimate.BaseGrams:N1} g    " +
            $"Waste: {estimate.WasteGrams:N1} g    Required: {estimate.TotalGrams:N1} g ({estimate.TotalGrams / 1000d:N3} kg)    " +
            $"Stock: {estimate.TotalInventoryGrams:N1} g    Need: {estimate.TotalPurchaseGrams:N1} g    " +
            $"Packages: {totalPackages:N0} across per-color package sizes    Purchased: {totalPurchasedGrams:N1} g    " +
            $"Surplus: {totalSurplusGrams:N1} g    Package cost: {packageBasedCost:N0} {currencyUnit}"))
        {
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 12, 0, 8)
        });
        document.Blocks.Add(new Paragraph(new Run(
            $"Estimate basis: measured calibration in grams per 1,000 knots; waste allowance {wastePercent:0.##}%. " +
            "Results are estimates and depend on the accuracy of the entered calibration, stock, and purchase prices."))
        {
            FontStyle = FontStyles.Italic,
            FontSize = 9
        });
        document.Blocks.Add(new Paragraph(new Run($"Generated: {DateTime.Now:g}"))
        {
            FontSize = 8,
            Foreground = System.Windows.Media.Brushes.Gray
        });

        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.PageSize = new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
            dialog.PrintDocument(paginator, $"Yarn report - {_currentDocument.Name}");
            StatusText.Text = "Yarn cost report sent to the selected printer.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ShowError("Yarn report print failed", ex);
        }
    }

    private void ExportYarnCsv_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before exporting a yarn report.";
            return;
        }

        if (!double.TryParse(YarnWastePercentBox.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.CurrentCulture, out var wastePercent) ||
            !double.IsFinite(wastePercent) || wastePercent < 0 || wastePercent > 500)
        {
            MessageBox.Show(this, "Enter a waste allowance from 0 to 500 percent.",
                "Invalid waste allowance", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        YarnConsumptionEstimate estimate;
        try
        {
            if (_yarnProfiles.Count > 0)
            {
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, _yarnProfiles, wastePercent);
            }
            else
            {
                if (!double.TryParse(YarnGramsPerThousandBox.Text,
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.CurrentCulture, out var calibration) ||
                    !double.IsFinite(calibration) || calibration <= 0)
                {
                    MessageBox.Show(this, "Set yarn profiles or enter a shared yarn calibration first.",
                        "Yarn calibration required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                estimate = YarnConsumptionEstimator.Estimate(_currentDocument, calibration, wastePercent);
            }
        }
        catch (ArgumentException ex)
        {
            ShowError("Yarn CSV export failed", ex);
            return;
        }

        if (!TryGetYarnPackageWeight(out var packageGrams)) return;
        var packagePlans = BuildYarnPackagePlans(estimate, packageGrams);
        var totalPackages = packagePlans.Sum(item => item.Plan.PackagesToBuy);
        var totalPurchasedGrams = packagePlans.Sum(item => item.Plan.PurchasedGrams);
        var totalSurplusGrams = packagePlans.Sum(item => item.Plan.SurplusGrams);
        var packageBasedCost = packagePlans.Sum(item => item.Plan.EstimatedCost);

        var currencyUnit = YarnCurrencyUnitBox.Text.Trim();
        if (packageBasedCost > 0 && string.IsNullOrWhiteSpace(currencyUnit))
        {
            MessageBox.Show(this, "Enter the currency unit used for purchase prices before exporting.",
                "Currency unit required", MessageBoxButton.OK, MessageBoxImage.Warning);
            YarnCurrencyUnitBox.Focus();
            return;
        }
        if (string.IsNullOrWhiteSpace(currencyUnit)) currencyUnit = "not specified";

        var dialog = new SaveFileDialog
        {
            Title = "Export yarn consumption and cost",
            FileName = $"{_currentDocument.Name}-yarn-report.csv",
            DefaultExt = ".csv",
            Filter = "CSV file (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) != true) return;

        static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
        var lines = new List<string>
        {
            Csv("Project") + "," + Csv(_currentDocument.Name),
            Csv("Currency unit") + "," + Csv(currencyUnit),
            Csv("Waste allowance (%)") + "," + wastePercent.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            "",
            string.Join(",", new[] { "Palette index", "Color", "Material", "Knots", "Base grams", "Waste grams", "Stock grams", "Net purchase need grams", "Package weight grams", "Packages to buy", "Purchased grams", "Surplus grams", "Price per kg", "Package-based estimated cost" }.Select(Csv))
        };
        foreach (var item in packagePlans.OrderByDescending(item => item.Plan.RequiredGrams))
        {
            var color = item.Color;
            _yarnProfiles.TryGetValue(color.PaletteIndex, out var profile);
            var fields = new[]
            {
                color.PaletteIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"#{color.Color.Red:X2}{color.Color.Green:X2}{color.Color.Blue:X2}",
                color.MaterialName,
                color.KnotCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                color.Grams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                (color.Grams * wastePercent / 100d).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                color.InventoryGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.RequiredGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.PackageGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.PackagesToBuy.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.PurchasedGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.SurplusGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
                (profile?.PricePerKilogram ?? 0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                item.Plan.EstimatedCost.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
            };
            lines.Add(string.Join(",", fields.Select(Csv)));
        }
        lines.Add("");
        lines.Add(Csv("Total knots") + "," + estimate.TotalKnots.ToString(System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Base yarn grams") + "," + estimate.BaseGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Waste grams") + "," + estimate.WasteGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Total required grams") + "," + estimate.TotalGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Available stock grams") + "," + estimate.TotalInventoryGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Net purchase need grams") + "," + estimate.TotalPurchaseGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Shared default package weight grams") + "," + packageGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Packages to buy") + "," + totalPackages.ToString(System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Purchased grams") + "," + totalPurchasedGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Surplus grams") + "," + totalSurplusGrams.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv($"Package-based estimated total cost ({currencyUnit})") + "," + packageBasedCost.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
        lines.Add(Csv("Note") + "," + Csv("Package quantities are rounded up independently for each palette color; estimates depend on measured calibration, stock, package weight, and entered prices."));

        try
        {
            File.WriteAllText(dialog.FileName, string.Join(Environment.NewLine, lines), new System.Text.UTF8Encoding(true));
            StatusText.Text = $"Yarn report exported: {dialog.FileName}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Yarn CSV export failed", ex);
        }
    }


    private async void CompareResizeQuality_Click(object sender, RoutedEventArgs e)
    {
        var referenceDialog = new OpenFileDialog
        {
            Title = "Choose the original/reference carpet project",
            Filter = "Persian Carpet Studio (*.pcstudio)|*.pcstudio",
            CheckFileExists = true
        };
        if (referenceDialog.ShowDialog(this) != true) return;

        var candidateDialog = new OpenFileDialog
        {
            Title = "Choose the resized/candidate carpet project",
            Filter = "Persian Carpet Studio (*.pcstudio)|*.pcstudio",
            CheckFileExists = true
        };
        if (candidateDialog.ShowDialog(this) != true) return;

        try
        {
            var reference = await CarpetProjectFile.LoadAsync(referenceDialog.FileName);
            var candidate = await CarpetProjectFile.LoadAsync(candidateDialog.FileName);
            var comparison = new CarpetResizeQualityComparisonWindow(
                reference, candidate,
                Path.GetFileName(referenceDialog.FileName),
                Path.GetFileName(candidateDialog.FileName))
            { Owner = this };
            comparison.ShowDialog();
            StatusText.Text = "Resize quality comparison completed.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or
                                   InvalidDataException or NotSupportedException or InvalidOperationException or
                                   System.Text.Json.JsonException)
        {
            ShowError("Resize quality comparison failed", ex);
        }
    }

    private void Preview3D_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var profileDialog = new CarpetSurfaceProfileWindow(_currentDocument) { Owner = this };
        if (profileDialog.ShowDialog() != true || profileDialog.Profiles is null) return;
        try
        {
            var preview = new Carpet3DPreviewWindow(
                _currentDocument, profileDialog.Profiles, profileDialog.AppliedPressureKPa) { Owner = this };
            preview.Show();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("3D surface preview failed", ex);
        }
    }

    private void PreviewRoom_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var profileDialog = new CarpetSurfaceProfileWindow(_currentDocument) { Owner = this };
        if (profileDialog.ShowDialog() != true || profileDialog.Profiles is null) return;
        try
        {
            var carpetWidth = _currentDocument.Grid.Width * 0.07 / _currentDocument.Density.Horizontal;
            var carpetLength = _currentDocument.Grid.Height * 0.07 / _currentDocument.Density.Vertical;
            var roomWidth = Math.Max(5, carpetWidth + 1.5);
            var roomLength = Math.Max(6, carpetLength + 1.5);
            var options = new CarpetRoomSceneOptions
            {
                RoomWidthMeters = roomWidth,
                RoomLengthMeters = roomLength,
                CarpetCenterXMeters = roomWidth / 2,
                CarpetCenterYMeters = roomLength / 2
            };
            var preview = new CarpetRoomPreviewWindow(
                _currentDocument, profileDialog.Profiles, options, profileDialog.AppliedPressureKPa) { Owner = this };
            preview.Show();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("Carpet room preview failed", ex);
        }
    }

    private void Analyze_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null) return;
        var report = CarpetAnalyzer.Analyze(_currentDocument);
        var topColors = report.Colors.Take(20)
            .Select(c => $"#{c.Color.Red:X2}{c.Color.Green:X2}{c.Color.Blue:X2}  {c.KnotCount:N0} knots  ({c.Percentage:0.00}%)")
            .ToArray();
        var colorDetails = report.OmittedColorCount > 0
            ? $"Detailed color rows omitted for memory safety ({report.OmittedColorCount:N0} distinct colors). Convert to a 1–256 color weaving palette for per-color yarn management."
            : string.Join("\n", topColors) +
              (report.Colors.Count > topColors.Length
                  ? $"\nShowing the 20 most-used colors of {report.UsedColorCount:N0}."
                  : string.Empty);
        var symmetry = CarpetSymmetryAnalyzer.Analyze(_currentDocument);
        var message = $"Total knots: {report.TotalKnots:N0}\nGrid: {report.WidthKnots:N0} × {report.HeightKnots:N0} knots\nApprox. physical size: {report.WidthCentimeters:0.0} × {report.HeightCentimeters:0.0} cm\nUsed colors: {report.UsedColorCount:N0}\n\nStructural symmetry (exact palette matches):\nHorizontal: {symmetry.HorizontalPercent:0.0}%\nVertical: {symmetry.VerticalPercent:0.0}%\n\nColor usage:\n" + colorDetails;
        MessageBox.Show(this, message, "Carpet analysis", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void AnalyzeFrameBands_Click(object sender, RoutedEventArgs e)
    {
        if (_currentDocument is null)
        {
            StatusText.Text = "Open a carpet map before analyzing its frame.";
            return;
        }

        try
        {
            var analyses = CarpetFrameBandAnalyzer.Analyze(_currentDocument.Grid);
            if (analyses.Count == 0)
            {
                MessageBox.Show(this,
                    "No confident four-sided frame band was detected. You can still define the border manually in Carpet Regions.",
                    "Frame analysis", MessageBoxButton.OK, MessageBoxImage.Information);
                StatusText.Text = "Frame analysis completed: no reliable band detected.";
                return;
            }

            var lines = analyses.Select(item =>
            {
                var band = item.Band;
                var sides = item.SideThickness;
                var repeat = band.RepeatPeriodKnots > 0
                    ? $"\n  Repeat: every {band.RepeatPeriodKnots} knots; {band.RepeatSideCount} side(s), {band.RepeatConfidence:P0}"
                    : "\n  Repeat: no stable motif period detected";
                var resizeGuidance = CarpetFrameBandResizeAdvisor.Recommend(band)
                    .Select(item => $"    {item.Side}: {item.Mode}" +
                        (item.Mode == CarpetFrameSideResizeMode.RepeatPattern
                            ? $" ({item.RepeatPeriodKnots}-knot period)"
                            : "") +
                        $" — {item.Reason}");
                return $"{band.Role} — layer {band.LayerIndex}\n  Inset: {band.Inset} knots; detected band: {band.Thickness} knots\n  Side thickness (T/B/L/R): {sides.Top}/{sides.Bottom}/{sides.Left}/{sides.Right} knots\n  Confidence: {band.Confidence:P0}{repeat}\n  Resize guidance (review before applying):\n" +
                       string.Join("\n", resizeGuidance) + $"\n  Evidence: {band.Evidence}";
            });
            var message = "Detected frame bands (analysis only; the knot map was not changed):\n\n" +
                          string.Join("\n\n", lines);
            MessageBox.Show(this, message, "Carpet frame analysis", MessageBoxButton.OK, MessageBoxImage.Information);
            StatusText.Text = $"Frame analysis completed: {analyses.Count} band(s) detected; source knots preserved.";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            ShowError("Frame analysis failed", ex);
        }
    }

    private void ShowError(string title, Exception exception) =>
        MessageBox.Show(this, exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
}