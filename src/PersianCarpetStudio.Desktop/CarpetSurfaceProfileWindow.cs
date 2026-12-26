using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>Edits physical pile/loop and yarn appearance settings before 3D simulation.</summary>
public sealed class CarpetSurfaceProfileWindow : Window
{
    private readonly Dictionary<int, (
        ComboBox Kind, ComboBox Material,
        TextBox Pile, TextBox Loop, TextBox DoublePile,
        TextBox Diameter, TextBox Roughness, TextBox Sheen,
        TextBox CompressionModulus, TextBox MaximumCompression, TextBox PileDirection)> _rows = [];
    private readonly TextBox _pressure = HeightBox("0");

    public CarpetSurfaceProfileWindow(CarpetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Title = "تنظیم بافت، جنس نخ و ارتفاع فرش";
        Width = 1450;
        Height = 760;
        MinWidth = 1100;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(14) };
        var top = new StackPanel();
        top.Children.Add(new TextBlock
        {
            Text = "برای هر رنگ، نوع سطح، جنس نخ و ویژگی‌های ظاهری را تعیین کنید. فشار فشردگی به‌صورت تقریبی ارتفاع پرز را کاهش می‌دهد؛ این مدل جایگزین آزمون فیزیکی الیاف نیست.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(4, 4, 4, 10)
        });
        var pressureRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4, 2, 4, 10) };
        pressureRow.Children.Add(new TextBlock
        {
            Text = "فشار واردشده (kPa):",
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        });
        _pressure.Width = 100;
        pressureRow.Children.Add(_pressure);
        top.Children.Add(pressureRow);
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(top);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };
        var apply = new Button
        {
            Content = "ساخت پیش‌نمایش سه‌بعدی",
            Padding = new Thickness(14, 8, 14, 8),
            Margin = new Thickness(4)
        };
        apply.Click += (_, _) =>
        {
            try
            {
                Profiles = BuildProfiles(document.Palette.Count);
                AppliedPressureKPa = ParseRange(_pressure, "فشار", 0, 5000);
                _ = CarpetSurfaceSimulator.Simulate(
                    document, Profiles, appliedPressureKPa: AppliedPressureKPa);
                DialogResult = true;
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                MessageBox.Show(this, ex.Message, "تنظیم نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };
        actions.Children.Add(apply);
        var cancel = new Button
        {
            Content = "انصراف",
            Padding = new Thickness(14, 8, 14, 8),
            Margin = new Thickness(4)
        };
        cancel.Click += (_, _) => DialogResult = false;
        actions.Children.Add(cancel);
        DockPanel.SetDock(actions, Dock.Bottom);
        root.Children.Add(actions);

        var table = new Grid();
        var widths = new[]
        {
            new GridLength(1.1, GridUnitType.Star), new GridLength(0.9, GridUnitType.Star),
            new GridLength(0.9, GridUnitType.Star), new GridLength(0.65, GridUnitType.Star),
            new GridLength(0.65, GridUnitType.Star), new GridLength(0.75, GridUnitType.Star),
            new GridLength(0.75, GridUnitType.Star), new GridLength(0.7, GridUnitType.Star),
            new GridLength(0.7, GridUnitType.Star), new GridLength(0.8, GridUnitType.Star),
            new GridLength(0.8, GridUnitType.Star), new GridLength(0.8, GridUnitType.Star)
        };
        foreach (var width in widths)
            table.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        var headers = new[]
        {
            "رنگ پالت", "نوع سطح", "جنس نخ", "Pile mm", "Loop mm",
            "Double mm", "قطر نخ mm", "زبری ۰–۱", "درخشندگی ۰–۱",
            "مدول فشردگی kPa", "حداکثر فشردگی ۰–۰٫۸", "جهت پرز درجه"
        };
        for (var index = 0; index < headers.Length; index++)
            AddHeader(table, headers[index], index);

        var rowsPanel = new StackPanel();
        rowsPanel.Children.Add(table);
        for (var index = 0; index < document.Palette.Count; index++)
        {
            var color = document.Palette[index];
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            foreach (var width in widths)
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = width });

            var swatch = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue)),
                Width = 24, Height = 24, Margin = new Thickness(6, 2, 8, 2),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            var label = new TextBlock
            {
                Text = $"رنگ {index}",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(38, 0, 0, 0),
                Foreground = Brushes.White
            };
            var colorCell = new Grid();
            colorCell.Children.Add(swatch);
            colorCell.Children.Add(label);
            Grid.SetColumn(colorCell, 0);
            row.Children.Add(colorCell);

            var kind = new ComboBox
            {
                Margin = new Thickness(3),
                ItemsSource = Enum.GetValues<CarpetSurfaceKind>(),
                SelectedItem = CarpetSurfaceKind.Pile
            };
            Grid.SetColumn(kind, 1);
            row.Children.Add(kind);
            var material = new ComboBox
            {
                Margin = new Thickness(3),
                ItemsSource = Enum.GetValues<CarpetYarnMaterialKind>(),
                SelectedItem = CarpetYarnMaterialKind.Wool
            };
            Grid.SetColumn(material, 2);
            row.Children.Add(material);

            var pile = HeightBox("8");
            var loop = HeightBox("3");
            var doublePile = HeightBox("15");
            var diameter = HeightBox("0.25");
            var roughness = HeightBox("0.72");
            var sheen = HeightBox("0.15");
            var compressionModulus = HeightBox("120");
            var maximumCompression = HeightBox("0.35");
            var pileDirection = HeightBox("0");
            var boxes = new[]
            {
                pile, loop, doublePile, diameter, roughness, sheen,
                compressionModulus, maximumCompression, pileDirection
            };
            for (var column = 0; column < boxes.Length; column++)
            {
                Grid.SetColumn(boxes[column], column + 3);
                row.Children.Add(boxes[column]);
            }
            rowsPanel.Children.Add(row);
            _rows.Add(index, (kind, material, pile, loop, doublePile, diameter, roughness, sheen,
                compressionModulus, maximumCompression, pileDirection));
        }

        root.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = rowsPanel
        });
        Content = root;
    }

    public IReadOnlyDictionary<int, CarpetSurfaceProfile>? Profiles { get; private set; }
    public double AppliedPressureKPa { get; private set; }

    private IReadOnlyDictionary<int, CarpetSurfaceProfile> BuildProfiles(int paletteCount)
    {
        var profiles = new Dictionary<int, CarpetSurfaceProfile>(paletteCount);
        foreach (var (index, row) in _rows)
        {
            if (row.Kind.SelectedItem is not CarpetSurfaceKind kind)
                throw new ArgumentException($"نوع سطح رنگ {index} انتخاب نشده است.");
            if (row.Material.SelectedItem is not CarpetYarnMaterialKind material)
                throw new ArgumentException($"جنس نخ رنگ {index} انتخاب نشده است.");
            profiles.Add(index, new CarpetSurfaceProfile(
                index, kind,
                ParseRange(row.Pile, $"Pile رنگ {index}", 0, 30),
                ParseRange(row.Loop, $"Loop رنگ {index}", 0, 30),
                ParseRange(row.DoublePile, $"Double Pile رنگ {index}", 0, 30),
                material,
                ParseRange(row.Diameter, $"قطر نخ رنگ {index}", 0.05, 3),
                ParseRange(row.Roughness, $"زبری رنگ {index}", 0, 1),
                ParseRange(row.Sheen, $"درخشندگی رنگ {index}", 0, 1),
                ParseRange(row.CompressionModulus, $"مدول فشردگی رنگ {index}", 1, 10000),
                ParseRange(row.MaximumCompression, $"حداکثر فشردگی رنگ {index}", 0, 0.8),
                ReadFinite(row.PileDirection, $"جهت پرز رنگ {index}")));
        }
        return profiles;
    }

    private static double ReadFinite(TextBox box, string label)
    {
        if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !double.IsFinite(value))
            throw new ArgumentException($"{label} باید یک عدد متناهی باشد.");
        return value;
    }

    private static double ParseRange(TextBox box, string label, double minimum, double maximum)
    {
        if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            !double.IsFinite(value) || value < minimum || value > maximum)
            throw new ArgumentException($"{label} باید عددی بین {minimum} و {maximum} باشد.");
        return value;
    }

    private static TextBox HeightBox(string value) => new()
    {
        Text = value, Margin = new Thickness(3), MinWidth = 48,
        VerticalContentAlignment = VerticalAlignment.Center
    };

    private static void AddHeader(Grid grid, string text, int column)
    {
        var header = new TextBlock
        {
            Text = text,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(4, 8, 4, 8)
        };
        Grid.SetColumn(header, column);
        grid.Children.Add(header);
    }
}
