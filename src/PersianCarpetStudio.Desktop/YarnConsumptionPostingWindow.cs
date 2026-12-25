using PersianCarpetStudio.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace PersianCarpetStudio.Desktop;

/// <summary>Reviews estimated per-color yarn use and posts actual consumed grams to the project ledger.</summary>
public sealed class YarnConsumptionPostingWindow : Window
{
    private readonly CarpetDocument _document;
    private readonly YarnConsumptionEstimate _estimate;
    private readonly Dictionary<int, TextBox> _amounts = new();

    public YarnConsumptionPostingWindow(CarpetDocument document, YarnConsumptionEstimate estimate)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _estimate = estimate ?? throw new ArgumentNullException(nameof(estimate));

        Title = $"ثبت مصرف نخ — {document.Name}";
        Width = 850;
        Height = 650;
        MinWidth = 620;
        MinHeight = 450;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(16), FlowDirection = FlowDirection.RightToLeft };
        var intro = new TextBlock
        {
            Text = "مقدار برآوردشدهٔ نخ برای هر رنگ را بررسی کنید و در صورت نیاز وزن واقعی مصرف‌شده را به گرم وارد کنید. ذخیره، تراکنش مصرف با تاریخ ثبت می‌کند؛ موجودی نمی‌تواند منفی شود.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Gainsboro,
            Margin = new Thickness(0, 0, 0, 12)
        };
        DockPanel.SetDock(intro, Dock.Top);
        root.Children.Add(intro);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var save = new Button { Content = "ثبت مصرف", Padding = new Thickness(14, 8, 14, 8), MinWidth = 145 };
        var cancel = new Button { Content = "انصراف", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(8, 0, 0, 0) };
        save.Click += Save_Click;
        cancel.Click += (_, _) => DialogResult = false;
        footer.Children.Add(save);
        footer.Children.Add(cancel);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var factor = estimate.BaseGrams > 0 ? estimate.TotalGrams / estimate.BaseGrams : 1d;
        var rows = new UniformGrid { Columns = 2 };
        foreach (var color in estimate.Colors)
        {
            var paletteColor = document.Palette[color.PaletteIndex];
            var required = color.Grams * factor;
            var panel = new StackPanel
            {
                Margin = new Thickness(0, 0, 12, 14),
                Background = new SolidColorBrush(Color.FromRgb(13, 32, 56))
            };
            panel.Children.Add(new TextBlock
            {
                Text = $"رنگ پالت {color.PaletteIndex}  #{paletteColor.Red:X2}{paletteColor.Green:X2}{paletteColor.Blue:X2} — {color.MaterialName}",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(8, 8, 8, 4)
            });
            panel.Children.Add(new TextBlock
            {
                Text = $"گره‌ها: {color.KnotCount:N0}   برآورد مصرف: {required:N2} گرم   موجودی فعلی: {color.InventoryGrams:N2} گرم",
                Foreground = Brushes.Gainsboro,
                Margin = new Thickness(8, 0, 8, 5)
            });
            var amount = new TextBox
            {
                Text = required.ToString("0.###", CultureInfo.CurrentCulture),
                Padding = new Thickness(6),
                Margin = new Thickness(8, 0, 8, 8),
                ToolTip = "مقدار واقعی مصرف‌شده به گرم"
            };
            panel.Children.Add(new TextBlock
            {
                Text = "مصرف واقعی (گرم)",
                Foreground = Brushes.LightGray,
                Margin = new Thickness(8, 0, 8, 3)
            });
            panel.Children.Add(amount);
            rows.Children.Add(panel);
            _amounts.Add(color.PaletteIndex, amount);
        }

        root.Children.Add(new ScrollViewer
        {
            Content = rows,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        });
        Content = root;
    }

    public IReadOnlyList<YarnStockMovement> Movements { get; private set; } =
        Array.Empty<YarnStockMovement>();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var next = _document.YarnStockMovements.ToList();
        try
        {
            foreach (var item in _estimate.Colors)
            {
                if (!_amounts.TryGetValue(item.PaletteIndex, out var input) ||
                    !double.TryParse(input.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var grams) ||
                    !double.IsFinite(grams) || grams < 0)
                {
                    MessageBox.Show(this, $"برای رنگ پالت {item.PaletteIndex} مقدار مصرف معتبر، محدود و غیرمنفی وارد کنید.",
                        "مقدار مصرف نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
                    input?.Focus();
                    return;
                }

                if (grams == 0) continue;
                var openingStock = _document.YarnProfiles.TryGetValue(item.PaletteIndex, out var profile)
                    ? profile.InventoryGrams
                    : 0;
                var movement = YarnStockLedger.Consumption(
                    item.PaletteIndex, grams, DateTimeOffset.Now, $"پروژه: {_document.Name}");
                next = YarnStockLedger.Append(openingStock, next, movement).ToList();
            }

            Movements = Array.AsReadOnly(next.ToArray());
            DialogResult = true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, exception.Message,
                "مصرف ثبت نشد — موجودی و تاریخ تراکنش‌ها را بررسی کنید",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
