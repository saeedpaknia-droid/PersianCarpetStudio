using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Collects real room dimensions and carpet placement before the room preview.</summary>
public sealed class CarpetRoomSceneOptionsWindow : Window
{
    private readonly TextBox _roomWidth = new();
    private readonly TextBox _roomLength = new();
    private readonly TextBox _wallHeight = new();
    private readonly TextBox _centerX = new();
    private readonly TextBox _centerY = new();
    private readonly TextBox _rotation = new();
    private readonly TextBox _thickness = new();
    private readonly TextBox _clearance = new();

    public CarpetRoomSceneOptionsWindow(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var carpetWidth = document.Grid.Width * 0.07 / document.Density.Horizontal;
        var carpetLength = document.Grid.Height * 0.07 / document.Density.Vertical;
        var roomWidth = Math.Max(5, carpetWidth + 1.5);
        var roomLength = Math.Max(6, carpetLength + 1.5);

        Title = "تنظیم ابعاد اتاق و محل فرش";
        Width = 560;
        Height = 650;
        MinWidth = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        _roomWidth.Text = Format(roomWidth);
        _roomLength.Text = Format(roomLength);
        _wallHeight.Text = "2.7";
        _centerX.Text = Format(roomWidth / 2);
        _centerY.Text = Format(roomLength / 2);
        _rotation.Text = "0";
        _thickness.Text = "12";
        _clearance.Text = "0";

        var root = new DockPanel { Margin = new Thickness(18) };
        var note = new TextBlock
        {
            Text = $"ابعاد محاسبه‌شدهٔ فرش: {carpetWidth:0.###} × {carpetLength:0.###} متر. مختصات مرکز از گوشهٔ جنوب‌غربی اتاق اندازه‌گیری می‌شود. اگر فرش با چرخش یا فاصلهٔ انتخابی از دیوار بیرون بزند، پیش‌نمایش ساخته نمی‌شود.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(2, 2, 2, 14)
        };
        DockPanel.SetDock(note, Dock.Top);
        root.Children.Add(note);

        var fields = new StackPanel();
        fields.Children.Add(Field("عرض اتاق (متر)", _roomWidth));
        fields.Children.Add(Field("طول اتاق (متر)", _roomLength));
        fields.Children.Add(Field("ارتفاع دیوار (متر)", _wallHeight));
        fields.Children.Add(Field("مختصات مرکز فرش X (متر)", _centerX));
        fields.Children.Add(Field("مختصات مرکز فرش Y (متر)", _centerY));
        fields.Children.Add(Field("زاویهٔ چرخش فرش (درجه)", _rotation));
        fields.Children.Add(Field("ضخامت بدنهٔ فرش (میلی‌متر)", _thickness));
        fields.Children.Add(Field("فاصلهٔ ایمنی از دیوار (میلی‌متر)", _clearance));
        root.Children.Add(fields);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };
        var preview = new Button
        {
            Content = "نمایش در اتاق",
            Padding = new Thickness(16, 8, 16, 8),
            Margin = new Thickness(4)
        };
        preview.Click += (_, _) =>
        {
            try
            {
                Options = new CarpetRoomSceneOptions
                {
                    RoomWidthMeters = Read(_roomWidth, "عرض اتاق"),
                    RoomLengthMeters = Read(_roomLength, "طول اتاق"),
                    WallHeightMeters = Read(_wallHeight, "ارتفاع دیوار"),
                    CarpetCenterXMeters = Read(_centerX, "مرکز X"),
                    CarpetCenterYMeters = Read(_centerY, "مرکز Y"),
                    CarpetRotationDegrees = Read(_rotation, "زاویهٔ چرخش"),
                    CarpetThicknessMillimeters = Read(_thickness, "ضخامت فرش"),
                    ClearanceMillimeters = Read(_clearance, "فاصلهٔ ایمنی")
                };
                _ = CarpetRoomSceneSimulator.Simulate(document, Options);
                DialogResult = true;
            }
            catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
            {
                MessageBox.Show(this, exception.Message, "چیدمان نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        actions.Children.Add(preview);
        var cancel = new Button
        {
            Content = "انصراف",
            Padding = new Thickness(16, 8, 16, 8),
            Margin = new Thickness(4)
        };
        cancel.Click += (_, _) => DialogResult = false;
        actions.Children.Add(cancel);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);
        Content = root;
    }

    public CarpetRoomSceneOptions? Options { get; private set; }

    private static UIElement Field(string label, TextBox input)
    {
        var panel = new StackPanel { Margin = new Thickness(2, 5, 2, 5) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 3) });
        input.MinWidth = 180;
        input.Padding = new Thickness(7, 5, 7, 5);
        panel.Children.Add(input);
        return panel;
    }

    private static double Read(TextBox box, string label)
    {
        if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !double.IsFinite(value))
            throw new ArgumentException($"{label} باید یک عدد معتبر باشد.");
        return value;
    }

    private static string Format(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
