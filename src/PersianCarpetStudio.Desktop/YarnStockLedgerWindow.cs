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

        Title = "Yarn stock ledger — purchases and consumption";
        Width = 1050;
        Height = 720;
        MinWidth = 760;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(32, 36, 44));
        Foreground = Brushes.White;

        var root = new DockPanel { Margin = new Thickness(16) };
        var intro = new TextBlock
        {
            Text = "Record yarn purchases, project consumption, and stock corrections. Quantities are in grams; a transaction that would make historical stock negative is rejected.",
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
        var export = new Button { Content = "Export stock report (CSV)", Padding = new Thickness(12, 8, 12, 8) };
        var save = new Button { Content = "Save ledger changes", Padding = new Thickness(14, 8, 14, 8), MinWidth = 145, Margin = new Thickness(8, 0, 0, 0) };
        var cancel = new Button { Content = "Cancel", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(8, 0, 0, 0) };
        export.Click += ExportCsv_Click;
        save.Click += (_, _) => DialogResult = true;
        cancel.Click += (_, _) => DialogResult = false;
        footer.Children.Add(export);
        footer.Children.Add(save);
        footer.Children.Add(cancel);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var editor = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        editor.Children.Add(new TextBlock
        {
            Text = "NEW STOCK MOVEMENT",
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.Goldenrod,
            Margin = new Thickness(0, 0, 0, 8)
        });

        var fields = new UniformGrid { Columns = 4, Rows = 2 };
        AddField(fields, "Palette color", _palette);
        AddField(fields, "Movement type", _kind);
        AddField(fields, "Quantity (g; adjustment may be signed)", _quantity);
        AddField(fields, "Purchase price per kg", _price);
        AddField(fields, "Transaction date", _date);
        AddField(fields, "Note / project reference", _note);
        AddField(fields, "Supplier (purchase)", _supplier);
        AddField(fields, "Invoice / receipt number", _reference);
        editor.Children.Add(fields);

        var add = new Button
        {
            Content = "Add movement",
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
        AddColumn(grid, "Date", "Date", 145);
        AddColumn(grid, "Palette", "Palette", 75);
        AddColumn(grid, "Movement", "Kind", 115);
        AddColumn(grid, "Delta (g)", "Delta", 95);
        AddColumn(grid, "Price / kg", "Price", 105);
        AddColumn(grid, "Supplier", "Supplier", 140);
        AddColumn(grid, "Invoice / ref.", "Reference", 120);
        AddColumn(grid, "Note", "Note", 220);
        _history.View = grid;
        root.Children.Add(_history);

        foreach (var item in Enum.GetValues<YarnStockMovementKind>())
            _kind.Items.Add(new ComboBoxItem { Content = item.ToString(), Tag = item });
        _kind.SelectedIndex = 0;

        for (var index = 0; index < document.Palette.Count; index++)
        {
            var color = document.Palette[index];
            document.YarnProfiles.TryGetValue(index, out var profile);
            _palette.Items.Add(new ComboBoxItem
            {
                Content = $"{index}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2} — {profile?.MaterialName ?? "Material not set"}",
                Tag = index
            });
        }
        if (_palette.Items.Count > 0) _palette.SelectedIndex = 0;

        Content = root;
        RefreshHistoryAndBalances();
    }

    public IReadOnlyList<YarnStockMovement> Movements => _movements.AsReadOnly();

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
            MessageBox.Show(this, "Select a palette color and movement type.", "Yarn ledger", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!double.TryParse(_quantity.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var grams) ||
            !double.IsFinite(grams) ||
            (kind != YarnStockMovementKind.Adjustment && grams <= 0) ||
            (kind == YarnStockMovementKind.Adjustment && grams == 0))
        {
            MessageBox.Show(this, "Enter a valid quantity in grams. Purchases and consumption require a positive quantity; adjustments may be signed but cannot be zero.", "Invalid quantity", MessageBoxButton.OK, MessageBoxImage.Warning);
            _quantity.Focus();
            return;
        }

        var price = 0d;
        if (kind == YarnStockMovementKind.Purchase &&
            (!double.TryParse(_price.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out price) ||
             !double.IsFinite(price) || price < 0))
        {
            MessageBox.Show(this, "Enter a valid non-negative purchase price per kilogram.", "Invalid purchase price", MessageBoxButton.OK, MessageBoxImage.Warning);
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
            MessageBox.Show(this, exception.Message, "Movement not added", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshHistoryAndBalances()
    {
        _history.ItemsSource = _movements
            .OrderByDescending(item => item.OccurredAt)
            .Select(item => new MovementRow(
                item.OccurredAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                item.PaletteIndex.ToString(CultureInfo.CurrentCulture),
                item.Kind.ToString(),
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
                    ? $"  ⚠ LOW STOCK — short by {row.ShortfallGrams:N1} g"
                    : "";
                return $"Color {row.PaletteIndex} ({row.ColorHex}, {row.MaterialName}): " +
                       $"opening {row.OpeningStockGrams:N1} g → current {row.CurrentStockGrams:N1} g; " +
                       $"expected {row.ExpectedConsumptionGrams:N1} g before waste{alert}";
            });
        _balance.Text = "CURRENT BALANCE BY COLOR — LOW-STOCK CHECK\n" + string.Join("\n", balances);
    }

    private CarpetDocument BuildCurrentDocument() =>
        new(_document.Name, _document.Grid, _document.Palette, _document.Density,
            _document.Regions, _document.YarnProfiles, _movements);

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export yarn stock report",
            FileName = $"{_document.Name}-yarn-stock.csv",
            DefaultExt = ".csv",
            Filter = "CSV file (*.csv)|*.csv"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, YarnStockReportExporter.ExportCsv(BuildCurrentDocument()), new UTF8Encoding(true));
            MessageBox.Show(this, "Yarn stock balances and transaction history were exported.",
                "Stock report exported", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, exception.Message, "Stock report export failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private sealed record MovementRow(string Date, string Palette, string Kind, string Delta, string Price, string Supplier, string Reference, string Note);
}
