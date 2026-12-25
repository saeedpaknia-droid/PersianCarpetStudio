using PersianCarpetStudio.Core;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;

namespace PersianCarpetStudio.Desktop;

/// <summary>Interactive purchase, consumption, and adjustment history for yarn stock.</summary>
public sealed class YarnStockLedgerWindow : Window
{
    private readonly CarpetDocument _document;
    private readonly List<YarnStockMovement> _movements;
    private readonly ComboBox _palette = new();
    private readonly ComboBox _kind = new();
    private readonly TextBox _quantity = new() { Text = "100", MinWidth = 100, Padding = new Thickness(5) };
    private readonly TextBox _price = new() { Text = "0", MinWidth = 100, Padding = new Thickness(5) };
    private readonly DatePicker _date = new() { SelectedDate = DateTime.Today, MinWidth = 130 };
    private readonly TextBox _note = new() { MinWidth = 180, Padding = new Thickness(5) };
    private readonly TextBox _supplier = new() { MinWidth = 150, Padding = new Thickness(5) };
    private readonly TextBox _reference = new() { MinWidth = 130, Padding = new Thickness(5) };
    private readonly TextBlock _balance = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 8) };
    private readonly ListView _history = new() { MinHeight = 180 };

    public YarnStockLedgerWindow(CarpetDocument document)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _movements = document.YarnStockMovements.ToList();

        Title = "دفتر موجودی نخ — خرید و مصرف";
        Width = 1050;
        Height = 720;
        MinWidth = 760;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(16), FlowDirection = FlowDirection.RightToLeft };
        var intro = new TextBlock
        {
            Text = "خرید نخ، مصرف پروژه و اصلاح موجودی را ثبت کنید. همهٔ مقدارها برحسب گرم هستند؛ تراکنشی که موجودی را منفی کند پذیرفته نمی‌شود.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
            Foreground = Brushes.Gainsboro
        };
        DockPanel.SetDock(intro, Dock.Top);
        root.Children.Add(intro);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var export = new Button { Content = "خروجی گزارش موجودی (CSV)", Padding = new Thickness(12, 8, 12, 8) };
        var save = new Button { Content = "ذخیرهٔ تغییرات دفتر", Padding = new Thickness(14, 8, 14, 8), MinWidth = 145, Margin = new Thickness(8, 0, 0, 0) };
        var cancel = new Button { Content = "انصراف", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(8, 0, 0, 0) };
        export.Click += ExportCsv_Click;
        save.Click += (_, _) => DialogResult = true;
        cancel.Click += (_, _) => DialogResult = false;
        footer.Children.Add(export);
        footer.Children.Add(save);
        footer.Children.Add(cancel);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var editor = new StackPanel { Margin = new Thickness(0, 0, 0, 10), FlowDirection = FlowDirection.RightToLeft };
        editor.Children.Add(new TextBlock
        {
            Text = "ثبت گردش جدید موجودی",
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Goldenrod,
            Margin = new Thickness(0, 0, 0, 8)
        });

        var fields = new UniformGrid { Columns = 4, Rows = 2, FlowDirection = FlowDirection.RightToLeft };
        AddField(fields, "رنگ پالت", _palette);
        AddField(fields, "نوع گردش", _kind);
        AddField(fields, "مقدار (گرم؛ اصلاح می‌تواند مثبت یا منفی باشد)", _quantity);
        AddField(fields, "قیمت خرید هر کیلوگرم", _price);
        AddField(fields, "تاریخ تراکنش", _date);
        AddField(fields, "یادداشت / نام پروژه", _note);
        AddField(fields, "تأمین‌کننده (خرید)", _supplier);
        AddField(fields, "شمارهٔ فاکتور / رسید", _reference);
        editor.Children.Add(fields);

        var add = new Button
        {
            Content = "افزودن گردش",
            Padding = new Thickness(12, 7, 12, 7),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 4)
        };
        add.Click += AddMovement_Click;
        editor.Children.Add(add);
        editor.Children.Add(_balance);
        DockPanel.SetDock(editor, Dock.Top);
        root.Children.Add(editor);

        var grid = new GridView();
        AddColumn(grid, "تاریخ", "تاریخ", 145);
        AddColumn(grid, "پالت", "پالت", 75);
        AddColumn(grid, "گردش", "Kind", 115);
        AddColumn(grid, "تغییر (گرم)", "Delta", 95);
        AddColumn(grid, "قیمت / کیلو", "Price", 105);
        AddColumn(grid, "تأمین‌کننده", "تأمین‌کننده", 140);
        AddColumn(grid, "فاکتور / شناسه", "Reference", 120);
        AddColumn(grid, "یادداشت", "یادداشت", 220);
        _history.View = grid;
        root.Children.Add(_history);

        foreach (var item in Enum.GetValues<YarnStockMovementKind>())
            _kind.Items.Add(new ComboBoxItem { Content = MovementKindLabel(item), Tag = item });
        _kind.SelectedIndex = 0;

        for (var index = 0; index < document.Palette.Count; index++)
        {
            var color = document.Palette[index];
            document.YarnProfiles.TryGetValue(index, out var profile);
            _palette.Items.Add(new ComboBoxItem
            {
                Content = $"{index}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2} — {profile?.MaterialName ?? "جنس نخ تعیین نشده"}",
                Tag = index
            });
        }
        if (_palette.Items.Count > 0) _palette.SelectedIndex = 0;

        Content = root;
        RefreshHistoryAndBalances();
    }

    public IReadOnlyList<YarnStockMovement> Movements => _movements.AsReadOnly();

    private static string MovementKindLabel(YarnStockMovementKind kind) => kind switch
    {
        YarnStockMovementKind.Purchase => "خرید",
        YarnStockMovementKind.Consumption => "مصرف",
        YarnStockMovementKind.Adjustment => "اصلاح موجودی",
        _ => kind.ToString()
    };

    private static void AddField(Panel panel, string caption, UIElement control)
    {
        var host = new StackPanel { Margin = new Thickness(0, 0, 10, 8) };
        host.Children.Add(new TextBlock
        {
            Text = caption,
            Foreground = Brushes.Gainsboro,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 4)
        });
        host.Children.Add(control);
        panel.Children.Add(host);
    }

    private static void AddColumn(GridView view, string title, string property, double width)
    {
        view.Columns.Add(new GridViewColumn
        {
            Header = title,
            Width = width,
            DisplayMemberBinding = new Binding(property)
        });
    }

    private void AddMovement_Click(object sender, RoutedEventArgs e)
    {
        if (_palette.SelectedItem is not ComboBoxItem { Tag: int paletteIndex } ||
            _kind.SelectedItem is not ComboBoxItem { Tag: YarnStockMovementKind kind })
        {
            MessageBox.Show(this, "رنگ پالت و نوع گردش را انتخاب کنید.", "دفتر موجودی نخ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!double.TryParse(_quantity.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var grams) ||
            !double.IsFinite(grams) ||
            (kind != YarnStockMovementKind.Adjustment && grams <= 0) ||
            (kind == YarnStockMovementKind.Adjustment && grams == 0))
        {
            MessageBox.Show(this, "مقدار معتبر را برحسب گرم وارد کنید. خرید و مصرف باید مثبت باشند؛ اصلاح موجودی می‌تواند مثبت یا منفی باشد اما صفر نباشد.", "مقدار نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
            _quantity.Focus();
            return;
        }

        var price = 0d;
        if (kind == YarnStockMovementKind.Purchase &&
            (!double.TryParse(_price.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out price) ||
             !double.IsFinite(price) || price < 0))
        {
            MessageBox.Show(this, "قیمت خرید معتبر و غیرمنفی را برای هر کیلوگرم وارد کنید.", "قیمت خرید نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
            _price.Focus();
            return;
        }

        var selectedDate = _date.SelectedDate ?? DateTime.Today;
        var localTime = selectedDate.Date + DateTime.Now.TimeOfDay;
        var occurredAt = new DateTimeOffset(localTime, DateTimeOffset.Now.Offset);
        var note = _note.Text.Trim();

        YarnStockMovement movement;
        try
        {
            movement = kind switch
            {
                YarnStockMovementKind.Purchase => YarnStockLedger.Purchase(paletteIndex, grams, price, occurredAt, note, _supplier.Text.Trim(), _reference.Text.Trim()),
                YarnStockMovementKind.Consumption => YarnStockLedger.Consumption(paletteIndex, grams, occurredAt, note),
                YarnStockMovementKind.Adjustment => YarnStockLedger.Adjustment(paletteIndex, grams, occurredAt, note),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };

            var openingStock = _document.YarnProfiles.TryGetValue(paletteIndex, out var profile)
                ? profile.InventoryGrams
                : 0;
            var updated = YarnStockLedger.Append(openingStock, _movements, movement);
            _movements.Clear();
            _movements.AddRange(updated);
            RefreshHistoryAndBalances();
            _quantity.Text = "100";
            _note.Clear();
            _supplier.Clear();
            _reference.Clear();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(this, exception.Message, "گردش ثبت نشد", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshHistoryAndBalances()
    {
        _history.ItemsSource = _movements
            .OrderByDescending(item => item.OccurredAt)
            .Select(item => new MovementRow(
                item.OccurredAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                item.PaletteIndex.ToString(CultureInfo.CurrentCulture),
                MovementKindLabel(item.Kind),
                item.DeltaGrams.ToString("+0.##;-0.##;0", CultureInfo.CurrentCulture),
                item.UnitPricePerKilogram.ToString("N0", CultureInfo.CurrentCulture),
                item.SupplierName,
                item.ReferenceNumber,
                item.Note))
            .ToArray();

        var balances = YarnStockReportExporter.GetBalanceSummary(BuildCurrentDocument())
            .Select(row =>
            {
                var alert = row.IsLowStock
                    ? $"  ⚠ کمبود موجودی — کسری {row.ShortfallGrams:N1} گرم"
                    : "";
                return $"رنگ {row.PaletteIndex} ({row.ColorHex}، {row.MaterialName}): " +
                       $"موجودی اولیه {row.OpeningStockGrams:N1} گرم ← موجودی فعلی {row.CurrentStockGrams:N1} گرم؛ " +
                       $"مصرف مورد انتظار پیش از پرت {row.ExpectedConsumptionGrams:N1} گرم{alert}";
            });
        _balance.Text = "موجودی فعلی هر رنگ — بررسی کمبود نخ\n" + string.Join("\n", balances);
    }

    private CarpetDocument BuildCurrentDocument() =>
        new(_document.Name, _document.Grid, _document.Palette, _document.Density,
            _document.Regions, _document.YarnProfiles, _movements);

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "خروجی گزارش موجودی نخ",
            FileName = $"{_document.Name}-yarn-stock.csv",
            DefaultExt = ".csv",
            Filter = "فایل CSV (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, YarnStockReportExporter.ExportCsv(BuildCurrentDocument()), new UTF8Encoding(true));
            MessageBox.Show(this, "موجودی نخ و تاریخچهٔ تراکنش‌ها با موفقیت خروجی گرفته شد.",
                "گزارش موجودی صادر شد", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, exception.Message, "خروجی گزارش موجودی ناموفق بود",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed record MovementRow(string Date, string Palette, string Kind, string Delta, string Price, string Supplier, string Reference, string Note);
}
