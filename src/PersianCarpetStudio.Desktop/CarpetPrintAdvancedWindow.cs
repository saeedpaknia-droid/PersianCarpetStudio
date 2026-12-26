using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using PersianCarpetStudio.Core;

namespace PersianCarpetStudio.Desktop;

/// <summary>
/// Additional independent print workflows: physical point-paper output, masks,
/// indexed sheets, run-length reports, palette sheets and carpet production report.
/// </summary>
public sealed class CarpetPrintAdvancedWindow : Window
{
    private readonly CarpetDocument _carpet;
    private readonly FlowDocumentReader _viewer = new()
    {
        ViewingMode = FlowDocumentReaderViewingMode.Page,
        IsFindEnabled = true,
        IsPrintEnabled = false,
        IsTwoPageViewEnabled = true,
        IsPageViewEnabled = true,
        Zoom = 85
    };
    private readonly TabControl _tabs = new();
    private readonly ComboBox _paper = new() { Width = 100, Margin = new Thickness(4) };
    private readonly TextBox _paperWidth = new() { Text = "210", Width = 55, Margin = new Thickness(4) };
    private readonly TextBox _paperHeight = new() { Text = "297", Width = 55, Margin = new Thickness(4) };
    private readonly TextBox _scale = new() { Text = "100", Width = 55, Margin = new Thickness(4) };
    private readonly TextBox _overlap = new() { Text = "5", Width = 50, Margin = new Thickness(4) };
    private readonly TextBox _topMargin = new() { Text = "10.2", Width = 50, Margin = new Thickness(4) };
    private readonly TextBox _bottomMargin = new() { Text = "5", Width = 50, Margin = new Thickness(4) };
    private readonly TextBox _leftMargin = new() { Text = "5", Width = 50, Margin = new Thickness(4) };
    private readonly TextBox _rightMargin = new() { Text = "5", Width = 50, Margin = new Thickness(4) };
    private readonly CheckBox _landscape = new() { Content = "افقی", Margin = new Thickness(5) };
    private readonly CheckBox _showGrid = new() { Content = "شبکهٔ گره‌ها", IsChecked = true, Margin = new Thickness(5) };
    private readonly CheckBox _blackWhiteMap = new() { Content = "چاپ خاکستری / Black & White", Margin = new Thickness(5) };
    private readonly CheckBox _showMajorGrid = new() { Content = "خطوط اصلی", IsChecked = true, Margin = new Thickness(5) };
    private readonly TextBox _gridThickness = new() { Text = "4", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _majorGridThickness = new() { Text = "10", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _gridColor = new() { Text = "#505050", Width = 72, Margin = new Thickness(4) };
    private readonly CheckBox _halfGrid = new() { Content = "Half Grid / نیم‌خانه", Margin = new Thickness(5) };
    private readonly CheckBox _pointPaper = new() { Content = "Point Paper / شماره‌گذاری", Margin = new Thickness(5) };
    private readonly CheckBox _showRuler = new() { Content = "خط‌کش / Ruler", IsChecked = true, Margin = new Thickness(5) };
    private readonly TextBox _rulerFontName = new() { Text = "Tahoma", Width = 90, Margin = new Thickness(4) };
    private readonly TextBox _rulerFontSize = new() { Text = "8", Width = 42, Margin = new Thickness(4) };
    private readonly CheckBox _rulerFontBold = new() { Content = "Bold", Margin = new Thickness(4) };
    private readonly CheckBox _rulerFontItalic = new() { Content = "Italic", Margin = new Thickness(4) };
    private readonly CheckBox _rulerFontUnderline = new() { Content = "Underline", Margin = new Thickness(4) };
    private readonly CheckBox _rulerFontStrikeOut = new() { Content = "Strikeout", Margin = new Thickness(4) };
    private readonly TextBox _rulerFontColor = new() { Text = "#000008", Width = 72, Margin = new Thickness(4) };
    private readonly CheckBox _persianNumbers = new() { Content = "اعداد فارسی", IsChecked = true, Margin = new Thickness(5) };
    private readonly TextBox _majorColumns = new() { Text = "10", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _majorRows = new() { Text = "10", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _pointInterval = new() { Text = "10", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _blockColumns = new() { Text = "0", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _blockRows = new() { Text = "0", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _dividerThickness = new() { Text = "2", Width = 45, Margin = new Thickness(4) };
    private readonly TextBox _dividerColor = new() { Text = "#202020", Width = 72, Margin = new Thickness(4) };
    private readonly TextBox _header = new() { Text = "{carpet}", Width = 240, Margin = new Thickness(4) };
    private readonly TextBox _footer = new() { Text = "صفحهٔ {page} از {pages}", Width = 240, Margin = new Thickness(4) };
    private readonly CheckBox _invertMask = new() { Content = "معکوس کردن ماسک", Margin = new Thickness(5) };
    private readonly ListBox _maskPalette = new()
    {
        SelectionMode = SelectionMode.Extended,
        MinWidth = 250,
        Height = 145,
        Margin = new Thickness(4)
    };
    private readonly TextBox _indexColumns = new() { Text = "36", Width = 55, Margin = new Thickness(4) };
    private readonly TextBox _indexRows = new() { Text = "24", Width = 55, Margin = new Thickness(4) };
    private readonly CheckBox _indexPersian = new() { Content = "اعداد فارسی", IsChecked = true, Margin = new Thickness(5) };
    private readonly CheckBox _indexLandscape = new() { Content = "چاپ افقی", Margin = new Thickness(5) };
    private readonly CheckBox _rlePersian = new() { Content = "اعداد فارسی", IsChecked = true, Margin = new Thickness(5) };
    private readonly CheckBox _rleLandscape = new() { Content = "چاپ افقی", Margin = new Thickness(5) };
    private readonly ComboBox _paletteStyle = new() { Width = 150, Margin = new Thickness(4) };
    private readonly CheckBox _usedPaletteOnly = new() { Content = "فقط رنگ‌های استفاده‌شده", IsChecked = true, Margin = new Thickness(5) };
    private readonly TextBox _reportDesigner = new() { Width = 180, Margin = new Thickness(4) };
    private readonly TextBox _talamWeavers = new() { Text = "1", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _talamBlockSize = new() { Text = "20", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _talamOffset = new() { Text = "0", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _talamCheckpoint = new() { Text = "0", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _talamSeed = new() { Text = "1", Width = 48, Margin = new Thickness(4) };
    private readonly TextBox _talamSymbols = new() { AcceptsReturn = true, Height = 100, MinWidth = 240, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(4) };
    private string? _latestTalimText;

    public CarpetPrintAdvancedWindow(CarpetDocument carpet)
    {
        ArgumentNullException.ThrowIfNull(carpet);
        _carpet = carpet;
        Title = $"چاپ پیشرفتهٔ نقشه — {carpet.Name}";
        Width = 1180;
        Height = 850;
        MinWidth = 850;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));

        _paper.Items.Add(new ComboBoxItem { Content = "A4", Tag = "A4" });
        _paper.Items.Add(new ComboBoxItem { Content = "A3", Tag = "A3" });
        _paper.Items.Add(new ComboBoxItem { Content = "Letter", Tag = "Letter" });
        _paper.Items.Add(new ComboBoxItem { Content = "سفارشی", Tag = "Custom" });
        _paper.SelectedIndex = 0;

        _paletteStyle.Items.Add(new ComboBoxItem { Content = "Classic", Tag = CarpetPrintPaletteStyle.Classic });
        _paletteStyle.Items.Add(new ComboBoxItem { Content = "Color List", Tag = CarpetPrintPaletteStyle.ColorList });
        _paletteStyle.Items.Add(new ComboBoxItem { Content = "Swatches", Tag = CarpetPrintPaletteStyle.Swatches });
        _paletteStyle.SelectedIndex = 0;

        PopulateMaskPalette();
        BuildTabs();

        var previewButton = new Button { Content = "به‌روزرسانی پیش‌نمایش", Margin = new Thickness(4), Padding = new Thickness(10, 7, 10, 7) };
        previewButton.Click += (_, _) => RefreshPreview();
        var printButton = new Button { Content = "چاپ / ذخیره PDF", Margin = new Thickness(4), Padding = new Thickness(10, 7, 10, 7) };
        printButton.Click += Print_Click;
        var saveMaskButton = new Button { Content = "ذخیرهٔ ماسک TIFF", Margin = new Thickness(4), Padding = new Thickness(10, 7, 10, 7) };
        saveMaskButton.Click += SaveMask_Click;
        var saveTalimButton = new Button { Content = "ذخیرهٔ متن Talim", Margin = new Thickness(4), Padding = new Thickness(10, 7, 10, 7) };
        saveTalimButton.Click += SaveTalim_Click;
        var closeButton = new Button { Content = "بستن", Margin = new Thickness(4), Padding = new Thickness(10, 7, 10, 7) };
        closeButton.Click += (_, _) => Close();

        var toolbar = new WrapPanel
        {
            Background = new SolidColorBrush(Color.FromRgb(13, 32, 56)),
            VerticalAlignment = VerticalAlignment.Center
        };
        toolbar.Children.Add(previewButton);
        toolbar.Children.Add(printButton);
        toolbar.Children.Add(saveMaskButton);
        toolbar.Children.Add(saveTalimButton);
        toolbar.Children.Add(closeButton);

        var root = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(_tabs, Dock.Top);
        root.Children.Add(toolbar);
        root.Children.Add(_tabs);
        root.Children.Add(_viewer);
        Content = root;

        _tabs.SelectionChanged += (_, _) => RefreshPreview();
        RefreshPreview();
    }

    private void BuildTabs()
    {
        var mapPanel = new WrapPanel { Margin = new Thickness(8) };
        AddField(mapPanel, "کاغذ", _paper);
        AddField(mapPanel, "عرض کاغذ (mm)", _paperWidth);
        AddField(mapPanel, "ارتفاع کاغذ (mm)", _paperHeight);
        AddField(mapPanel, "مقیاس (%)", _scale);
        AddField(mapPanel, "هم‌پوشانی (mm)", _overlap);
        AddField(mapPanel, "حاشیهٔ بالا (mm)", _topMargin);
        AddField(mapPanel, "حاشیهٔ پایین (mm)", _bottomMargin);
        AddField(mapPanel, "حاشیهٔ چپ (mm)", _leftMargin);
        AddField(mapPanel, "حاشیهٔ راست (mm)", _rightMargin);
        mapPanel.Children.Add(_landscape);
        mapPanel.Children.Add(_showGrid);
        mapPanel.Children.Add(_blackWhiteMap);
        mapPanel.Children.Add(_showMajorGrid);
        AddField(mapPanel, "ضخامت خطوط فرعی (px)", _gridThickness);
        AddField(mapPanel, "ضخامت خطوط اصلی (px)", _majorGridThickness);
        AddField(mapPanel, "رنگ خطوط شبکه", _gridColor);
        mapPanel.Children.Add(_halfGrid);
        mapPanel.Children.Add(_pointPaper);
        mapPanel.Children.Add(_showRuler);
        AddField(mapPanel, "نام قلم خط‌کش", _rulerFontName);
        AddField(mapPanel, "اندازهٔ قلم (pt)", _rulerFontSize);
        mapPanel.Children.Add(_rulerFontBold);
        mapPanel.Children.Add(_rulerFontItalic);
        mapPanel.Children.Add(_rulerFontUnderline);
        mapPanel.Children.Add(_rulerFontStrikeOut);
        AddField(mapPanel, "رنگ قلم", _rulerFontColor);
        mapPanel.Children.Add(_persianNumbers);
        AddField(mapPanel, "خط اصلی عمودی هر چند ستون؟", _majorColumns);
        AddField(mapPanel, "خط اصلی افقی هر چند ردیف؟", _majorRows);
        AddField(mapPanel, "فاصلهٔ شماره‌گذاری", _pointInterval);
        AddField(mapPanel, "تعداد بلوک عمودی", _blockColumns);
        AddField(mapPanel, "تعداد بلوک افقی", _blockRows);
        AddField(mapPanel, "ضخامت جداکننده (px)", _dividerThickness);
        AddField(mapPanel, "رنگ جداکننده (#RRGGBB)", _dividerColor);
        AddField(mapPanel, "سرصفحه", _header);
        AddField(mapPanel, "پاصفحه", _footer);
        _tabs.Items.Add(new TabItem
        {
            Header = "نقشه / Grid Lines / Point Paper",
            Content = new ScrollViewer { Content = mapPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
        });

        var maskPanel = new StackPanel { Margin = new Thickness(10) };
        maskPanel.Children.Add(new TextBlock
        {
            Text = "رنگ‌هایی را که باید در ماسک چاپی برجسته شوند انتخاب کن. با Ctrl یا Shift می‌توان چند اندیس را انتخاب کرد.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4)
        });
        maskPanel.Children.Add(_maskPalette);
        maskPanel.Children.Add(_invertMask);
        maskPanel.Children.Add(new TextBlock
        {
            Text = "خروجی TIFF خاکستری ۸ بیتی است: خانه‌های انتخاب‌شده سیاه و بقیه سفید هستند.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4),
            Foreground = Brushes.DimGray
        });
        _tabs.Items.Add(new TabItem { Header = "Print Mask / TIFF", Content = maskPanel });

        var indexPanel = new WrapPanel { Margin = new Thickness(8) };
        AddField(indexPanel, "ستون در هر صفحه", _indexColumns);
        AddField(indexPanel, "ردیف در هر صفحه", _indexRows);
        indexPanel.Children.Add(_indexPersian);
        indexPanel.Children.Add(_indexLandscape);
        indexPanel.Children.Add(new TextBlock
        {
            Text = "چاپ جدول خانه‌به‌خانهٔ اندیس رنگ؛ هر صفحه یک بخش از نقشه را نشان می‌دهد.",
            Width = 300,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8)
        });
        var saveIndexCsv = new Button { Content = "ذخیرهٔ اندیس‌ها CSV", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(4) };
        saveIndexCsv.Click += SaveIndexCsv_Click;
        indexPanel.Children.Add(saveIndexCsv);
        _tabs.Items.Add(new TabItem { Header = "Print Carpet Indexes", Content = indexPanel });

        var rlePanel = new WrapPanel { Margin = new Thickness(8) };
        rlePanel.Children.Add(_rlePersian);
        rlePanel.Children.Add(_rleLandscape);
        rlePanel.Children.Add(new TextBlock
        {
            Text = "هر ردیف به دنباله‌های افقیِ رنگ یکسان تبدیل می‌شود: شمارهٔ ردیف، ستون شروع، طول دنباله و اندیس پالت.",
            Width = 500,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8)
        });
        var saveRleCsv = new Button { Content = "ذخیرهٔ RLE به CSV", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(4) };
        saveRleCsv.Click += SaveRleCsv_Click;
        rlePanel.Children.Add(saveRleCsv);
        _tabs.Items.Add(new TabItem { Header = "Print Carpet RLE", Content = rlePanel });

        var palettePanel = new WrapPanel { Margin = new Thickness(8) };
        AddField(palettePanel, "سبک چاپ پالت", _paletteStyle);
        palettePanel.Children.Add(_usedPaletteOnly);
        _tabs.Items.Add(new TabItem { Header = "Print Color Palette", Content = palettePanel });

        var reportPanel = new StackPanel { Margin = new Thickness(10) };
        reportPanel.Children.Add(new TextBlock
        {
            Text = "گزارش تولید شامل ابعاد فیزیکی، تراکم، تعداد گره‌ها، شمارش رنگ‌ها و برآورد نخ در رنگ‌هایی است که کالیبراسیون دارند.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4)
        });
        var reportOptions = new WrapPanel();
        AddField(reportOptions, "نام طراح", _reportDesigner);
        var saveReportCsv = new Button { Content = "ذخیرهٔ گزارش تولید CSV", Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(4) };
        saveReportCsv.Click += SaveReportCsv_Click;
        reportOptions.Children.Add(saveReportCsv);
        reportPanel.Children.Add(reportOptions);
        _tabs.Items.Add(new TabItem { Header = "Print Carpet Report", Content = reportPanel });

        var talamPanel = new StackPanel { Margin = new Thickness(10) };
        talamPanel.Children.Add(new TextBlock
        {
            Text = "خروجی مستقل Talim/Tallam: هر ردیف نقشه به دستور نماد رنگ + تعداد گره تبدیل می‌شود. می‌توان ردیف را بین چند بافنده تقسیم کرد، طول بلوک را محدود کرد، بعد از چند ردیف Checkpoint گذاشت و اندازهٔ بلوک را با Offset به‌صورت تکرارپذیر تغییر داد.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4)
        });
        var talamOptions = new WrapPanel();
        AddField(talamOptions, "تعداد بافنده", _talamWeavers);
        AddField(talamOptions, "اندازه بلوک (۰=بدون تقسیم)", _talamBlockSize);
        AddField(talamOptions, "Offset بلوک", _talamOffset);
        AddField(talamOptions, "Checkpoint هر چند ردیف؟", _talamCheckpoint);
        AddField(talamOptions, "Seed", _talamSeed);
        talamPanel.Children.Add(talamOptions);
        talamPanel.Children.Add(new TextBlock
        {
            Text = "جدول نماد اختیاری؛ هر خط به‌شکل index=symbol مانند 0=○ و 1=△. رنگ‌هایی که تعریف نشوند به‌صورت A، B، … کد می‌گیرند.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4)
        });
        talamPanel.Children.Add(_talamSymbols);
        var talamGenerate = new Button { Content = "ساخت خروجی Talim", Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left };
        talamGenerate.Click += GenerateTalim_Click;
        talamPanel.Children.Add(talamGenerate);
        talamPanel.Children.Add(new TextBlock
        {
            Text = "نکته: این یک پیاده‌سازی مستقل بر اساس روش مستندشدهٔ نماد رنگ/تعداد گره است. برای انطباق دقیق با Booria باید جدول نمادها و یک خروجی مرجع همان نسخه وارد شود.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.DarkRed,
            Margin = new Thickness(4)
        });
        _tabs.Items.Add(new TabItem { Header = "Talim / Tallam", Content = talamPanel });

        var rowColorPanel = new StackPanel { Margin = new Thickness(10) };
        rowColorPanel.Children.Add(new TextBlock
        {
            Text = "گزارش رج به رج: تعداد دقیق گره‌های هر رنگ در هر رج. این گزارش مستقل از کدهای نمادین Talim است و جمع رنگ‌های هر رج باید برابر عرض نقشه باشد.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4)
        });
        var saveRowColorCsv = new Button
        {
            Content = "ذخیرهٔ گزارش رج/رنگ به CSV",
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(4),
            HorizontalAlignment = HorizontalAlignment.Left
        };
        saveRowColorCsv.Click += SaveRowColorCsv_Click;
        rowColorPanel.Children.Add(saveRowColorCsv);
        _tabs.Items.Add(new TabItem { Header = "گزارش رنگ بر اساس رج", Content = rowColorPanel });
    }

    private static void AddField(Panel panel, string label, Control control)
    {
        var group = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(3), VerticalAlignment = VerticalAlignment.Center };
        group.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2) });
        group.Children.Add(control);
        panel.Children.Add(group);
    }

    private void PopulateMaskPalette()
    {
        _maskPalette.Items.Clear();
        for (var index = 0; index < _carpet.Palette.Count; index++)
        {
            var color = _carpet.Palette[index];
            _maskPalette.Items.Add(new ListBoxItem
            {
                Content = $"اندیس {index}  |  #{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                Tag = index,
                Foreground = new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue))
            });
        }
    }

    private CarpetPrintLayoutOptions ReadMapOptions()
    {
        var paper = (_paper.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        var width = paper == "A3" ? 297 : paper == "Letter" ? 215.9 : 210;
        var height = paper == "A3" ? 420 : paper == "Letter" ? 279.4 : 297;
        if (paper == "Custom")
        {
            width = ReadDouble(_paperWidth, "عرض کاغذ");
            height = ReadDouble(_paperHeight, "ارتفاع کاغذ");
        }
        else
        {
            _paperWidth.Text = width.ToString(CultureInfo.InvariantCulture);
            _paperHeight.Text = height.ToString(CultureInfo.InvariantCulture);
        }

        return new CarpetPrintLayoutOptions
        {
            PaperWidthMillimeters = width,
            PaperHeightMillimeters = height,
            MarginMillimeters = 10.2,
            TopMarginMillimeters = ReadDouble(_topMargin, "حاشیهٔ بالا"),
            BottomMarginMillimeters = ReadDouble(_bottomMargin, "حاشیهٔ پایین"),
            LeftMarginMillimeters = ReadDouble(_leftMargin, "حاشیهٔ چپ"),
            RightMarginMillimeters = ReadDouble(_rightMargin, "حاشیهٔ راست"),
            OverlapMillimeters = ReadDouble(_overlap, "هم‌پوشانی"),
            ScalePercent = ReadDouble(_scale, "مقیاس"),
            Landscape = _landscape.IsChecked == true
        };
    }

    private static double ReadDouble(TextBox box, string label)
    {
        var text = box.Text.Trim().Replace(',', '.');
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new ArgumentException($"{label} باید عدد معتبر باشد.");
        return value;
    }

    private static int ReadInt(TextBox box, string label, int minimum, int maximum)
    {
        if (!int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ||
            value < minimum || value > maximum)
            throw new ArgumentException($"{label} باید عددی بین {minimum} و {maximum} باشد.");
        return value;
    }

    private static string FormatNumber(int value, bool persian) =>
        persian ? CarpetPrintNumberFormatter.ToPersianDigits(value) : value.ToString(CultureInfo.InvariantCulture);

    private void RefreshPreview()
    {
        try
        {
            if (_tabs.SelectedIndex == 1)
                _viewer.Document = BuildMaskPreview();
            else if (_tabs.SelectedIndex == 2)
                _viewer.Document = BuildIndexDocument();
            else if (_tabs.SelectedIndex == 3)
                _viewer.Document = BuildRleDocument();
            else if (_tabs.SelectedIndex == 4)
                _viewer.Document = BuildPaletteDocument();
            else if (_tabs.SelectedIndex == 5)
                _viewer.Document = BuildReportDocument();
            else if (_tabs.SelectedIndex == 6)
                _viewer.Document = BuildTalimPreview();
            else if (_tabs.SelectedIndex == 7)
                _viewer.Document = BuildRowColorReportDocument();
            else
                _viewer.Document = BuildMapDocument();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "تنظیمات چاپ نامعتبر است", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private FlowDocument CreateDocument(double widthMm = 210, double heightMm = 297, double marginMm = 10, double? topMarginMm = null, double? bottomMarginMm = null, double? leftMarginMm = null, double? rightMarginMm = null)
    {
        var deviceIndependentPixelsPerMillimeter = CarpetPrintUnits.MillimetersToDip(1);
        var top = (topMarginMm ?? marginMm) * deviceIndependentPixelsPerMillimeter;
        var bottom = (bottomMarginMm ?? marginMm) * deviceIndependentPixelsPerMillimeter;
        var left = (leftMarginMm ?? marginMm) * deviceIndependentPixelsPerMillimeter;
        var right = (rightMarginMm ?? marginMm) * deviceIndependentPixelsPerMillimeter;
        return new FlowDocument
        {
            PageWidth = widthMm * deviceIndependentPixelsPerMillimeter,
            PageHeight = heightMm * deviceIndependentPixelsPerMillimeter,
            PagePadding = new Thickness(left, top, right, bottom),
            ColumnWidth = Math.Max(1, (widthMm * deviceIndependentPixelsPerMillimeter) - left - right),
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 9,
            Background = Brushes.White
        };
    }

    private FlowDocument BuildMapDocument()
    {
        var options = ReadMapOptions();
        if (_pointPaper.IsChecked == true || _showRuler.IsChecked == true)
        {
            var scale = options.ScalePercent / 100d;
            options = options with
            {
                MapLeftPaddingMillimeters = 2.2 * (70d / _carpet.Density.Horizontal) * scale,
                MapTopPaddingMillimeters = 1.1 * (70d / _carpet.Density.Vertical) * scale
            };
        }
        var plan = CarpetPrintLayout.Plan(_carpet.Grid.Width, _carpet.Grid.Height, _carpet.Density, options);
        var majorColumns = ReadInt(_majorColumns, "فاصلهٔ خطوط عمودی", 1, 1000);
        var majorRows = ReadInt(_majorRows, "فاصلهٔ خطوط افقی", 1, 1000);
        var pointInterval = ReadInt(_pointInterval, "فاصلهٔ شماره‌گذاری", 1, 1000);
        var blockColumns = ReadInt(_blockColumns, "تعداد بلوک عمودی", 0, 100);
        var blockRows = ReadInt(_blockRows, "تعداد بلوک افقی", 0, 100);
        var dividerThickness = ReadInt(_dividerThickness, "ضخامت خطوط جداکننده", 1, 30);
        var gridThickness = ReadInt(_gridThickness, "ضخامت خطوط فرعی", 1, 30);
        var majorGridThickness = ReadInt(_majorGridThickness, "ضخامت خطوط اصلی", 1, 30);
        var gridBrush = ParseBrush(_gridColor.Text);
        var gridColor = ((SolidColorBrush)gridBrush).Color;
        var gridThicknessKnots = gridThickness * 25.4 / (96d * Math.Min(plan.KnotWidthMillimeters, plan.KnotHeightMillimeters));
        var majorGridThicknessKnots = majorGridThickness * 25.4 / (96d * Math.Min(plan.KnotWidthMillimeters, plan.KnotHeightMillimeters));
        var dividerBrush = ParseBrush(_dividerColor.Text);
        var dividerThicknessKnots = dividerThickness * 25.4 / (96d * Math.Min(plan.KnotWidthMillimeters, plan.KnotHeightMillimeters));
        BitmapSource source = CarpetRenderer.Render(_carpet);
        if (_blackWhiteMap.IsChecked == true)
            source = new FormatConvertedBitmap(source, PixelFormats.Gray8, null, 0);
        source.Freeze();

        var document = CreateDocument(options.Landscape ? options.PaperHeightMillimeters : options.PaperWidthMillimeters,
            options.Landscape ? options.PaperWidthMillimeters : options.PaperHeightMillimeters,
            options.MarginMillimeters,
            options.EffectiveTopMarginMillimeters,
            options.EffectiveBottomMarginMillimeters,
            options.EffectiveLeftMarginMillimeters,
            options.EffectiveRightMarginMillimeters);

        foreach (var tile in plan.Tiles)
        {
            var crop = new CroppedBitmap(source,
                new Int32Rect(tile.StartX, tile.StartY, tile.WidthKnots, tile.HeightKnots));
            crop.Freeze();

            const double leftPad = 2.2;
            const double topPad = 1.1;
            var mapOffset = _pointPaper.IsChecked == true || _showRuler.IsChecked == true
                ? new Point(leftPad, topPad) : new Point(0, 0);
            var drawing = new DrawingGroup();
            drawing.Children.Add(new ImageDrawing(crop,
                new Rect(mapOffset.X, mapOffset.Y, tile.WidthKnots, tile.HeightKnots)));

            var minorGeometry = new GeometryGroup();
            var majorGeometry = new GeometryGroup();
            var halfGeometry = new GeometryGroup();
            if (_showGrid.IsChecked == true)
            {
                var knotArea = (long)tile.WidthKnots * tile.HeightKnots;
                var stride = knotArea <= 2_000_000 ? 1 : 5;
                for (var x = 0; x <= tile.WidthKnots; x += stride)
                {
                    if (_showMajorGrid.IsChecked == true && (tile.StartX + x) % majorColumns == 0) continue;
                    var px = mapOffset.X + x;
                    minorGeometry.Children.Add(new LineGeometry(new Point(px, mapOffset.Y),
                        new Point(px, mapOffset.Y + tile.HeightKnots)));
                }
                for (var y = 0; y <= tile.HeightKnots; y += stride)
                {
                    if (_showMajorGrid.IsChecked == true && (tile.StartY + y) % majorRows == 0) continue;
                    var py = mapOffset.Y + y;
                    minorGeometry.Children.Add(new LineGeometry(new Point(mapOffset.X, py),
                        new Point(mapOffset.X + tile.WidthKnots, py)));
                }
            }

            if (_showMajorGrid.IsChecked == true)
            {
                var firstX = ((tile.StartX + majorColumns - 1) / majorColumns) * majorColumns;
                for (var globalX = firstX; globalX <= tile.StartX + tile.WidthKnots; globalX += majorColumns)
                {
                    var x = mapOffset.X + globalX - tile.StartX;
                    majorGeometry.Children.Add(new LineGeometry(new Point(x, mapOffset.Y),
                        new Point(x, mapOffset.Y + tile.HeightKnots)));
                }
                var firstY = ((tile.StartY + majorRows - 1) / majorRows) * majorRows;
                for (var globalY = firstY; globalY <= tile.StartY + tile.HeightKnots; globalY += majorRows)
                {
                    var y = mapOffset.Y + globalY - tile.StartY;
                    majorGeometry.Children.Add(new LineGeometry(new Point(mapOffset.X, y),
                        new Point(mapOffset.X + tile.WidthKnots, y)));
                }
            }

            if (_halfGrid.IsChecked == true)
            {
                if ((long)tile.WidthKnots * tile.HeightKnots > 250_000)
                    throw new InvalidOperationException("برای جلوگیری از تولید فایل چاپ بسیار سنگین، Half Grid برای هر صفحه به ۲۵۰٬۰۰۰ گره محدود است. مقیاس را کاهش بده یا کاغذ بزرگ‌تری انتخاب کن.");
                for (var x = 0; x < tile.WidthKnots; x++)
                {
                    var px = mapOffset.X + x + 0.5;
                    halfGeometry.Children.Add(new LineGeometry(new Point(px, mapOffset.Y),
                        new Point(px, mapOffset.Y + tile.HeightKnots)));
                }
                for (var y = 0; y < tile.HeightKnots; y++)
                {
                    var py = mapOffset.Y + y + 0.5;
                    halfGeometry.Children.Add(new LineGeometry(new Point(mapOffset.X, py),
                        new Point(mapOffset.X + tile.WidthKnots, py)));
                }
            }

            if (minorGeometry.Children.Count > 0)
                drawing.Children.Add(new GeometryDrawing(null,
                    new Pen(new SolidColorBrush(Color.FromArgb(75, gridColor.R, gridColor.G, gridColor.B)), gridThicknessKnots * 0.55), minorGeometry));
            if (majorGeometry.Children.Count > 0)
                drawing.Children.Add(new GeometryDrawing(null,
                    new Pen(new SolidColorBrush(Color.FromArgb(205, gridColor.R, gridColor.G, gridColor.B)), majorGridThicknessKnots), majorGeometry));
            if (halfGeometry.Children.Count > 0)
                drawing.Children.Add(new GeometryDrawing(null,
                    new Pen(new SolidColorBrush(Color.FromArgb(100, gridColor.R, gridColor.G, gridColor.B)), gridThicknessKnots * 0.35), halfGeometry));

            if (blockColumns > 1)
            {
                for (var block = 1; block < blockColumns; block++)
                {
                    var globalX = (int)Math.Round(_carpet.Grid.Width * (double)block / blockColumns);
                    if (globalX < tile.StartX || globalX > tile.StartX + tile.WidthKnots) continue;
                    var x = mapOffset.X + globalX - tile.StartX;
                    var line = new LineGeometry(new Point(x, mapOffset.Y), new Point(x, mapOffset.Y + tile.HeightKnots));
                    drawing.Children.Add(new GeometryDrawing(null, new Pen(dividerBrush, dividerThicknessKnots), line));
                }
            }
            if (blockRows > 1)
            {
                for (var block = 1; block < blockRows; block++)
                {
                    var globalY = (int)Math.Round(_carpet.Grid.Height * (double)block / blockRows);
                    if (globalY < tile.StartY || globalY > tile.StartY + tile.HeightKnots) continue;
                    var y = mapOffset.Y + globalY - tile.StartY;
                    var line = new LineGeometry(new Point(mapOffset.X, y), new Point(mapOffset.X + tile.WidthKnots, y));
                    drawing.Children.Add(new GeometryDrawing(null, new Pen(dividerBrush, dividerThicknessKnots), line));
                }
            }

            if (_showRuler.IsChecked == true)
            {
                var rulerFontSize = ReadInt(_rulerFontSize, "اندازهٔ قلم خط‌کش", 1, 72);
                var rulerFontName = _rulerFontName.Text.Trim();
                if (rulerFontName.Length == 0)
                    throw new ArgumentException("نام قلم خط‌کش نباید خالی باشد.");
                var rulerFontBrush = ParseBrush(_rulerFontColor.Text);
                var rulerFontSizeKnots = rulerFontSize * 25.4 / (72d * Math.Min(plan.KnotWidthMillimeters, plan.KnotHeightMillimeters));
                AddPointPaperLabels(drawing, tile, mapOffset, pointInterval, _persianNumbers.IsChecked == true,
                    rulerFontName, rulerFontSizeKnots, _rulerFontBold.IsChecked == true,
                    _rulerFontItalic.IsChecked == true, _rulerFontUnderline.IsChecked == true,
                    _rulerFontStrikeOut.IsChecked == true, rulerFontBrush);
            }

            var border = new GeometryGroup();
            border.Children.Add(new RectangleGeometry(new Rect(mapOffset.X, mapOffset.Y, tile.WidthKnots, tile.HeightKnots)));
            drawing.Children.Add(new GeometryDrawing(null, new Pen(Brushes.Black, 0.08), border));
            drawing.Freeze();

            var pageHeader = ExpandTemplate(_header.Text, tile, plan.Tiles.Count);
            document.Blocks.Add(new Paragraph(new Run(pageHeader))
            {
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                BreakPageBefore = tile.PageNumber > 1,
                Margin = new Thickness(0, 0, 0, 3)
            });
            document.Blocks.Add(new Paragraph(new Run(
                $"نقشهٔ {FormatNumber(_carpet.Grid.Width, _persianNumbers.IsChecked == true)} × {FormatNumber(_carpet.Grid.Height, _persianNumbers.IsChecked == true)} گره | صفحه {FormatNumber(tile.PageNumber, _persianNumbers.IsChecked == true)} از {FormatNumber(plan.Tiles.Count, _persianNumbers.IsChecked == true)} | بلوک‌ها: {blockColumns} × {blockRows}"))
            {
                FontSize = 8,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 0, 0, 5)
            });

            var imageWidth = CarpetPrintUnits.MillimetersToDip(tile.PhysicalWidthMillimeters + mapOffset.X * plan.KnotWidthMillimeters);
            var imageHeight = CarpetPrintUnits.MillimetersToDip(tile.PhysicalHeightMillimeters + mapOffset.Y * plan.KnotHeightMillimeters);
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
                $"مقیاس {options.ScalePercent:0.##}% | قطعه {tile.WidthKnots} × {tile.HeightKnots} گره | ستون {tile.StartX + 1} تا {tile.StartX + tile.WidthKnots} | ردیف {tile.StartY + 1} تا {tile.StartY + tile.HeightKnots}"))
            {
                FontSize = 7,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 4, 0, 0)
            });
            document.Blocks.Add(new Paragraph(new Run(ExpandTemplate(_footer.Text, tile, plan.Tiles.Count)))
            {
                FontSize = 8,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 3, 0, 0)
            });
            document.Blocks.Add(CreateCalibrationBar());
        }

        return document;
    }

    private static void AddPointPaperLabels(
        DrawingGroup drawing,
        CarpetPrintTile tile,
        Point mapOffset,
        int interval,
        bool persian,
        string fontName,
        double fontSizeKnots,
        bool bold,
        bool italic,
        bool underline,
        bool strikeOut,
        Brush fontBrush)
    {
        var labels = new GeometryGroup();
        var typeface = new Typeface(
            new FontFamily(fontName),
            italic ? FontStyles.Italic : FontStyles.Normal,
            bold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);
        var decorations = new TextDecorationCollection();
        if (underline) decorations.Add(TextDecorations.Underline[0]);
        if (strikeOut) decorations.Add(TextDecorations.Strikethrough[0]);

        var firstColumn = ((tile.StartX + interval - 1) / interval) * interval;
        for (var globalX = firstColumn; globalX <= tile.StartX + tile.WidthKnots; globalX += interval)
        {
            var x = mapOffset.X + globalX - tile.StartX;
            var text = FormatNumberStatic(globalX + 1, persian);
            var formatted = new FormattedText(text, CultureInfo.InvariantCulture,
                persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                typeface, fontSizeKnots, fontBrush, 1d);
            if (decorations.Count > 0) formatted.SetTextDecorations(decorations);
            labels.Children.Add(formatted.BuildGeometry(new Point(x - formatted.Width / 2, 0.05)));
        }

        var firstRow = ((tile.StartY + interval - 1) / interval) * interval;
        for (var globalY = firstRow; globalY <= tile.StartY + tile.HeightKnots; globalY += interval)
        {
            var y = mapOffset.Y + globalY - tile.StartY;
            var text = FormatNumberStatic(globalY + 1, persian);
            var formatted = new FormattedText(text, CultureInfo.InvariantCulture,
                persian ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
                typeface, fontSizeKnots, fontBrush, 1d);
            if (decorations.Count > 0) formatted.SetTextDecorations(decorations);
            labels.Children.Add(formatted.BuildGeometry(new Point(0.05, y - formatted.Height / 2)));
        }
        if (labels.Children.Count > 0)
            drawing.Children.Add(new GeometryDrawing(fontBrush, null, labels));
    }

    private static string FormatNumberStatic(int value, bool persian) =>
        persian ? CarpetPrintNumberFormatter.ToPersianDigits(value) : value.ToString(CultureInfo.InvariantCulture);

    private string ExpandTemplate(string? template, CarpetPrintTile tile, int pageCount)
    {
        var value = template ?? string.Empty;
        return value.Replace("{carpet}", _carpet.Name, StringComparison.OrdinalIgnoreCase)
            .Replace("{page}", tile.PageNumber.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("{pages}", pageCount.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("{row}", tile.Row.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("{column}", tile.Column.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
    }

    private static Brush ParseBrush(string text)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(text.Trim())!;
            return new SolidColorBrush(color);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or ArgumentException)
        {
            throw new ArgumentException("رنگ جداکننده باید مانند #202020 یا نام یک رنگ معتبر باشد.");
        }
    }

    private static BlockUIContainer CreateCalibrationBar()
    {
        var width = CarpetPrintUnits.MillimetersToDip(50);
        var canvas = new Canvas { Width = width, Height = 20, Margin = new Thickness(0, 3, 0, 2) };
        canvas.Children.Add(new Line { X1 = 0, Y1 = 4, X2 = width, Y2 = 4, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new Line { X1 = 0, Y1 = 0, X2 = 0, Y2 = 8, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new Line { X1 = width, Y1 = 0, X2 = width, Y2 = 8, Stroke = Brushes.Black, StrokeThickness = 1 });
        canvas.Children.Add(new TextBlock { Text = "خط‌کش کنترل مقیاس: ۵۰ میلی‌متر", FontSize = 7 });
        Canvas.SetTop(canvas.Children[^1], 9);
        return new BlockUIContainer(canvas);
    }

    private FlowDocument BuildMaskPreview()
    {
        var selected = GetSelectedMaskIndices();
        if (selected.Count == 0)
            return SimpleNotice("برای پیش‌نمایش ماسک، دست‌کم یک رنگ را در فهرست انتخاب کن.");
        var mask = CarpetPrintMaskBuilder.Build(_carpet, selected, _invertMask.IsChecked == true);
        var pixels = mask.Pixels.ToArray();
        var bitmap = BitmapSource.Create(mask.Width, mask.Height, 300, 300, PixelFormats.Gray8, null, pixels, mask.Width);
        bitmap.Freeze();
        var document = CreateDocument();
        document.Blocks.Add(new Paragraph(new Run($"ماسک چاپی — اندیس‌های {string.Join(", ", selected)}"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold
        });
        document.Blocks.Add(new BlockUIContainer(new Image
        {
            Source = bitmap,
            Width = Math.Min(520, mask.Width),
            Height = Math.Min(520, mask.Height),
            Stretch = Stretch.Uniform
        }));
        return document;
    }

    private IReadOnlyList<int> GetSelectedMaskIndices() =>
        _maskPalette.SelectedItems.OfType<ListBoxItem>()
            .Select(item => (int)item.Tag)
            .Distinct()
            .Order()
            .ToArray();

    private void SaveMask_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selected = GetSelectedMaskIndices();
            if (selected.Count == 0)
                throw new ArgumentException("برای ساخت ماسک، دست‌کم یک رنگ را انتخاب کن.");
            var mask = CarpetPrintMaskBuilder.Build(_carpet, selected, _invertMask.IsChecked == true);
            var bytes = mask.Pixels.ToArray();
            var bitmap = BitmapSource.Create(mask.Width, mask.Height, 300, 300, PixelFormats.Gray8, null, bytes, mask.Width);
            bitmap.Freeze();

            var dialog = new SaveFileDialog
            {
                Title = "ذخیرهٔ ماسک چاپ",
                Filter = "TIFF image (*.tif;*.tiff)|*.tif;*.tiff",
                FileName = $"{_carpet.Name}-print-mask.tif",
                DefaultExt = ".tif",
                AddExtension = true
            };
            if (dialog.ShowDialog(this) != true) return;
            var encoder = new TiffBitmapEncoder { Compression = TiffCompressOption.Lzw };
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Create(dialog.FileName);
            encoder.Save(stream);
            MessageBox.Show(this, "ماسک TIFF با موفقیت ذخیره شد.", "ذخیرهٔ ماسک", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ساخت ماسک TIFF", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private FlowDocument BuildIndexDocument()
    {
        const long maximumPreviewKnots = 100_000;
        var totalKnots = checked((long)_carpet.Grid.Width * _carpet.Grid.Height);
        if (totalKnots > maximumPreviewKnots)
            return SimpleNotice($"پیش‌نمایش Index برای نقشه‌های بیش از {maximumPreviewKnots:N0} گره ساخته نمی‌شود تا حافظهٔ برنامه بیش از حد مصرف نشود. فایل کامل را از دکمهٔ «ذخیرهٔ اندیس‌ها CSV» خروجی بگیر.");

        var columns = ReadInt(_indexColumns, "تعداد ستون هر صفحه", 1, 500);
        var rows = ReadInt(_indexRows, "تعداد ردیف هر صفحه", 1, 500);
        var pages = CarpetPrintIndexPlanner.Plan(_carpet, columns, rows);
        var document = _indexLandscape.IsChecked == true
            ? CreateDocument(297, 210, 10)
            : CreateDocument(210, 297, 10);
        foreach (var page in pages)
        {
            document.Blocks.Add(new Paragraph(new Run(
                $"Print Carpet Indexes — {FormatNumber(page.PageNumber, _indexPersian.IsChecked == true)} / {FormatNumber(pages.Count, _indexPersian.IsChecked == true)} | شروع ستون {FormatNumber(page.StartColumn + 1, _indexPersian.IsChecked == true)}، ردیف {FormatNumber(page.StartRow + 1, _indexPersian.IsChecked == true)}"))
            {
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                BreakPageBefore = page.PageNumber > 1
            });
            var table = new Table { CellSpacing = 0 };
            var printableWidth = document.PageWidth - document.PagePadding.Left - document.PagePadding.Right;
            var indexCellWidth = printableWidth / page.Width;
            for (var x = 0; x < page.Width; x++)
                table.Columns.Add(new TableColumn { Width = new GridLength(indexCellWidth) });
            var group = new TableRowGroup();
            table.RowGroups.Add(group);
            for (var y = 0; y < page.Height; y++)
            {
                var row = new TableRow();
                for (var x = 0; x < page.Width; x++)
                {
                    var index = page.PaletteIndices[y * page.Width + x];
                    var color = _carpet.Palette[index];
                    var background = Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);
                    var luminance = (0.2126 * color.Red + 0.7152 * color.Green + 0.0722 * color.Blue);
                    var textBrush = luminance < 128 ? Brushes.White : Brushes.Black;
                    var label = FormatNumber(index, _indexPersian.IsChecked == true);
                    row.Cells.Add(new TableCell(new Paragraph(new Run(label) { Foreground = textBrush })
                    {
                        Margin = new Thickness(0),
                        TextAlignment = TextAlignment.Center
                    })
                    {
                        Background = new SolidColorBrush(background),
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(0.3),
                        Padding = new Thickness(1, 2, 1, 2)
                    });
                }
                group.Rows.Add(row);
            }
            document.Blocks.Add(table);
        }
        return document;
    }

    private FlowDocument BuildRleDocument()
    {
        const int maximumPreviewRuns = 50_000;
        var runs = CarpetPrintRleEncoder.Enumerate(_carpet)
            .Take(maximumPreviewRuns + 1)
            .ToArray();
        if (runs.Length > maximumPreviewRuns)
            return SimpleNotice($"پیش‌نمایش RLE بیش از {maximumPreviewRuns:N0} دنباله دارد. برای جلوگیری از مصرف بیش از حد حافظه، از دکمهٔ «ذخیرهٔ RLE به CSV» استفاده کن؛ CSV به‌صورت مرحله‌ای نوشته می‌شود.");

        var document = _rleLandscape.IsChecked == true
            ? CreateDocument(297, 210, 10)
            : CreateDocument(210, 297, 10);
        document.Blocks.Add(new Paragraph(new Run("Print Carpet RLE — کدگذاری طول دنبالهٔ افقی"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold
        });
        var rowsPerPage = 45;
        var pageCount = Math.Max(1, (runs.Count + rowsPerPage - 1) / rowsPerPage);
        for (var page = 0; page < pageCount; page++)
        {
            if (page > 0)
                document.Blocks.Add(new Paragraph(new Run($"RLE — صفحه {FormatNumber(page + 1, _rlePersian.IsChecked == true)}"))
                {
                    BreakPageBefore = true,
                    FontWeight = FontWeights.Bold
                });
            var table = new Table { CellSpacing = 0 };
            foreach (var width in new[] { 70d, 70d, 70d, 70d, 80d })
                table.Columns.Add(new TableColumn { Width = new GridLength(width) });
            var group = new TableRowGroup();
            table.RowGroups.Add(group);
            var header = new TableRow();
            foreach (var label in new[] { "ردیف", "ستون شروع", "طول دنباله", "اندیس رنگ", "نمونه رنگ" })
                header.Cells.Add(new TableCell(new Paragraph(new Run(label))) { FontWeight = FontWeights.Bold, Padding = new Thickness(2) });
            group.Rows.Add(header);

            foreach (var run in runs.Skip(page * rowsPerPage).Take(rowsPerPage))
            {
                var row = new TableRow();
                row.Cells.Add(TextCell(FormatNumber(run.Row + 1, _rlePersian.IsChecked == true)));
                row.Cells.Add(TextCell(FormatNumber(run.StartColumn + 1, _rlePersian.IsChecked == true)));
                row.Cells.Add(TextCell(FormatNumber(run.Length, _rlePersian.IsChecked == true)));
                row.Cells.Add(TextCell(FormatNumber(run.PaletteIndex, _rlePersian.IsChecked == true)));
                var color = _carpet.Palette[run.PaletteIndex];
                row.Cells.Add(new TableCell(new Paragraph(new Run($"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}")))
                {
                    Background = new SolidColorBrush(Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue)),
                    Padding = new Thickness(2)
                });
                group.Rows.Add(row);
            }
            document.Blocks.Add(table);
        }
        return document;
    }

    private void SaveIndexCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SavePrintCsvFile("ذخیرهٔ اندیس‌های نقشه", $"{_carpet.Name}-indexes.csv", writer =>
            {
                writer.WriteLine("row,column,palette_index,rgb");
                for (var y = 0; y < _carpet.Grid.Height; y++)
                for (var x = 0; x < _carpet.Grid.Width; x++)
                {
                    var index = _carpet.Grid.GetColorIndex(x, y);
                    if ((uint)index >= (uint)_carpet.Palette.Count)
                        throw new InvalidOperationException($"Knot ({x}, {y}) has invalid palette index {index}.");
                    var color = _carpet.Palette[index];
                    writer.Write((y + 1).ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write((x + 1).ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(index.ToString(CultureInfo.InvariantCulture)); writer.Write(",#");
                    writer.Write(color.Red.ToString("X2", CultureInfo.InvariantCulture));
                    writer.Write(color.Green.ToString("X2", CultureInfo.InvariantCulture));
                    writer.Write(color.Blue.ToString("X2", CultureInfo.InvariantCulture));
                    writer.WriteLine();
                }
            });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ذخیرهٔ Index CSV", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SaveRleCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SavePrintCsvFile("ذخیرهٔ RLE نقشه", $"{_carpet.Name}-rle.csv", writer =>
            {
                writer.WriteLine("row,start_column,length,palette_index,rgb");
                foreach (var run in CarpetPrintRleEncoder.Enumerate(_carpet))
                {
                    var color = _carpet.Palette[run.PaletteIndex];
                    writer.Write((run.Row + 1).ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write((run.StartColumn + 1).ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(run.Length.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(run.PaletteIndex.ToString(CultureInfo.InvariantCulture)); writer.Write(",#");
                    writer.Write(color.Red.ToString("X2", CultureInfo.InvariantCulture));
                    writer.Write(color.Green.ToString("X2", CultureInfo.InvariantCulture));
                    writer.Write(color.Blue.ToString("X2", CultureInfo.InvariantCulture));
                    writer.WriteLine();
                }
            });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ذخیرهٔ RLE CSV", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void SavePrintCsvFile(string title, string fileName, Action<StreamWriter> writeContents)
    {
        var safeName = string.Concat(fileName.Select(character =>
            System.IO.Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = "CSV file (*.csv)|*.csv",
            FileName = safeName,
            DefaultExt = ".csv",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;

        var temporaryPath = dialog.FileName + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp";
        try
        {
            using (var writer = new StreamWriter(temporaryPath, false, new UTF8Encoding(true)))
                writeContents(writer);
            File.Move(temporaryPath, dialog.FileName, true);
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        MessageBox.Show(this, "فایل CSV ذخیره شد.", "ذخیرهٔ خروجی", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static TableCell TextCell(string text) => new(new Paragraph(new Run(text))
    {
        Margin = new Thickness(0),
        TextAlignment = TextAlignment.Center
    })
    {
        Padding = new Thickness(2),
        BorderBrush = Brushes.LightGray,
        BorderThickness = new Thickness(0.3)
    };

    private FlowDocument BuildPaletteDocument()
    {
        var report = CarpetPrintPaletteReportBuilder.Build(_carpet);
        var style = (_paletteStyle.SelectedItem as ComboBoxItem)?.Tag is CarpetPrintPaletteStyle selected
            ? selected : CarpetPrintPaletteStyle.Classic;
        var entries = _usedPaletteOnly.IsChecked == true
            ? report.Entries
            : Enumerable.Range(0, _carpet.Palette.Count)
                .Select(index => report.Entries.FirstOrDefault(entry => entry.PaletteIndex == index)
                    ?? new CarpetPrintPaletteEntry(index, _carpet.Palette[index], 0, 0))
                .ToArray();
        var document = CreateDocument();
        document.Blocks.Add(new Paragraph(new Run($"چاپ پالت رنگ — {style}"))
        {
            FontSize = 14,
            FontWeight = FontWeights.Bold
        });

        if (style == CarpetPrintPaletteStyle.ColorList)
        {
            foreach (var entry in entries)
            {
                var color = entry.Color;
                var paragraph = new Paragraph(new Run(
                    $"#{entry.PaletteIndex}   #{color.Red:X2}{color.Green:X2}{color.Blue:X2}   {entry.KnotCount:N0} گره   {entry.Percentage:0.##}%"))
                {
                    Margin = new Thickness(0, 2, 0, 2)
                };
                paragraph.Inlines.FirstInline!.Foreground = Brushes.Black;
                document.Blocks.Add(paragraph);
            }
            return document;
        }

        var table = new Table { CellSpacing = 1 };
        var columns = style == CarpetPrintPaletteStyle.Swatches ? 4 : 5;
        for (var i = 0; i < columns; i++)
            table.Columns.Add(new TableColumn { Width = new GridLength(style == CarpetPrintPaletteStyle.Swatches ? 120 : 85) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);

        if (style == CarpetPrintPaletteStyle.Swatches)
        {
            for (var offset = 0; offset < entries.Count; offset += columns)
            {
                var row = new TableRow();
                for (var column = 0; column < columns; column++)
                {
                    if (offset + column >= entries.Count)
                    {
                        row.Cells.Add(new TableCell(new Paragraph(new Run(" "))));
                        continue;
                    }
                    var entry = entries[offset + column];
                    var color = Color.FromArgb(entry.Color.Alpha, entry.Color.Red, entry.Color.Green, entry.Color.Blue);
                    row.Cells.Add(new TableCell(new Paragraph(new Run(
                        $"#{entry.PaletteIndex}\n#{entry.Color.Red:X2}{entry.Color.Green:X2}{entry.Color.Blue:X2}")))
                    {
                        Background = new SolidColorBrush(color),
                        Foreground = Brushes.Black,
                        Padding = new Thickness(8)
                    });
                }
                group.Rows.Add(row);
            }
        }
        else
        {
            var header = new TableRow();
            foreach (var label in new[] { "رنگ", "اندیس", "تعداد گره", "درصد", "RGB" })
                header.Cells.Add(new TableCell(new Paragraph(new Run(label))) { FontWeight = FontWeights.Bold });
            group.Rows.Add(header);
            foreach (var entry in entries)
            {
                var row = new TableRow();
                var color = Color.FromArgb(entry.Color.Alpha, entry.Color.Red, entry.Color.Green, entry.Color.Blue);
                row.Cells.Add(new TableCell(new Paragraph(new Run(" ")))
                {
                    Background = new SolidColorBrush(color),
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(0.5)
                });
                row.Cells.Add(TextCell(FormatNumber(entry.PaletteIndex, false)));
                row.Cells.Add(TextCell(entry.KnotCount.ToString("N0", CultureInfo.InvariantCulture)));
                row.Cells.Add(TextCell(entry.Percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"));
                row.Cells.Add(TextCell($"#{entry.Color.Red:X2}{entry.Color.Green:X2}{entry.Color.Blue:X2}"));
                group.Rows.Add(row);
            }
        }
        document.Blocks.Add(table);
        return document;
    }

    private FlowDocument BuildReportDocument()
    {
        var report = CarpetPrintPaletteReportBuilder.Build(_carpet);
        var widthCm = _carpet.Grid.Width / _carpet.Density.Horizontal * 7;
        var heightCm = _carpet.Grid.Height / _carpet.Density.Vertical * 7;
        var document = CreateDocument();
        document.Blocks.Add(new Paragraph(new Run($"گزارش چاپ فرش — {_carpet.Name}"))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold
        });
        if (!string.IsNullOrWhiteSpace(_reportDesigner.Text))
            document.Blocks.Add(new Paragraph(new Run($"طراح: {_reportDesigner.Text.Trim()}")) { FontSize = 10 });
        foreach (var line in new[]
        {
            $"ابعاد نقشه: {_carpet.Grid.Width:N0} × {_carpet.Grid.Height:N0} گره",
            $"ابعاد فیزیکی بر اساس تراکم: {widthCm:0.##} × {heightCm:0.##} سانتی‌متر",
            $"تراکم: {_carpet.Density.Horizontal:N0} × {_carpet.Density.Vertical:N0} گره در ۷ سانتی‌متر",
            $"تعداد کل گره‌ها: {report.TotalKnots:N0}",
            $"تعداد رنگ‌های استفاده‌شده: {report.Entries.Count:N0}"
        })
        {
            document.Blocks.Add(new Paragraph(new Run(line)) { FontSize = 10 });
        }

        var table = new Table { CellSpacing = 0 };
        foreach (var width in new[] { 25d, 50d, 70d, 45d, 60d, 60d, 60d })
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        var header = new TableRow();
        foreach (var label in new[] { "رنگ", "اندیس", "گره", "درصد", "مصرف g", "موجودی g", "خرید g" })
            header.Cells.Add(new TableCell(new Paragraph(new Run(label))) { FontWeight = FontWeights.Bold, Padding = new Thickness(2) });
        group.Rows.Add(header);

        foreach (var entry in report.Entries)
        {
            var row = new TableRow();
            var color = Color.FromArgb(entry.Color.Alpha, entry.Color.Red, entry.Color.Green, entry.Color.Blue);
            row.Cells.Add(new TableCell(new Paragraph(new Run(" ")))
            {
                Background = new SolidColorBrush(color),
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(0.5)
            });
            row.Cells.Add(TextCell(entry.PaletteIndex.ToString(CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(entry.KnotCount.ToString("N0", CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(entry.Percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"));

            if (_carpet.YarnProfiles.TryGetValue(entry.PaletteIndex, out var profile))
            {
                var grams = entry.KnotCount * profile.GramsPerThousandKnots / 1000d;
                var stock = YarnStockLedger.GetBalance(profile.InventoryGrams, _carpet.YarnStockMovements, entry.PaletteIndex);
                row.Cells.Add(TextCell(grams.ToString("0.##", CultureInfo.InvariantCulture)));
                row.Cells.Add(TextCell(stock.ToString("0.##", CultureInfo.InvariantCulture)));
                row.Cells.Add(TextCell(Math.Max(0, grams - stock).ToString("0.##", CultureInfo.InvariantCulture)));
            }
            else
            {
                row.Cells.Add(TextCell("—"));
                row.Cells.Add(TextCell("—"));
                row.Cells.Add(TextCell("بدون کالیبراسیون"));
            }
            group.Rows.Add(row);
        }
        document.Blocks.Add(table);
        document.Blocks.Add(new Paragraph(new Run("توجه: مقادیر نخ بر اساس تنظیمات کالیبراسیون هر رنگ محاسبه می‌شوند؛ برای رنگ فاقد کالیبراسیون، مقدار مصرف حدس زده نشده است."))
        {
            Foreground = Brushes.DarkRed,
            FontSize = 8
        });
        return document;
    }


    private void SaveReportCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var safeName = string.IsNullOrWhiteSpace(_carpet.Name) ? "carpet" : _carpet.Name;
            SavePrintCsvFile("ذخیرهٔ گزارش تولید CSV", $"{safeName}-production-report.csv",
                writer => CarpetPrintReportCsvBuilder.Write(writer, _carpet, _reportDesigner.Text));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ذخیرهٔ گزارش تولید", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private FlowDocument BuildRowColorReportDocument()
    {
        const int maximumPreviewEntries = 100_000;
        var entries = CarpetRowColorReportBuilder.Enumerate(_carpet)
            .Take(maximumPreviewEntries + 1)
            .ToArray();
        if (entries.Length > maximumPreviewEntries)
            return SimpleNotice($"پیش‌نمایش گزارش رج/رنگ بیش از {maximumPreviewEntries:N0} ردیف دارد. برای جلوگیری از مصرف بیش از حد حافظه، از دکمهٔ «ذخیرهٔ گزارش رج و رنگ CSV» استفاده کن؛ خروجی CSV به‌صورت مرحله‌ای نوشته می‌شود.");

        var totalKnots = checked((long)_carpet.Grid.Width * _carpet.Grid.Height);
        var document = CreateDocument();
        document.Blocks.Add(new Paragraph(new Run($"گزارش تعداد رنگ در هر رج — {_carpet.Name}"))
        {
            FontSize = 16,
            FontWeight = FontWeights.Bold
        });
        document.Blocks.Add(new Paragraph(new Run(
            $"ابعاد: {_carpet.Grid.Width:N0} ستون × {_carpet.Grid.Height:N0} رج | مجموع گره‌ها: {totalKnots:N0}"))
        {
            FontSize = 10
        });

        var table = new Table { CellSpacing = 0 };
        foreach (var width in new[] { 48d, 55d, 75d, 95d, 95d, 95d })
            table.Columns.Add(new TableColumn { Width = new GridLength(width) });
        var group = new TableRowGroup();
        table.RowGroups.Add(group);
        var header = new TableRow();
        foreach (var label in new[] { "رج", "اندیس رنگ", "تعداد گره", "R", "G", "B" })
            header.Cells.Add(new TableCell(new Paragraph(new Run(label)))
            {
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(2)
            });
        group.Rows.Add(header);

        foreach (var entry in entries)
        {
            var color = _carpet.Palette[entry.PaletteIndex];
            var row = new TableRow();
            row.Cells.Add(TextCell(entry.Row.ToString(CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(entry.PaletteIndex.ToString(CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(entry.KnotCount.ToString("N0", CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(color.Red.ToString(CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(color.Green.ToString(CultureInfo.InvariantCulture)));
            row.Cells.Add(TextCell(color.Blue.ToString(CultureInfo.InvariantCulture)));
            group.Rows.Add(row);
        }
        document.Blocks.Add(table);
        document.Blocks.Add(new Paragraph(new Run("کنترل صحت: مجموع تعداد رنگ‌ها در هر رج دقیقاً برابر تعداد ستون‌های نقشه است."))
        {
            FontSize = 8,
            Foreground = Brushes.DarkGreen
        });
        return document;
    }

    private void SaveRowColorCsv_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SavePrintCsvFile("ذخیرهٔ گزارش رج و رنگ", "carpet-row-color-report.csv", writer =>
            {
                writer.WriteLine("row,palette_index,knot_count,red,green,blue");
                foreach (var entry in CarpetRowColorReportBuilder.Enumerate(_carpet))
                {
                    var color = _carpet.Palette[entry.PaletteIndex];
                    writer.Write(entry.Row.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(entry.PaletteIndex.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(entry.KnotCount.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(color.Red.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(color.Green.ToString(CultureInfo.InvariantCulture)); writer.Write(",");
                    writer.Write(color.Blue.ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine();
                }
            });
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ذخیرهٔ گزارش", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private CarpetTalimOptions ReadTalimOptions()
    {
        var weavers = ReadInt(_talamWeavers, "تعداد بافنده", 1, 32);
        var blockSize = ReadInt(_talamBlockSize, "اندازهٔ بلوک", 0, 10_000);
        var offset = ReadInt(_talamOffset, "Offset بلوک", 0, 1_000);
        var checkpoint = ReadInt(_talamCheckpoint, "فاصلهٔ Checkpoint", 0, 10_000);
        var seed = ReadInt(_talamSeed, "Seed", int.MinValue, int.MaxValue);
        var symbols = new Dictionary<int, string>();
        foreach (var rawLine in _talamSymbols.Text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length == 0) continue;
            var separator = line.IndexOf('=');
            if (separator <= 0 || separator == line.Length - 1)
                throw new ArgumentException($"خط جدول نماد نامعتبر است: {line}. قالب درست index=symbol است.");
            if (!int.TryParse(line[..separator].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var paletteIndex) ||
                (uint)paletteIndex >= (uint)_carpet.Palette.Count)
                throw new ArgumentException($"اندیس پالت در خط جدول نماد معتبر نیست: {line}");
            if (!symbols.TryAdd(paletteIndex, line[(separator + 1)..].Trim()))
                throw new ArgumentException($"برای اندیس رنگ {paletteIndex} بیش از یک نماد تعریف شده است.");
        }

        return new CarpetTalimOptions
        {
            WeaverCount = weavers,
            BlockSize = blockSize,
            BlockSizeOffset = offset,
            CheckpointEveryRows = checkpoint,
            RandomSeed = seed,
            ColorSymbols = symbols.Count == 0 ? null : symbols
        };
    }

    private void GenerateTalim_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = CarpetTalimEncoder.Encode(_carpet, ReadTalimOptions());
            _latestTalimText = result.Text;
            _tabs.SelectedIndex = 6;
            _viewer.Document = BuildTalimPreview();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ساخت Talim", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private FlowDocument BuildTalimPreview()
    {
        if (string.IsNullOrWhiteSpace(_latestTalimText))
            return SimpleNotice("تنظیمات را وارد کن و روی «ساخت خروجی Talim» بزن. برای پیش‌نمایش، دستورهای نماد/تعداد گره ساخته می‌شوند.");

        var document = CreateDocument();
        var pageBreakBeforeNextRow = false;
        foreach (var line in _latestTalimText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
        {
            if (line.StartsWith("ROW ", StringComparison.Ordinal))
            {
                document.Blocks.Add(new Paragraph(new Run(line))
                {
                    FontWeight = FontWeights.Bold,
                    FontSize = 10,
                    BreakPageBefore = pageBreakBeforeNextRow,
                    Margin = new Thickness(0, 4, 0, 1)
                });
                pageBreakBeforeNextRow = false;
            }
            else if (line.StartsWith("========== CHECKPOINT", StringComparison.Ordinal))
            {
                document.Blocks.Add(new Paragraph(new Run(line))
                {
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.DarkRed,
                    Margin = new Thickness(0, 4, 0, 4)
                });
                pageBreakBeforeNextRow = true;
            }
            else if (line.StartsWith("  W", StringComparison.Ordinal))
            {
                document.Blocks.Add(new Paragraph(new Run(line))
                {
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 8,
                    Margin = new Thickness(0, 0, 0, 1)
                });
            }
            else
            {
                var heading = line.StartsWith("TALIM", StringComparison.Ordinal) || line == "COLOR KEY" || line == "ROW INSTRUCTIONS";
                document.Blocks.Add(new Paragraph(new Run(line))
                {
                    FontSize = heading ? 11 : 8,
                    FontWeight = heading ? FontWeights.Bold : FontWeights.Normal,
                    Margin = new Thickness(0, 0, 0, 1)
                });
            }
        }
        return document;
    }

    private void SaveTalim_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_latestTalimText))
            {
                var result = CarpetTalimEncoder.Encode(_carpet, ReadTalimOptions());
                _latestTalimText = result.Text;
                _viewer.Document = BuildTalimPreview();
            }

            var safeName = string.Concat(_carpet.Name.Select(character =>
                System.IO.Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
            var dialog = new SaveFileDialog
            {
                Title = "ذخیرهٔ دستورهای Talim",
                Filter = "Talim text (*.txt)|*.txt",
                FileName = $"{(string.IsNullOrWhiteSpace(safeName) ? "carpet" : safeName)}-talim.txt",
                DefaultExt = ".txt",
                AddExtension = true
            };
            if (dialog.ShowDialog(this) != true) return;
            File.WriteAllText(dialog.FileName, _latestTalimText, new UTF8Encoding(true));
            MessageBox.Show(this, "فایل متن Talim ذخیره شد.", "ذخیرهٔ Talim", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            MessageBox.Show(this, exception.Message, "خطا در ذخیرهٔ Talim", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private FlowDocument SimpleNotice(string message)
    {
        var document = CreateDocument();
        document.Blocks.Add(new Paragraph(new Run(message))
        {
            FontSize = 12,
            Foreground = Brushes.DarkRed
        });
        return document;
    }

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        if (_viewer.Document is null) return;
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            dialog.PrintDocument(((IDocumentPaginatorSource)_viewer.Document).DocumentPaginator, Title);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, exception.Message, "خطای چاپ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
