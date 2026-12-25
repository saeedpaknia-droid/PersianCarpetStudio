using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Edits per-palette pile/loop surface settings before a 3D relief preview.</summary>
public sealed class CarpetSurfaceProfileWindow : Window
{
    private readonly Dictionary<int, (ComboBox Kind, TextBox Pile, TextBox Loop, TextBox DoublePile)> _rows = [];

    public CarpetSurfaceProfileWindow(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Title = "تنظیم ارتفاع و نوع سطح فرش";
        Width = 760;
        Height = 680;
        MinWidth = 620;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(14) };
        var note = new TextBlock
        {
            Text = "برای هر رنگ، نوع بافت و ارتفاع‌ها را بر حسب میلی‌متر مشخص کنید. این مدل هندسی برای پیش‌نمایش است و شبیه‌ساز فیزیک نخ یا کنترلر دستگاه نیست.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(4, 4, 4, 12)
        };
        DockPanel.SetDock(note, Dock.Top);
        root.Children.Add(note);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var apply = new Button { Content = "ساخت پیش‌نمایش سه‌بعدی", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4) };
        apply.Click += (_, _) =>
        {
            try
            {
                Profiles = BuildProfiles(document.Palette.Count);
                _ = CarpetSurfaceSimulator.Simulate(document, Profiles);
                DialogResult = true;
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                MessageBox.Show(this, ex.Message, "تنظیم نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        actions.Children.Add(apply);
        var cancel = new Button { Content = "انصراف", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(4) };
        cancel.Click += (_, _) => DialogResult = false;
        actions.Children.Add(cancel);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var table = new Grid();
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.1, GridUnitType.Star) });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        table.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        AddHeader(table, "رنگ پالت", 0);
        AddHeader(table, "نوع سطح", 1);
        AddHeader(table, "Pile (mm)", 2);
        AddHeader(table, "Loop (mm)", 3);
        AddHeader(table, "Double (mm)", 4);

        var rowsPanel = new StackPanel();
        rowsPanel.Children.Add(table);
        for (var index = 0; index < document.Palette.Count; index++)
        {
            var color = document.Palette[index];
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            for (var c = 0; c < 5; c++)
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = table.ColumnDefinitions[c].Width });
            var swatch = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue)),
                Width = 24, Height = 24, Margin = new Thickness(6, 2, 8, 2), HorizontalAlignment = HorizontalAlignment.Left
            };
            var label = new TextBlock { Text = $"رنگ {index}", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(38, 0, 0, 0), Foreground = Brushes.White };
            var colorCell = new Grid();
            colorCell.Children.Add(swatch);
            colorCell.Children.Add(label);
            Grid.SetColumn(colorCell, 0);
            row.Children.Add(colorCell);

            var kind = new ComboBox { Margin = new Thickness(3), ItemsSource = Enum.GetValues<CarpetSurfaceKind>(), SelectedItem = CarpetSurfaceKind.Pile };
            Grid.SetColumn(kind, 1);
            row.Children.Add(kind);
            var pile = HeightBox("8");
            var loop = HeightBox("3");
            var doublePile = HeightBox("15");
            Grid.SetColumn(pile, 2); row.Children.Add(pile);
            Grid.SetColumn(loop, 3); row.Children.Add(loop);
            Grid.SetColumn(doublePile, 4); row.Children.Add(doublePile);
            rowsPanel.Children.Add(row);
            _rows.Add(index, (kind, pile, loop, doublePile));
        }

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Content = rowsPanel };
        root.Children.Add(scroll);
        Content = root;
    }

    public IReadOnlyDictionary<int, CarpetSurfaceProfile>? Profiles { get; private set; }

    private IReadOnlyDictionary<int, CarpetSurfaceProfile> BuildProfiles(int paletteCount)
    {
        var profiles = new Dictionary<int, CarpetSurfaceProfile>(paletteCount);
        foreach (var (index, row) in _rows)
        {
            if (row.Kind.SelectedItem is not CarpetSurfaceKind kind)
                throw new ArgumentException($"نوع سطح رنگ {index} انتخاب نشده است.");
            profiles.Add(index, new CarpetSurfaceProfile(
                index, kind,
                ParseHeight(row.Pile, $"Pile رنگ {index}"),
                ParseHeight(row.Loop, $"Loop رنگ {index}"),
                ParseHeight(row.DoublePile, $"Double Pile رنگ {index}")));
        }
        return profiles;
    }

    private static double ParseHeight(TextBox box, string label)
    {
        if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !double.IsFinite(value) || value < 0 || value > 30)
            throw new ArgumentException($"{label} باید عددی بین صفر تا ۳۰ میلی‌متر باشد.");
        return value;
    }

    private static TextBox HeightBox(string value) => new()
    {
        Text = value, Margin = new Thickness(3), MinWidth = 48,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private static void AddHeader(Grid grid, string text, int column)
    {
        var header = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)), Margin = new Thickness(4, 8, 4, 8) };
        Grid.SetColumn(header, column);
        grid.Children.Add(header);
    }
}
