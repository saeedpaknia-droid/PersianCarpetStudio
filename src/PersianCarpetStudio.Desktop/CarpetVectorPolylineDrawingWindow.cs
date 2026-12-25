using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Mouse-driven vector polyline capture in carpet knot coordinates.</summary>
public sealed class CarpetVectorPolylineDrawingWindow : Window
{
    private readonly int _gridWidth;
    private readonly int _gridHeight;
    private readonly CarpetPalette _palette;
    private readonly Canvas _canvas = new() { Width = 900, Height = 600, Background = Brushes.White };
    private readonly ComboBox _color = new() { MinWidth = 220 };
    private readonly CheckBox _closed = new() { Content = "کانتور بسته", IsChecked = false, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly List<CarpetVectorPoint> _points = [];

    public CarpetVectorPolylineDrawingWindow(int gridWidth, int gridHeight, CarpetPalette palette)
    {
        if (gridWidth <= 0) throw new ArgumentOutOfRangeException(nameof(gridWidth));
        if (gridHeight <= 0) throw new ArgumentOutOfRangeException(nameof(gridHeight));
        ArgumentNullException.ThrowIfNull(palette);
        if (palette.Count == 0) throw new ArgumentException("Palette cannot be empty.", nameof(palette));
        _gridWidth = gridWidth;
        _gridHeight = gridHeight;
        _palette = palette;

        Title = "ترسیم مسیر برداری با ماوس";
        Width = 1020;
        Height = 790;
        MinWidth = 780;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        for (var index = 0; index < palette.Count; index++)
        {
            var color = palette[index];
            _color.Items.Add(new ComboBoxItem
            {
                Content = $"{index}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                Tag = index
            });
        }
        _color.SelectedIndex = 0;
        _color.SelectionChanged += (_, _) => RedrawPath();

        var instructions = new TextBlock
        {
            Text = "با کلیک چپ نقطه اضافه کنید؛ کلیک راست مسیر را تمام می‌کند. مختصات به نزدیک‌ترین گره گرد می‌شود.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 4, 4, 10),
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119))
        };
        var settings = new WrapPanel { Margin = new Thickness(4) };
        settings.Children.Add(new TextBlock { Text = "رنگ مسیر:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) });
        settings.Children.Add(_color);
        settings.Children.Add(_closed);
        settings.Children.Add(_status);

        _canvas.MouseLeftButtonDown += AddPoint;
        _canvas.MouseRightButtonDown += FinishPath;
        var border = new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(125, 145, 165)),
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = _canvas
        };

        var actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(8) };
        actions.Children.Add(CreateButton("تراجع از نقطه", (_, _) => UndoPoint()));
        actions.Children.Add(CreateButton("پاک‌کردن مسیر", (_, _) => ClearPoints()));
        actions.Children.Add(CreateButton("پایان و ثبت مسیر", (_, _) => Complete()));
        actions.Children.Add(CreateButton("انصراف", (_, _) => DialogResult = false));

        var root = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(instructions, Dock.Top);
        DockPanel.SetDock(settings, Dock.Top);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(instructions);
        root.Children.Add(settings);
        root.Children.Add(actions);
        root.Children.Add(new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = border
        });
        Content = root;
        DrawGrid();
        UpdateStatus();
    }

    public CarpetVectorPath? Path { get; private set; }

    private void AddPoint(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var position = e.GetPosition(_canvas);
        var x = Math.Clamp(Math.Round(position.X / _canvas.ActualWidth * _gridWidth), 0, _gridWidth);
        var y = Math.Clamp(Math.Round(position.Y / _canvas.ActualHeight * _gridHeight), 0, _gridHeight);
        var point = new CarpetVectorPoint(x, y);
        if (_points.Count == 0 || _points[^1] != point)
            _points.Add(point);
        RedrawPath();
        UpdateStatus();
        e.Handled = true;
    }

    private void FinishPath(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        Complete();
        e.Handled = true;
    }

    private void Complete()
    {
        if (_points.Count < 2)
        {
            _status.Text = "حداقل دو نقطه لازم است.";
            return;
        }

        var points = _points.ToList();
        var isClosed = _closed.IsChecked == true;
        if (isClosed)
        {
            if (points.Distinct().Count() < 3)
            {
                _status.Text = "برای کانتور بسته، سه رأس متمایز لازم است.";
                return;
            }
            if (points[^1] != points[0]) points.Add(points[0]);
        }

        var paletteIndex = (_color.SelectedItem as ComboBoxItem)?.Tag is int index ? index : 0;
        Path = new CarpetVectorPath(
            paletteIndex,
            isClosed ? CarpetVectorPathKind.Outline : CarpetVectorPathKind.Centerline,
            isClosed,
            points);
        DialogResult = true;
    }

    private void UndoPoint()
    {
        if (_points.Count > 0) _points.RemoveAt(_points.Count - 1);
        RedrawPath();
        UpdateStatus();
    }

    private void ClearPoints()
    {
        _points.Clear();
        RedrawPath();
        UpdateStatus();
    }

    private void DrawGrid()
    {
        var verticalStep = Math.Max(1, (int)Math.Ceiling(_gridWidth / 30d));
        var horizontalStep = Math.Max(1, (int)Math.Ceiling(_gridHeight / 20d));
        for (var x = 0; x <= _gridWidth; x += verticalStep)
        {
            var px = x / (double)_gridWidth * _canvas.Width;
            _canvas.Children.Add(new Line
            {
                X1 = px, X2 = px, Y1 = 0, Y2 = _canvas.Height,
                Stroke = Brushes.LightGray, StrokeThickness = 0.6
            });
        }
        for (var y = 0; y <= _gridHeight; y += horizontalStep)
        {
            var py = y / (double)_gridHeight * _canvas.Height;
            _canvas.Children.Add(new Line
            {
                X1 = 0, X2 = _canvas.Width, Y1 = py, Y2 = py,
                Stroke = Brushes.LightGray, StrokeThickness = 0.6
            });
        }
    }

    private void RedrawPath()
    {
        _canvas.Children.Clear();
        DrawGrid();
        if (_points.Count == 0) return;
        var selected = _color.SelectedItem as ComboBoxItem;
        var paletteIndex = selected?.Tag is int index ? index : 0;
        var color = _palette[paletteIndex];
        var brush = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue));
        var polyline = new Polyline
        {
            Stroke = brush,
            StrokeThickness = 2.5,
            Points = new PointCollection(_points.Select(point => new Point(
                point.X / _gridWidth * _canvas.Width,
                point.Y / _gridHeight * _canvas.Height)))
        };
        _canvas.Children.Add(polyline);
        foreach (var point in _points)
        {
            var marker = new Ellipse
            {
                Width = 7,
                Height = 7,
                Fill = brush,
                Stroke = Brushes.Black,
                StrokeThickness = 0.8
            };
            Canvas.SetLeft(marker, point.X / _gridWidth * _canvas.Width - 3.5);
            Canvas.SetTop(marker, point.Y / _gridHeight * _canvas.Height - 3.5);
            _canvas.Children.Add(marker);
        }
    }

    private void UpdateStatus() => _status.Text = $"نقاط ثبت‌شده: {_points.Count:N0}";

    private static Button CreateButton(string label, RoutedEventHandler onClick)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(4)
        };
        button.Click += onClick;
        return button;
    }
}
