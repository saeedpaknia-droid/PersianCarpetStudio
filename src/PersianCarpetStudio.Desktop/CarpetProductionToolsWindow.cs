using Microsoft.Win32;
using PersianCarpetStudio.Core;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PersianCarpetStudio.Desktop;

/// <summary>
/// Production-oriented tools inspired by the documented Booria workflows:
/// vectorization, machine travel planning, float checking, creel mapping,
/// pile/loop visualization, cross-planting reports and palette harmonies.
/// All operations work on immutable/copy results and never execute vendor binaries.
/// </summary>
public sealed class CarpetProductionToolsWindow : Window
{
    private CarpetDocument _document;
    private readonly List<CarpetCreelAssignmentRow> _creelRows = [];
    private IReadOnlyList<CarpetVectorPath> _vectorPaths = Array.Empty<CarpetVectorPath>();
    private IReadOnlyList<CarpetFloatRun> _floatRuns = Array.Empty<CarpetFloatRun>();

    private readonly ComboBox _vectorColor = new();
    private readonly ComboBox _vectorMode = new();
    private readonly ComboBox _vectorDirection = new();
    private readonly TextBox _minimumComponent = new() { Text = "1" };
    private readonly TextBox _fillAngle = new() { Text = "45" };
    private readonly TextBox _stitchSpeed = new() { Text = "120" };
    private readonly TextBox _travelSpeed = new() { Text = "500" };
    private readonly TextBox _manualPolylinePoints = new() { Text = "0,0; 10,0; 10,10" };
    private readonly CheckBox _manualPolylineClosed = new() { Content = "بستن مسیر چندخطی", IsChecked = false };
    private readonly TextBox _machineOriginX = new() { Text = "0" };
    private readonly TextBox _machineOriginY = new() { Text = "0" };
    private readonly TextBox _machineWidth = new() { Text = "1000" };
    private readonly TextBox _machineHeight = new() { Text = "1000" };
    private readonly CheckBox _reverseMachineX = new() { Content = "معکوس‌کردن محور X" };
    private readonly CheckBox _reverseMachineY = new() { Content = "معکوس‌کردن محور Y" };
    private readonly TextBox _offsetDistance = new() { Text = "0.5" };
    private readonly CheckBox _pauseForColorChange = new() { Content = "توقف برای تعویض رنگ", IsChecked = false };
    private readonly TextBlock _vectorResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _editPathIndex = new();
    private readonly ComboBox _joinPathIndex = new();
    private readonly TextBox _editPointIndex = new() { Text = "0" };
    private readonly TextBox _editPointX = new() { Text = "0" };
    private readonly TextBox _editPointY = new() { Text = "0" };
    private readonly TextBox _joinGap = new() { Text = "2" };
    private readonly TextBox _simplifyTolerance = new() { Text = "0.1" };

    private readonly ComboBox _floatColor = new();
    private readonly ComboBox _floatReplacement = new();
    private readonly ComboBox _floatDirection = new();
    private readonly ComboBox _floatRepairStrategy = new();
    private readonly CheckBox _floatIncludeDiagonals = new() { Content = "در رأی همسایه‌ها، قطرها هم محاسبه شوند", IsChecked = true };
    private readonly TextBox _maximumFloat = new() { Text = "4" };
    private readonly TextBlock _floatResult = new() { TextWrapping = TextWrapping.Wrap };

    private readonly TextBox _plantHeight = new() { Text = "500" };
    private readonly TextBox _maximumFrameColors = new() { Text = "8" };
    private readonly TextBox _availablePlantSlots = new() { Text = "8" };
    private readonly TextBlock _crossPlantingResult = new() { TextWrapping = TextWrapping.Wrap };
    private string _lastCrossPlantingCsv = string.Empty;
    private KnotGrid? _crossPlantingSourceGrid;

    private readonly ComboBox _pileSource = new();
    private readonly ComboBox _pileForeground = new();
    private readonly ComboBox _pileBackground = new();
    private readonly ComboBox _pilePattern = new();
    private readonly TextBox _pileScale = new() { Text = "1" };
    private readonly CheckBox _flipAlternateRows = new() { Content = "Flip on alternate row", IsChecked = false };
    private readonly TextBlock _pileResult = new() { TextWrapping = TextWrapping.Wrap };

    private readonly ComboBox _harmonySource = new();
    private readonly ComboBox _harmonyKind = new();
    private readonly TextBox _harmonyShades = new() { Text = "1" };
    private readonly TextBlock _harmonyResult = new() { TextWrapping = TextWrapping.Wrap };

    private readonly ComboBox _gradientStart = new();
    private readonly ComboBox _gradientEnd = new();
    private readonly ComboBox _gradientDirection = new();
    private readonly TextBox _gradientX = new() { Text = "0" };
    private readonly TextBox _gradientY = new() { Text = "0" };
    private readonly TextBox _gradientWidth;
    private readonly TextBox _gradientHeight;
    private readonly TextBox _gradientSteps = new() { Text = "16" };
    private readonly TextBox _gradientStops = new() { Text = "0:0; 1:1", AcceptsReturn = true, Height = 64, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _gradientResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _vintageIntensity = new() { Text = "0.65" };
    private readonly TextBox _vintageWarmth = new() { Text = "0.25" };
    private readonly TextBox _vintageFade = new() { Text = "0.08" };
    private readonly TextBlock _vintageResult = new() { TextWrapping = TextWrapping.Wrap };

    private readonly ComboBox _cleanupColor = new();
    private readonly TextBox _smallComponentLimit = new() { Text = "1" };
    private readonly ComboBox _spotConnectivity = new();
    private readonly TextBox _neighborVotes = new() { Text = "5" };
    private readonly ComboBox _neighborConnectivity = new();
    private readonly TextBlock _cleanupResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _patternFilterTemplate = new()
    {
        Text = "* 1 *\n1 0 1\n* 1 *",
        AcceptsReturn = true,
        Height = 76,
        TextWrapping = TextWrapping.Wrap
    };
    private readonly ComboBox _patternFilterReplacement = new();
    private readonly CheckBox _patternFilterPartial = new()
    {
        Content = "اجازهٔ تطبیق ناقص در لبهٔ نقشه",
        IsChecked = false
    };
    private readonly CheckBox _globalCleanupSpots = new()
    {
        Content = "حذف لکه‌های کوچک",
        IsChecked = true
    };
    private readonly CheckBox _globalCleanupNeighbors = new()
    {
        Content = "فیلتر همسایگی",
        IsChecked = false
    };
    private readonly CheckBox _globalCleanupPattern = new()
    {
        Content = "فیلتر الگوی بالا",
        IsChecked = false
    };
    private readonly ComboBox _conditionalTarget = new();
    private readonly ComboBox _conditionalReplacement = new();
    private readonly ComboBox _conditionalNeighbor = new();
    private readonly TextBox _conditionalMinimumNeighbors = new() { Text = "2" };
    private readonly CheckBox _conditionalDiagonals = new() { Content = "شامل همسایه‌های قطری", IsChecked = true };

    private readonly TextBox _regionSeedX = new() { Text = "0" };
    private readonly TextBox _regionSeedY = new() { Text = "0" };
    private readonly ComboBox _regionConnectivity = new();
    private readonly ComboBox _regionReplacement = new();
    private readonly TextBlock _regionSelectionResult = new() { TextWrapping = TextWrapping.Wrap };
    private CarpetRegionSelection? _regionSelection;
    private readonly TextBox _cloneSourceX = new() { Text = "0" };
    private readonly TextBox _cloneSourceY = new() { Text = "0" };
    private readonly TextBox _cloneTargetX = new() { Text = "10" };
    private readonly TextBox _cloneTargetY = new() { Text = "10" };
    private readonly TextBox _cloneRadius = new() { Text = "5" };
    private readonly TextBlock _cloneResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _airbrushColor = new();
    private readonly TextBox _airbrushCenterX = new() { Text = "0" };
    private readonly TextBox _airbrushCenterY = new() { Text = "0" };
    private readonly TextBox _airbrushRadius = new() { Text = "6" };
    private readonly TextBox _airbrushDensity = new() { Text = "0.35" };
    private readonly TextBox _airbrushSeed = new() { Text = "1" };
    private readonly TextBlock _airbrushResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _lassoVertices = new() { Text = "1,1; 3,1; 3,3; 1,3", AcceptsReturn = true, Height = 90, TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _lassoReplacement = new();
    private readonly TextBlock _lassoResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _clipboardStartX = new() { Text = "0" };
    private readonly TextBox _clipboardStartY = new() { Text = "0" };
    private readonly TextBox _clipboardEndX = new() { Text = "10" };
    private readonly TextBox _clipboardEndY = new() { Text = "10" };
    private readonly TextBox _clipboardTargetX = new() { Text = "12" };
    private readonly TextBox _clipboardTargetY = new() { Text = "12" };
    private readonly ComboBox _clipboardTransparentColor = new();
    private readonly ComboBox _clipboardRotation = new();
    private readonly CheckBox _clipboardMirrorHorizontal = new() { Content = "آینه‌ای افقی" };
    private readonly CheckBox _clipboardMirrorVertical = new() { Content = "آینه‌ای عمودی" };
    private readonly CheckBox _clipboardClipToBounds = new() { Content = "برش قسمت خارج از نقشه (Clip)", IsChecked = false };
    private readonly TextBlock _clipboardResult = new() { TextWrapping = TextWrapping.Wrap };
    private KnotGrid? _clipboardGrid;
    private PaletteColor[]? _clipboardPalette;
    private readonly TextBox _curveStartX = new() { Text = "2" };
    private readonly TextBox _curveStartY = new() { Text = "2" };
    private readonly TextBox _curveControl1X = new() { Text = "2" };
    private readonly TextBox _curveControl1Y = new() { Text = "10" };
    private readonly TextBox _curveControl2X = new() { Text = "10" };
    private readonly TextBox _curveControl2Y = new() { Text = "10" };
    private readonly TextBox _curveEndX = new() { Text = "10" };
    private readonly TextBox _curveEndY = new() { Text = "2" };
    private readonly ComboBox _curveColor = new();
    private readonly ComboBox _curveSymmetry = new();
    private readonly TextBlock _curveResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _spiralCenterX = new() { Text = "0" };
    private readonly TextBox _spiralCenterY = new() { Text = "0" };
    private readonly TextBox _spiralTurns = new() { Text = "3" };
    private readonly TextBox _spiralStartRadius = new() { Text = "0" };
    private readonly TextBox _spiralEndRadius = new() { Text = "8" };
    private readonly TextBox _spiralBrushRadius = new() { Text = "0" };
    private readonly ComboBox _spiralColor = new();
    private readonly ComboBox _spiralSymmetry = new();
    private readonly CheckBox _spiralClockwise = new() { Content = "چرخش ساعت‌گرد", IsChecked = true };
    private readonly TextBlock _spiralResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _primitiveFirstX = new() { Text = "2" };
    private readonly TextBox _primitiveFirstY = new() { Text = "2" };
    private readonly TextBox _primitiveSecondX = new() { Text = "10" };
    private readonly TextBox _primitiveSecondY = new() { Text = "10" };
    private readonly ComboBox _primitiveShape = new();
    private readonly ComboBox _primitiveColor = new();
    private readonly ComboBox _primitiveSymmetry = new();
    private readonly CheckBox _primitiveFilled = new() { Content = "شکل توپر (برای مستطیل و بیضی)" };
    private readonly TextBlock _primitiveResult = new() { TextWrapping = TextWrapping.Wrap };
    private CarpetPolygonSelection? _lassoSelection;
    private readonly ComboBox _mapColorA = new();
    private readonly ComboBox _mapColorB = new();
    private readonly ComboBox _paletteSortMode = new();
    private readonly TextBlock _paletteManagementResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _shiftFirst = new() { Text = "0" };
    private readonly TextBox _shiftLast = new() { Text = "1" };
    private readonly TextBox _shiftOffset = new() { Text = "1" };
    private readonly TextBlock _mapColorOpsResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _paperColor = new();
    private readonly ComboBox _edgeColor = new();
    private readonly ComboBox _edgeBackground = new();
    private readonly TextBox _edgeThreshold = new() { Text = "18" };
    private readonly CheckBox _edgeDiagonals = new() { Content = "بررسی همسایه‌های قطری" };
    private readonly ComboBox _paperDirection = new();
    private readonly TextBox _paperCoverage = new() { Text = "0.65" };
    private readonly TextBox _paperSearchRadius = new() { Text = "4" };
    private readonly TextBlock _paperRemovalResult = new() { TextWrapping = TextWrapping.Wrap };
    private CarpetColorDictionary? _colorDictionary;
    private CarpetBorderTemplate? _borderTemplate;
    private CarpetPalette? _importedPalette;
    private readonly TextBlock _interopResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _borderSides = new();
    private readonly ComboBox _borderShape = new();
    private readonly ComboBox _borderColor1 = new();
    private readonly ComboBox _borderColor2 = new();
    private readonly ComboBox _borderColor3 = new();
    private readonly TextBox _borderWidth1 = new() { Text = "3" };
    private readonly TextBox _borderWidth2 = new() { Text = "2" };
    private readonly TextBox _borderWidth3 = new() { Text = "1" };
    private readonly CheckBox _preserveBorderCorners = new() { Content = "حفظ نقش اصلی در چهار گوشهٔ قاب مستطیلی", IsChecked = true };
    private readonly TextBlock _borderWizardResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _motifBorderSides = new();
    private readonly TextBox _motifBorderOffset = new() { Text = "0" };
    private readonly CheckBox _motifBorderMirror = new() { Content = "آینه‌ای‌کردن تکرارهای یکی‌درمیان" };
    private readonly CheckBox _motifBorderPreserveCorners = new() { Content = "حفظ گوشه‌های بالا و پایین" , IsChecked = true };
    private readonly TextBlock _motifBorderResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _motifCornerSelection = new();
    private readonly ComboBox _motifCornerRotation = new();
    private readonly CheckBox _motifCornerMirrorHorizontal = new() { Content = "آینه‌ای افقی" };
    private readonly CheckBox _motifCornerMirrorVertical = new() { Content = "آینه‌ای عمودی" };
    private readonly TextBlock _motifCornerResult = new() { TextWrapping = TextWrapping.Wrap };
    private KnotGrid? _savedMotifGrid;
    private string? _savedMotifName;
    private readonly TextBox _motifName = new() { Text = "نقش جدید" };
    private readonly TextBox _motifCatalogDirectory = new();
    private readonly TextBox _motifCatalogSearch = new();
    private readonly ListBox _motifCatalogList = new() { MinHeight = 100, MaxHeight = 180 };
    private readonly TextBlock _motifCatalogResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _motifLibraryResult = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBox _repeatColumns = new() { Text = "2" };
    private readonly TextBox _repeatRows = new() { Text = "2" };
    private readonly TextBox _repeatGapX = new() { Text = "0" };
    private readonly TextBox _repeatGapY = new() { Text = "0" };
    private readonly ComboBox _repeatGapColor = new();
    private readonly CheckBox _repeatMirrorColumns = new() { Content = "آینه‌ای‌کردن ستون‌های زوج" };
    private readonly CheckBox _repeatMirrorRows = new() { Content = "آینه‌ای‌کردن ردیف‌های زوج" };
    private readonly CheckBox _repeatStaggerRows = new() { Content = "جابجایی نیم‌عرضی ردیف‌های زوج" };
    private readonly TextBlock _patternRepeatResult = new() { TextWrapping = TextWrapping.Wrap };

    private readonly TextBox _perspectiveTlX = new() { Text = "0" };
    private readonly TextBox _perspectiveTlY = new() { Text = "0" };
    private readonly TextBox _perspectiveTrX;
    private readonly TextBox _perspectiveTrY = new() { Text = "0" };
    private readonly TextBox _perspectiveBrX;
    private readonly TextBox _perspectiveBrY;
    private readonly TextBox _perspectiveBlX = new() { Text = "0" };
    private readonly TextBox _perspectiveBlY;
    private readonly TextBox _perspectiveWidth;
    private readonly TextBox _perspectiveHeight;
    private readonly TextBlock _perspectiveResult = new() { TextWrapping = TextWrapping.Wrap };

    public CarpetProductionToolsWindow(CarpetDocument document)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _gradientWidth = new TextBox { Text = document.Grid.Width.ToString(CultureInfo.InvariantCulture) };
        _gradientHeight = new TextBox { Text = document.Grid.Height.ToString(CultureInfo.InvariantCulture) };
        _perspectiveTrX = new TextBox { Text = document.Grid.Width.ToString(CultureInfo.InvariantCulture) };
        _perspectiveBrX = new TextBox { Text = document.Grid.Width.ToString(CultureInfo.InvariantCulture) };
        _perspectiveBrY = new TextBox { Text = document.Grid.Height.ToString(CultureInfo.InvariantCulture) };
        _perspectiveBlY = new TextBox { Text = document.Grid.Height.ToString(CultureInfo.InvariantCulture) };
        _perspectiveWidth = new TextBox { Text = document.Grid.Width.ToString(CultureInfo.InvariantCulture) };
        _perspectiveHeight = new TextBox { Text = document.Grid.Height.ToString(CultureInfo.InvariantCulture) };
        _curveStartX.Text = Math.Min(2, document.Grid.Width - 1).ToString(CultureInfo.InvariantCulture);
        _curveStartY.Text = Math.Min(2, document.Grid.Height - 1).ToString(CultureInfo.InvariantCulture);
        _curveControl1X.Text = Math.Min(2, document.Grid.Width - 1).ToString(CultureInfo.InvariantCulture);
        _curveControl1Y.Text = Math.Min(document.Grid.Height - 1, Math.Max(2, document.Grid.Height / 2)).ToString(CultureInfo.InvariantCulture);
        _curveControl2X.Text = Math.Min(document.Grid.Width - 1, Math.Max(2, document.Grid.Width / 2)).ToString(CultureInfo.InvariantCulture);
        _curveControl2Y.Text = _curveControl1Y.Text;
        _curveEndX.Text = Math.Max(0, document.Grid.Width - 1).ToString(CultureInfo.InvariantCulture);
        _curveEndY.Text = _curveStartY.Text;
        _spiralCenterX.Text = ((document.Grid.Width - 1) / 2d).ToString(CultureInfo.InvariantCulture);
        _spiralCenterY.Text = ((document.Grid.Height - 1) / 2d).ToString(CultureInfo.InvariantCulture);
        var spiralSafeRadius = Math.Min(
            Math.Min((document.Grid.Width - 1) / 2d, (document.Grid.Height - 1) / 2d),
            Math.Min((document.Grid.Width - 1) / 2d, (document.Grid.Height - 1) / 2d));
        _spiralEndRadius.Text = Math.Max(0.5, spiralSafeRadius).ToString(CultureInfo.InvariantCulture);
        Title = $"ابزارهای تولید و مسیر ماشین — {document.Name}";
        Width = 900;
        Height = 760;
        MinWidth = 720;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = new SolidColorBrush(Color.FromRgb(7, 20, 38));
        Foreground = Brushes.White;

        RefreshPaletteControls();

        var root = new DockPanel { Margin = new Thickness(14) };
        var intro = new TextBlock
        {
            Text = $"نقشهٔ فعال: {document.Grid.Width:N0} × {document.Grid.Height:N0} گره  •  {document.Palette.Count} رنگ",
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(4, 4, 4, 12),
            FontSize = 14
        };
        DockPanel.SetDock(intro, Dock.Top);
        root.Children.Add(intro);

        var footer = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };
        var returnButton = CreateButton("اعمال تغییرات و بازگشت", (_, _) =>
        {
            DialogResult = UpdatedDocument is not null;
        });
        footer.Children.Add(returnButton);
        var closeButton = CreateButton("بستن بدون اعمال", (_, _) => { DialogResult = false; });
        footer.Children.Add(closeButton);
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);

        var tabs = new TabControl();
        tabs.Items.Add(CreateVectorTab());
        tabs.Items.Add(CreateFloatTab());
        tabs.Items.Add(CreateCreelTab());
        tabs.Items.Add(CreatePileLoopTab());
        tabs.Items.Add(CreateCrossPlantingTab());
        tabs.Items.Add(CreateHarmonyTab());
        tabs.Items.Add(CreateGradientTab());
        tabs.Items.Add(CreateVintageTab());
        tabs.Items.Add(CreateCleanupTab());
        tabs.Items.Add(CreateRegionSelectionTab());
        tabs.Items.Add(CreateCloneStampTab());
        tabs.Items.Add(CreateAirbrushTab());
        tabs.Items.Add(CreateLassoTab());
        tabs.Items.Add(CreateSelectionClipboardTab());
        tabs.Items.Add(CreateCurveDrawingTab());
        tabs.Items.Add(CreateSpiralDrawingTab());
        tabs.Items.Add(CreatePrimitiveDrawingTab());
        tabs.Items.Add(CreateMapColorOperationsTab());
        tabs.Items.Add(CreatePaperRemovalTab());
        tabs.Items.Add(CreatePatternRepeatTab());
        tabs.Items.Add(CreateBorderWizardTab());
        tabs.Items.Add(CreateInteropTab());
        tabs.Items.Add(CreatePerspectiveTab());
        root.Children.Add(tabs);
        Content = root;
    }

    /// <summary>The updated document, when an operation explicitly changed the map or palette.</summary>
    public CarpetDocument? UpdatedDocument { get; private set; }

    private TabItem CreateVectorTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "برداری‌سازی و آماده‌سازی مسیر دستگاه");
        AddNote(panel, "مرز نواحی رنگی را به مسیرهای مستقل تبدیل می‌کند. ابتدا پیش‌نمایش مسیرها ساخته می‌شود؛ نقشهٔ اصلی تغییر نمی‌کند.");
        _vectorColor.MinWidth = 250;
        panel.Children.Add(Field("رنگ برای تبدیل", _vectorColor));
        panel.Children.Add(Field("نوع مسیر", _vectorMode));
        panel.Children.Add(Field("جهت خطوط پرکننده", _vectorDirection));
        panel.Children.Add(Field("حداقل تعداد گره برای هر ناحیه", _minimumComponent));
        panel.Children.Add(Field("زاویهٔ پرکننده (درجه، برای حالت مورب)", _fillAngle));
        panel.Children.Add(Field("سرعت بافت (میلی‌متر بر ثانیه)", _stitchSpeed));
        panel.Children.Add(Field("سرعت حرکت بدون بافت (میلی‌متر بر ثانیه)", _travelSpeed));
        AddHeading(panel, "پروفایل هندسی دستگاه (عمومی؛ نه فرمان اختصاصی کنترلر)");
        panel.Children.Add(Field("عرض محدودهٔ کار (میلی‌متر)", _machineWidth));
        panel.Children.Add(Field("ارتفاع محدودهٔ کار (میلی‌متر)", _machineHeight));
        panel.Children.Add(Field("جابجایی مبدأ X (میلی‌متر)", _machineOriginX));
        panel.Children.Add(Field("جابجایی مبدأ Y (میلی‌متر)", _machineOriginY));
        panel.Children.Add(_reverseMachineX);
        panel.Children.Add(_reverseMachineY);
        var profileActions = new WrapPanel { Margin = new Thickness(0, 4, 0, 8) };
        profileActions.Children.Add(CreateButton("بارگذاری پروفایل دستگاه", LoadMachineProfile_Click));
        profileActions.Children.Add(CreateButton("ذخیرهٔ پروفایل دستگاه", SaveMachineProfile_Click));
        panel.Children.Add(profileActions);
        panel.Children.Add(Field("فاصلهٔ آفست مسیر (گره؛ مثبت = بیرون)", _offsetDistance));
        panel.Children.Add(_pauseForColorChange);
        AddHeading(panel, "ویرایش گره‌ها و اتصال مسیرها");
        panel.Children.Add(Field("مسیر انتخاب‌شده", _editPathIndex));
        panel.Children.Add(Field("شمارهٔ گره (از صفر)", _editPointIndex));
        panel.Children.Add(Field("مختصات جدید X", _editPointX));
        panel.Children.Add(Field("مختصات جدید Y", _editPointY));
        panel.Children.Add(Field("مسیر دوم برای اتصال", _joinPathIndex));
        panel.Children.Add(Field("حداکثر فاصله برای اتصال (گره)", _joinGap));
        panel.Children.Add(Field("تلرانس ساده‌سازی (گره)", _simplifyTolerance));
        AddHeading(panel, "ترسیم دستی چندخطی");
        AddNote(panel, "نقاط را به شکل x,y و با جداکنندهٔ نقطه‌ویرگول وارد کنید؛ مختصات در فضای گره و با مبدأ گوشهٔ بالا-چپ است.");
        panel.Children.Add(Field("نقاط مسیر (x,y; x,y; ...)", _manualPolylinePoints));
        panel.Children.Add(_manualPolylineClosed);

        AddEnumItems(_vectorMode,
        [
            ("خط دور و پرکننده", CarpetVectorizationMode.OutlineAndFill),
            ("فقط خط دور", CarpetVectorizationMode.Outline),
            ("فقط پرکننده", CarpetVectorizationMode.Fill)
        ]);
        AddEnumItems(_vectorDirection,
        [
            ("افقی", CarpetVectorFillDirection.Horizontal),
            ("عمودی", CarpetVectorFillDirection.Vertical),
            ("مورب زیگزاگ", CarpetVectorFillDirection.Angled),
            ("حلقه‌های تو‌در‌تو (مسیرهای جداگانه)", CarpetVectorFillDirection.NestedContours),
            ("مارپیچ کانتوری پیوسته", CarpetVectorFillDirection.ContinuousSpiral)
        ]);

        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        actions.Children.Add(CreateButton("ساخت مسیرها", Vectorize_Click));
        actions.Children.Add(CreateButton("افزودن مسیر چندخطی دستی", AddManualPolyline_Click));
        actions.Children.Add(CreateButton("ترسیم مسیر با ماوس", DrawPolylineWithMouse_Click));
        actions.Children.Add(CreateButton("اندازه‌گیری دقیق مسیرها", MeasureVectorPaths_Click));
        actions.Children.Add(CreateButton("تحلیل گراف مسیرها", AnalyzeVectorGraph_Click));
        actions.Children.Add(CreateButton("بهینه‌سازی ترتیب حرکت", Optimize_Click));
        actions.Children.Add(CreateButton("آفست مسیرهای بسته", OffsetPaths_Click));
        actions.Children.Add(CreateButton("استخراج خط مرکزی", ExtractCenterline_Click));
        actions.Children.Add(CreateButton("افزودن گره", AddVectorNode_Click));
        actions.Children.Add(CreateButton("جابه‌جایی گره", MoveVectorNode_Click));
        actions.Children.Add(CreateButton("حذف گره", DeleteVectorNode_Click));
        actions.Children.Add(CreateButton("وارونه‌کردن مسیر", ReverseVectorPath_Click));
        actions.Children.Add(CreateButton("تقسیم مسیر", SplitVectorPath_Click));
        actions.Children.Add(CreateButton("اتصال دو مسیر", JoinVectorPaths_Click));
        actions.Children.Add(CreateButton("ساده‌سازی مسیر", SimplifyVectorPath_Click));
        actions.Children.Add(CreateButton("چاپ مسیرهای برداری", PrintVector_Click));
        actions.Children.Add(CreateButton("ذخیرهٔ مسیر SVG", ExportSvg_Click));
        actions.Children.Add(CreateButton("ذخیرهٔ مسیر DXF", ExportDxf_Click));
        actions.Children.Add(CreateButton("ذخیرهٔ G-code عمومی", ExportGCode_Click));
        panel.Children.Add(actions);
        panel.Children.Add(ResultCard(_vectorResult, "نتیجهٔ مسیرها"));
        return Tab("RoboTuft / مسیر ماشین", panel);
    }

    private TabItem CreateFloatTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "بررسی و اصلاح Float");
        AddNote(panel, "مسیرهای افقی و عمودی یک‌رنگ را پیدا می‌کند که طول پیوسته‌شان از حد مجاز بیشتر است. اصلاح فقط روی نسخهٔ جدید نقشه اعمال می‌شود.");
        panel.Children.Add(Field("رنگ مورد بررسی", _floatColor));
        panel.Children.Add(Field("جهت بررسی", _floatDirection));
        panel.Children.Add(Field("حداکثر گرهٔ پیوسته", _maximumFloat));
        AddEnumItems(_floatDirection,
        [
            ("افقی و عمودی", CarpetFloatDirections.Both),
            ("فقط افقی", CarpetFloatDirections.Horizontal),
            ("فقط عمودی", CarpetFloatDirections.Vertical)
        ]);
        panel.Children.Add(Field("رنگ جایگزین برای اصلاح", _floatReplacement));
        panel.Children.Add(Field("روش اصلاح Float", _floatRepairStrategy));
        panel.Children.Add(_floatIncludeDiagonals);
        AddEnumItems(_floatRepairStrategy,
        [
            ("رنگ ثابت انتخاب‌شده", CarpetFloatRepairStrategy.ExplicitColor),
            ("رأی اکثریت همسایه‌ها", CarpetFloatRepairStrategy.NeighborMajority),
            ("نزدیک‌ترین رنگ در راستای عمود بر Float", CarpetFloatRepairStrategy.NearestPerpendicularBoundary)
        ]);
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        actions.Children.Add(CreateButton("بررسی افقی و عمودی", AnalyzeFloats_Click));
        actions.Children.Add(CreateButton("اصلاح Floatهای پیدا شده", RepairFloats_Click));
        panel.Children.Add(actions);
        panel.Children.Add(ResultCard(_floatResult, "گزارش Float"));
        return Tab("Float", panel);
    }

    private TabItem CreateCreelTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "نقشهٔ ماسوره و ترتیب رنگ‌ها");
        AddNote(panel, "برای هر رنگ شمارهٔ جایگاه ماسوره را وارد کنید. شماره‌ها باید یکتا باشند؛ رنگ‌هایی که شماره نمی‌گیرند در انتهای پالت باقی می‌مانند. همهٔ اندیس‌های نقشه و سوابق نخ همراه پالت جابه‌جا می‌شوند.");
        var scroll = new ScrollViewer { MaxHeight = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var rows = new StackPanel();
        for (var index = 0; index < _document.Palette.Count; index++)
        {
            var color = _document.Palette[index];
            var input = new TextBox
            {
                Width = 90,
                Margin = new Thickness(8, 2, 2, 2),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            var row = new DockPanel { Margin = new Thickness(2, 3, 2, 3) };
            DockPanel.SetDock(input, Dock.Right);
            row.Children.Add(input);
            row.Children.Add(new TextBlock
            {
                Text = $"رنگ {index}  —  #{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.White
            });
            rows.Children.Add(row);
            _creelRows.Add(new CarpetCreelAssignmentRow(index, input));
        }
        scroll.Content = rows;
        panel.Children.Add(scroll);
        panel.Children.Add(CreateButton("اعمال ترتیب ماسوره‌ها", ApplyCreelMap_Click));
        return Tab("نقشهٔ ماسوره", panel);
    }

    private TabItem CreatePileLoopTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "ترکیب نقش Pile / Loop");
        AddNote(panel, "یک رنگ نقشه را با دو رنگ موجود پالت و الگوی انتخابی ترکیب می‌کند. نتیجه به‌صورت نقشهٔ جدید ساخته می‌شود و نسخهٔ قبلی دست‌نخورده می‌ماند.");
        panel.Children.Add(Field("رنگ مبدأ", _pileSource));
        panel.Children.Add(Field("رنگ زمینه / پس‌زمینه", _pileBackground));
        panel.Children.Add(Field("رنگ پرز / پیش‌زمینه", _pileForeground));
        panel.Children.Add(Field("الگوی ترکیب", _pilePattern));
        panel.Children.Add(Field("مقیاس الگو به تعداد گره", _pileScale));
        panel.Children.Add(_flipAlternateRows);
        AddEnumItems(_pilePattern,
        [
            ("یکی‌درمیان", CarpetPileLoopPattern.AlternatingKnots),
            ("نوارهای افقی", CarpetPileLoopPattern.HorizontalStripes),
            ("نوارهای عمودی", CarpetPileLoopPattern.VerticalStripes),
            ("شطرنجی", CarpetPileLoopPattern.Checkerboard),
            ("مورب", CarpetPileLoopPattern.Diagonal),
            ("فقط رنگ پرز", CarpetPileLoopPattern.SolidForeground)
        ]);
        panel.Children.Add(CreateButton("ساخت نقشهٔ Pile / Loop", ApplyPileLoop_Click));
        panel.Children.Add(ResultCard(_pileResult, "نتیجه"));
        return Tab("Pile / Loop", panel);
    }

    private TabItem CreateCrossPlantingTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "گزارش Cross Planting");
        AddNote(panel, "نقشه را به قاب‌های افقی با ارتفاع مشخص تقسیم می‌کند و تعداد رنگ‌های لازم در هر قاب را با محدودیت دستگاه مقایسه می‌کند.");
        panel.Children.Add(Field("ارتفاع هر قاب (گره)", _plantHeight));
        panel.Children.Add(Field("حداکثر تعداد رنگ مجاز در هر قاب", _maximumFrameColors));
        panel.Children.Add(CreateButton("تهیهٔ گزارش قاب‌ها", AnalyzeCrossPlanting_Click));
        panel.Children.Add(CreateButton("ذخیرهٔ گزارش Cross Planting به CSV", ExportCrossPlantingCsv_Click));
        panel.Children.Add(ResultCard(_crossPlantingResult, "گزارش قاب‌ها"));
        return Tab("Cross Planting", panel);
    }

    private TabItem CreateHarmonyTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "هارمونی رنگ و فرهنگ رنگ");
        AddNote(panel, "هارمونی رنگ از رنگ انتخابی پیشنهاد می‌شود. رنگ‌های ساخته‌شده فقط با فرمان جداگانه به انتهای پالت افزوده می‌شوند و اندیس رنگ‌های قبلی تغییر نمی‌کند.");
        panel.Children.Add(Field("رنگ پایه", _harmonySource));
        panel.Children.Add(Field("نوع هارمونی", _harmonyKind));
        panel.Children.Add(Field("تعداد سایه از هر رنگ", _harmonyShades));
        AddEnumItems(_harmonyKind,
        [
            ("تک‌رنگ", CarpetColorHarmonyKind.Monochromatic),
            ("همسایه", CarpetColorHarmonyKind.Analogous),
            ("مکمل", CarpetColorHarmonyKind.Complementary),
            ("مکمل دوشاخه", CarpetColorHarmonyKind.SplitComplementary),
            ("سه‌گانه", CarpetColorHarmonyKind.Triadic),
            ("چهارگانه", CarpetColorHarmonyKind.Tetradic)
        ]);
        var actions = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        actions.Children.Add(CreateButton("ساخت پیشنهاد رنگ", GenerateHarmony_Click));
        actions.Children.Add(CreateButton("افزودن رنگ‌ها به پالت", AppendHarmony_Click));
        panel.Children.Add(actions);
        panel.Children.Add(ResultCard(_harmonyResult, "پیشنهاد رنگ"));
        return Tab("هارمونی رنگ", panel);
    }

    private TabItem CreateGradientTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "گرادیان چندرنگ");
        AddNote(panel, "رنگ‌های میانی به انتهای پالت افزوده می‌شوند و فقط محدوده‌ای که تعیین می‌کنید تغییر می‌کند. چهار نوع گرادیان افقی، عمودی، مورب و شعاعی پشتیبانی می‌شود.");
        panel.Children.Add(Field("رنگ شروع", _gradientStart));
        panel.Children.Add(Field("رنگ پایان", _gradientEnd));
        panel.Children.Add(Field("جهت گرادیان", _gradientDirection));
        panel.Children.Add(Field("مختصات شروع X", _gradientX));
        panel.Children.Add(Field("مختصات شروع Y", _gradientY));
        panel.Children.Add(Field("عرض محدوده به گره", _gradientWidth));
        panel.Children.Add(Field("ارتفاع محدوده به گره", _gradientHeight));
        panel.Children.Add(Field("تعداد رنگ‌های میانی", _gradientSteps));
        AddNote(panel, "برای گرادیان چندتوقفی، توقف‌ها را به‌شکل موقعیت:شماره‌رنگ وارد کنید؛ نمونه: 0:0; 0.5:2; 1:1. موقعیت‌ها باید از صفر تا یک و صعودی باشند.");
        panel.Children.Add(Field("توقف‌های چندرنگ (موقعیت:اندیس پالت)", _gradientStops));
        AddEnumItems(_gradientDirection,
        [
            ("افقی", CarpetGradientDirection.Horizontal),
            ("عمودی", CarpetGradientDirection.Vertical),
            ("مورب", CarpetGradientDirection.Diagonal),
            ("شعاعی", CarpetGradientDirection.Radial),
            ("کانتور / حلقه‌های هم‌مرکز", CarpetGradientDirection.Contour)
        ]);
        panel.Children.Add(CreateButton("اعمال گرادیان دو‌رنگ", ApplyGradient_Click));
        panel.Children.Add(CreateButton("اعمال گرادیان چندتوقفی", ApplyMultiStopGradient_Click));
        panel.Children.Add(ResultCard(_gradientResult, "نتیجهٔ گرادیان"));
        return Tab("گرادیان رنگ", panel);
    }

    private TabItem CreateVintageTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "افکت وینتیج و کهنه‌کاری");
        AddNote(panel, "رنگ‌های پالت به‌صورت کنترل‌شده به طیف سپیا و کاغذ کهنه نزدیک می‌شوند. اندیس گره‌ها، تعداد رنگ‌ها، نقشهٔ اصلی، ناحیه‌ها و پروفایل نخ حفظ می‌شوند؛ این افکت رنگی است و بافت فیزیکی فرسودگی ایجاد نمی‌کند.");
        panel.Children.Add(Field("شدت سپیا (۰ تا ۱)", _vintageIntensity));
        panel.Children.Add(Field("گرمی رنگ (۱- تا ۱)", _vintageWarmth));
        panel.Children.Add(Field("محو و روشن‌شدن (۰ تا ۰٫۵)", _vintageFade));
        panel.Children.Add(CreateButton("اعمال افکت وینتیج", ApplyVintage_Click));
        panel.Children.Add(ResultCard(_vintageResult, "گزارش افکت وینتیج"));
        return Tab("وینتیج", panel);
    }

    private TabItem CreateCleanupTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "پاک‌سازی نقاط و فیلتر همسایگی");
        AddNote(panel, "حذف لکه‌ها، نقطه‌های منفرد و نویزهای کوچک بر اساس اتصال گره‌ها؛ یا جایگزینی گره‌ای که بیشتر همسایه‌هایش رنگ دیگری دارند. هر عملیات نسخهٔ جدیدی از نقشه ایجاد می‌کند.");
        panel.Children.Add(Field("رنگ هدف برای پاک‌سازی", _cleanupColor));
        panel.Children.Add(Field("حداکثر اندازهٔ لکه به گره", _smallComponentLimit));
        panel.Children.Add(Field("اتصال لکه‌ها", _spotConnectivity));
        AddEnumItems(_spotConnectivity,
        [
            ("چهارجهته", CarpetNeighborConnectivity.FourWay),
            ("هشت‌جهته (اتصال مورب)", CarpetNeighborConnectivity.EightWay)
        ]);
        _spotConnectivity.SelectedIndex = 0;
        panel.Children.Add(CreateButton("حذف لکه‌های کوچک", RemoveSmallSpots_Click));
        panel.Children.Add(Field("نوع همسایگی", _neighborConnectivity));
        AddEnumItems(_neighborConnectivity,
        [
            ("چهارجهته (بالا، پایین، چپ، راست)", CarpetNeighborConnectivity.FourWay),
            ("هشت‌جهته (با قطرها)", CarpetNeighborConnectivity.EightWay)
        ]);
        _neighborConnectivity.SelectedIndex = 1;
        panel.Children.Add(Field("حداقل رأی همسایه‌ها", _neighborVotes));
        panel.Children.Add(CreateButton("اجرای فیلتر همسایگی", ApplyNeighborFilter_Click));
        AddHeading(panel, "فیلتر الگوی همسایگی (Pattern Filter)");
        AddNote(panel, "الگوی ۳×۳ را در سه سطر وارد کنید؛ عددها اندیس رنگ پالت و * خانهٔ آزاد است. فقط رنگ خانهٔ مرکزی با رنگ جایگزین عوض می‌شود. تطبیق از نقشهٔ اولیه انجام می‌شود.");
        panel.Children.Add(Field("الگوی سه‌درسه (نمونه: * 1 * / 1 0 1 / * 1 *)", _patternFilterTemplate));
        panel.Children.Add(Field("رنگ جایگزین مرکز الگو", _patternFilterReplacement));
        panel.Children.Add(_patternFilterPartial);
        panel.Children.Add(CreateButton("اجرای فیلتر الگو", ApplyPatternFilter_Click));
        AddHeading(panel, "پاک‌سازی سراسری ترکیبی");
        AddNote(panel, "مراحل انتخاب‌شده به ترتیب روی خروجی مرحلهٔ قبلی اجرا می‌شوند. تنظیمات هر مرحله از بخش‌های بالای همین زبانه خوانده می‌شود و نقشهٔ اصلی تا ثبت نتیجه تغییر نمی‌کند.");
        panel.Children.Add(_globalCleanupSpots);
        panel.Children.Add(_globalCleanupNeighbors);
        panel.Children.Add(_globalCleanupPattern);
        panel.Children.Add(CreateButton("اجرای پاک‌سازی ترکیبی", ApplyGlobalCleanup_Click));
        AddHeading(panel, "جایگزینی شرطی رنگ بر اساس همسایه‌ها");
        AddNote(panel, "فقط گره‌های رنگ هدف تغییر می‌کنند که دست‌کم به تعداد تعیین‌شده، همسایه‌ای با رنگ شرط داشته باشند. شرط بر اساس نقشهٔ اولیه سنجیده می‌شود.");
        panel.Children.Add(Field("رنگ هدف", _conditionalTarget));
        panel.Children.Add(Field("رنگ جایگزین", _conditionalReplacement));
        panel.Children.Add(Field("رنگ شرط در همسایگی", _conditionalNeighbor));
        panel.Children.Add(Field("حداقل تعداد همسایهٔ هم‌رنگ", _conditionalMinimumNeighbors));
        panel.Children.Add(_conditionalDiagonals);
        panel.Children.Add(CreateButton("اجرای جایگزینی شرطی", ConditionalReplace_Click));
        AddHeading(panel, "تشخیص لبه بر اساس اختلاف رنگ CIE Lab");
        AddNote(panel, "مرز رنگ‌های مجاور را با فاصلهٔ رنگی Delta E شناسایی و به نقشهٔ دودویی اندیس‌دار تبدیل می‌کند.");
        panel.Children.Add(Field("رنگ لبه", _edgeColor));
        panel.Children.Add(Field("رنگ پس‌زمینه", _edgeBackground));
        panel.Children.Add(Field("حداقل اختلاف رنگ Delta E", _edgeThreshold));
        panel.Children.Add(_edgeDiagonals);
        panel.Children.Add(CreateButton("تشخیص لبه‌های طرح", DetectEdges_Click));
        panel.Children.Add(ResultCard(_cleanupResult, "گزارش پاک‌سازی و لبه‌ها"));
        return Tab("پاک‌سازی نقشه", panel);
    }

    private CarpetPatternFilterRule ReadPatternFilterRule()
    {
        var rows = _patternFilterTemplate.Text
            .Split(['\r', '\n', '/', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(row => row.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToArray();
        if (rows.Length == 0 || rows.Any(row => row.Length == 0) ||
            rows.Any(row => row.Length != rows[0].Length))
            throw new FormatException("الگو باید سطرهایی با تعداد خانهٔ یکسان داشته باشد.");
        if ((rows[0].Length & 1) == 0 || (rows.Length & 1) == 0)
            throw new FormatException("تعداد سطر و ستون الگو باید فرد باشد.");
        var pattern = rows.SelectMany(row => row).Select(token =>
            token == "*" ? (int?)null :
            int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new FormatException($"مقدار الگو معتبر نیست: {token}")).ToArray();
        return new CarpetPatternFilterRule(
            rows[0].Length, rows.Length, pattern, SelectedInt(_patternFilterReplacement));
    }

    private void ApplyPatternFilter_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var rule = ReadPatternFilterRule();
            var result = CarpetPatternFilter.Apply(
                _document.Grid, _document.Palette.Count, [rule],
                _patternFilterPartial.IsChecked == true);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text =
                $"تطبیق الگو: {result.RuleMatchCounts[0]:N0} گره؛ تغییر رنگ واقعی: {result.ChangedKnotCount:N0} گره.";
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or InvalidOperationException or OverflowException)
        {
            ShowError("فیلتر الگو ناموفق بود", exception);
        }
    }

    private void ApplyGlobalCleanup_Click(object sender, RoutedEventArgs e)
    {
        if (_globalCleanupSpots.IsChecked != true &&
            _globalCleanupNeighbors.IsChecked != true &&
            _globalCleanupPattern.IsChecked != true)
        {
            _cleanupResult.Text = "حداقل یک مرحلهٔ پاک‌سازی را انتخاب کنید.";
            return;
        }
        try
        {
            if (_globalCleanupSpots.IsChecked == true &&
                !TryReadInt(_smallComponentLimit, "حداکثر اندازهٔ لکه", out _))
                return;
            if (_globalCleanupNeighbors.IsChecked == true &&
                !TryReadInt(_neighborVotes, "حداقل رأی همسایه‌ها", out _))
                return;

            var options = new CarpetGlobalCleanupOptions
            {
                RemoveSmallComponents = _globalCleanupSpots.IsChecked == true,
                MaximumComponentKnots = _globalCleanupSpots.IsChecked == true
                    ? int.Parse(_smallComponentLimit.Text, CultureInfo.InvariantCulture) : 1,
                ComponentPaletteIndex = _globalCleanupSpots.IsChecked == true
                    ? SelectedInt(_cleanupColor) : null,
                ComponentConnectivity = SelectedEnum<CarpetNeighborConnectivity>(_spotConnectivity),
                ApplyNeighborFilter = _globalCleanupNeighbors.IsChecked == true,
                MinimumNeighborVotes = _globalCleanupNeighbors.IsChecked == true
                    ? int.Parse(_neighborVotes.Text, CultureInfo.InvariantCulture) : 5,
                NeighborPaletteIndex = _globalCleanupNeighbors.IsChecked == true
                    ? SelectedInt(_cleanupColor) : null,
                NeighborConnectivity = SelectedEnum<CarpetNeighborConnectivity>(_neighborConnectivity),
                PatternRules = _globalCleanupPattern.IsChecked == true
                    ? [ReadPatternFilterRule()] : null,
                AllowPartialPatternWindows = _patternFilterPartial.IsChecked == true
            };
            var result = CarpetGlobalCleanup.Apply(_document.Grid, _document.Palette.Count, options);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text = string.Join("\n", result.Stages.Select(stage =>
                $"{stage.Stage}: تغییر {stage.ChangedKnotCount:N0} گره، تطبیق/مؤلفه {stage.MatchCount:N0}")) +
                $"\nمجموع تغییرات مرحله‌ای: {result.TotalStageChanges:N0}.";
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or InvalidOperationException or OverflowException)
        {
            ShowError("پاک‌سازی ترکیبی ناموفق بود", exception);
        }
    }

    private void ConditionalReplace_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_conditionalMinimumNeighbors, "حداقل تعداد همسایه", out var minimum))
            return;
        try
        {
            var options = new CarpetConditionalReplaceOptions(
                SelectedInt(_conditionalTarget),
                SelectedInt(_conditionalReplacement),
                SelectedInt(_conditionalNeighbor),
                minimum,
                _conditionalDiagonals.IsChecked == true);
            var result = CarpetConditionalReplacer.Apply(_document.Grid, _document.Palette.Count, options);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text =
                $"گره‌های رنگ هدف بررسی‌شده: {result.MatchingTargetKnotCount:N0}\n" +
                $"گره‌های جایگزین‌شده با شرط همسایگی: {result.ChangedKnotCount:N0}.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جایگزینی شرطی ناموفق بود", exception);
        }
    }

    private TabItem CreateRegionSelectionTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "انتخاب ناحیهٔ پیوسته (Magic Wand)");
        AddNote(panel, "مختصات یک گره را وارد کنید. نرم‌افزار تمام گره‌های هم‌رنگ و متصل به آن را با اتصال چهارجهته یا هشت‌جهته انتخاب می‌کند. سپس می‌توانید فقط همان ناحیه را با رنگی از پالت جایگزین کنید.");
        panel.Children.Add(Field("مختصات X نقطهٔ شروع", _regionSeedX));
        panel.Children.Add(Field("مختصات Y نقطهٔ شروع", _regionSeedY));
        AddEnumItems(_regionConnectivity,
        [
            ("اتصال چهارجهته", CarpetRegionConnectivity.Four),
            ("اتصال هشت‌جهته", CarpetRegionConnectivity.Eight)
        ]);
        panel.Children.Add(Field("نوع اتصال ناحیه", _regionConnectivity));
        panel.Children.Add(CreateButton("انتخاب ناحیه از نقطهٔ شروع", SelectConnectedRegion_Click));
        panel.Children.Add(Field("رنگ جایگزین", _regionReplacement));
        panel.Children.Add(CreateButton("جایگزینی رنگ ناحیهٔ انتخاب‌شده", ReplaceSelectedRegion_Click));
        panel.Children.Add(ResultCard(_regionSelectionResult, "گزارش انتخاب ناحیه"));
        return Tab("انتخاب ناحیه", panel);
    }

    private void SelectConnectedRegion_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_regionSeedX, "مختصات X", out var x) ||
            !TryReadInt(_regionSeedY, "مختصات Y", out var y))
            return;
        try
        {
            _regionSelection = CarpetRegionSelector.Select(_document.Grid, x, y,
                SelectedEnum<CarpetRegionConnectivity>(_regionConnectivity));
            _regionSelectionResult.Text =
                $"انتخاب انجام شد: {_regionSelection.KnotCount:N0} گره از رنگ شمارهٔ {_regionSelection.SourcePaletteIndex}.\n" +
                $"محدوده: X {_regionSelection.MinimumX} تا {_regionSelection.MaximumX}، Y {_regionSelection.MinimumY} تا {_regionSelection.MaximumY}.\n" +
                "نقشه هنوز تغییر نکرده است؛ برای اعمال رنگ جایگزین دکمهٔ بعدی را بزنید.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _regionSelection = null;
        _airbrushColor.SelectedIndex = 0;
        _lassoReplacement.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _lassoSelection = null;
        _mapColorA.SelectedIndex = 0;
        _mapColorB.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
            ShowError("انتخاب ناحیه ناموفق بود", exception);
        }
    }

    private void ReplaceSelectedRegion_Click(object sender, RoutedEventArgs e)
    {
        if (_regionSelection is null)
        {
            _regionSelectionResult.Text = "ابتدا یک ناحیه را از نقطهٔ شروع انتخاب کنید.";
            return;
        }
        try
        {
            var replacement = SelectedInt(_regionReplacement);
            if ((uint)replacement >= (uint)_document.Palette.Count)
                throw new ArgumentOutOfRangeException(nameof(replacement), "رنگ جایگزین در پالت سند وجود ندارد.");
            var grid = CarpetRegionSelector.Replace(_document.Grid, _regionSelection, replacement);
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _regionSelectionResult.Text = $"رنگ {_regionSelection.KnotCount:N0} گرهٔ انتخاب‌شده به رنگ شمارهٔ {replacement} تغییر کرد.";
            _regionSelection = null;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جایگزینی ناحیه ناموفق بود", exception);
        }
    }

    private TabItem CreateCloneStampTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "مُهر کپی (Clone Stamp)");
        AddNote(panel, "مختصات مرکز منبع و مقصد را بر حسب گره وارد کنید. ناحیهٔ دایره‌ای از نقشهٔ اولیه کپی می‌شود؛ لبه‌های خارج از نقشه بریده می‌شوند و رنگ‌های اندیس‌دار دقیقاً حفظ می‌شوند.");
        panel.Children.Add(Field("X مرکز منبع", _cloneSourceX));
        panel.Children.Add(Field("Y مرکز منبع", _cloneSourceY));
        panel.Children.Add(Field("X مرکز مقصد", _cloneTargetX));
        panel.Children.Add(Field("Y مرکز مقصد", _cloneTargetY));
        panel.Children.Add(Field("شعاع قلم (گره)", _cloneRadius));
        panel.Children.Add(CreateButton("اجرای مُهر کپی", ApplyCloneStamp_Click));
        panel.Children.Add(ResultCard(_cloneResult, "گزارش Clone Stamp"));
        return Tab("مُهر کپی", panel);
    }

    private void ApplyCloneStamp_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_cloneSourceX, "X منبع", out var sourceX) ||
            !TryReadInt(_cloneSourceY, "Y منبع", out var sourceY) ||
            !TryReadInt(_cloneTargetX, "X مقصد", out var targetX) ||
            !TryReadInt(_cloneTargetY, "Y مقصد", out var targetY) ||
            !TryReadInt(_cloneRadius, "شعاع قلم", out var radius))
            return;
        try
        {
            var result = CarpetCloneStamp.Apply(_document.Grid,
                new CarpetCloneStampOptions(sourceX, sourceY, targetX, targetY, radius));
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cloneResult.Text =
                $"{result.ChangedKnotCount:N0} گره کپی شد؛ {result.SkippedSourceKnotCount:N0} گره به‌دلیل خروج منبع از محدوده نادیده گرفته شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اجرای مُهر کپی ناموفق بود", exception);
        }
    }

    private TabItem CreateAirbrushTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "قلم‌پاش (Airbrush)");
        AddNote(panel, "رنگ انتخابی به‌صورت نقاط پراکنده و تکرارپذیر در یک ناحیهٔ دایره‌ای پاشیده می‌شود. تراکم ۱ تمام گره‌های داخل دایره و تراکم کمتر، پوشش نقطه‌ای ایجاد می‌کند. مقدار Seed الگوی پاشش را ثابت نگه می‌دارد.");
        panel.Children.Add(Field("رنگ پاشش", _airbrushColor));
        panel.Children.Add(Field("مختصات مرکز X", _airbrushCenterX));
        panel.Children.Add(Field("مختصات مرکز Y", _airbrushCenterY));
        panel.Children.Add(Field("شعاع قلم (گره)", _airbrushRadius));
        panel.Children.Add(Field("تراکم (۰ تا ۱)", _airbrushDensity));
        panel.Children.Add(Field("Seed الگوی پاشش", _airbrushSeed));
        panel.Children.Add(CreateButton("اجرای قلم‌پاش", ApplyAirbrush_Click));
        panel.Children.Add(ResultCard(_airbrushResult, "گزارش Airbrush"));
        return Tab("قلم‌پاش", panel);
    }

    private void ApplyAirbrush_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_airbrushCenterX, "مرکز X", out var x) ||
            !TryReadInt(_airbrushCenterY, "مرکز Y", out var y) ||
            !TryReadInt(_airbrushRadius, "شعاع", out var radius) ||
            !TryReadInt(_airbrushSeed, "Seed", out var seed) ||
            !TryReadFiniteDouble(_airbrushDensity, "تراکم", out var density))
            return;
        try
        {
            var result = CarpetAirbrush.Apply(_document.Grid,
                new CarpetAirbrushOptions(x, y, radius, SelectedInt(_airbrushColor), density, seed),
                _document.Palette.Count);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _airbrushResult.Text =
                $"{result.DepositedKnotCount:N0} گره رنگ دریافت کردند؛ {result.ChangedKnotCount:N0} گره واقعاً تغییر کرد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اجرای قلم‌پاش ناموفق بود", exception);
        }
    }

    private TabItem CreateSelectionClipboardTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "کپی و جای‌گذاری ناحیهٔ انتخاب‌شده");
        AddNote(panel, "محدوده را با دو گوشهٔ مستطیل و مختصات گره وارد کنید. کپی، اندیس‌های رنگ را دقیق نگه می‌دارد. هنگام جای‌گذاری می‌توانید یک رنگ را شفاف کنید یا اجازه دهید بخش خارج از نقشه بریده شود. اگر پالت سند تغییر کند، برای جلوگیری از جابه‌جایی معنای رنگ‌ها باید انتخاب را دوباره کپی کنید.");
        panel.Children.Add(Field("گوشهٔ اول X", _clipboardStartX));
        panel.Children.Add(Field("گوشهٔ اول Y", _clipboardStartY));
        panel.Children.Add(Field("گوشهٔ دوم X", _clipboardEndX));
        panel.Children.Add(Field("گوشهٔ دوم Y", _clipboardEndY));
        panel.Children.Add(CreateButton("کپی محدوده", CopySelectionToClipboard_Click));
        panel.Children.Add(Field("رنگ شفاف (اختیاری)", _clipboardTransparentColor));
        _clipboardRotation.Items.Clear();
        _clipboardRotation.Items.Add(new ComboBoxItem { Content = "بدون چرخش", Tag = 0 });
        _clipboardRotation.Items.Add(new ComboBoxItem { Content = "۹۰ درجه ساعت‌گرد", Tag = 90 });
        _clipboardRotation.Items.Add(new ComboBoxItem { Content = "۱۸۰ درجه", Tag = 180 });
        _clipboardRotation.Items.Add(new ComboBoxItem { Content = "۲۷۰ درجه ساعت‌گرد", Tag = 270 });
        _clipboardRotation.SelectedIndex = 0;
        panel.Children.Add(Field("چرخش نقش کپی‌شده", _clipboardRotation));
        panel.Children.Add(_clipboardMirrorHorizontal);
        panel.Children.Add(_clipboardMirrorVertical);
        panel.Children.Add(Field("مقصد X", _clipboardTargetX));
        panel.Children.Add(Field("مقصد Y", _clipboardTargetY));
        panel.Children.Add(_clipboardClipToBounds);
        panel.Children.Add(CreateButton("جای‌گذاری در نقشه", PasteSelectionFromClipboard_Click));
        panel.Children.Add(ResultCard(_clipboardResult, "گزارش کپی و جای‌گذاری"));
        return Tab("کپی و جای‌گذاری", panel);
    }

    private void CopySelectionToClipboard_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_clipboardStartX, "گوشهٔ اول X", out var x1) ||
            !TryReadInt(_clipboardStartY, "گوشهٔ اول Y", out var y1) ||
            !TryReadInt(_clipboardEndX, "گوشهٔ دوم X", out var x2) ||
            !TryReadInt(_clipboardEndY, "گوشهٔ دوم Y", out var y2))
            return;
        try
        {
            var selection = KnotSelection.FromDrag(_document.Grid, x1, y1, x2, y2);
            _clipboardGrid = CarpetSelectionClipboard.Copy(_document.Grid, selection);
            _clipboardPalette = _document.Palette.ToArray();
            _clipboardResult.Text =
                $"محدودهٔ {selection.Width:N0} × {selection.Height:N0} گره کپی شد؛ {selection.KnotCount:N0} اندیس رنگ حفظ شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _clipboardGrid = null;
            _clipboardPalette = null;
            ShowError("کپی محدوده ناموفق بود", exception);
        }
    }

    private void PasteSelectionFromClipboard_Click(object sender, RoutedEventArgs e)
    {
        if (_clipboardGrid is null || _clipboardPalette is null)
        {
            _clipboardResult.Text = "ابتدا یک محدوده را کپی کنید.";
            return;
        }
        if (!_clipboardPalette.SequenceEqual(_document.Palette.ToArray()))
        {
            _clipboardResult.Text = "پالت سند از زمان کپی تغییر کرده است؛ برای حفظ معنای رنگ‌ها، محدوده را دوباره کپی کنید.";
            return;
        }
        if (!TryReadInt(_clipboardTargetX, "مقصد X", out var x) ||
            !TryReadInt(_clipboardTargetY, "مقصد Y", out var y))
            return;
        try
        {
            var transparentIndex = SelectedInt(_clipboardTransparentColor);
            var transformedPatch = CarpetSelectionClipboard.Transform(_clipboardGrid,
                _clipboardMirrorHorizontal.IsChecked == true,
                _clipboardMirrorVertical.IsChecked == true,
                SelectedInt(_clipboardRotation));
            var options = new CarpetSelectionPasteOptions(x, y,
                _clipboardClipToBounds.IsChecked == true,
                transparentIndex < 0 ? null : transparentIndex);
            var result = CarpetSelectionClipboard.Paste(_document.Grid, transformedPatch,
                _document.Palette.Count, options);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _clipboardResult.Text =
                $"جای‌گذاری انجام شد؛ {result.ChangedKnotCount:N0} گره تغییر کرد، " +
                $"{result.PastedKnotCount:N0} گره کپی شد، {result.TransparentKnotCount:N0} گره شفاف رد شد، " +
                $"{result.ClippedKnotCount:N0} گره خارج از نقشه بریده شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جای‌گذاری ناموفق بود", exception);
        }
    }

    private TabItem CreateCurveDrawingTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "ترسیم منحنی بزیه با تقارن چندمحوره");
        AddNote(panel, "چهار نقطهٔ منحنی مکعبی را بر حسب مختصات گره وارد کنید. منحنی با حفظ اندیس رنگ روی نقشه رسم می‌شود و می‌تواند نسبت به محور عمودی، افقی یا قطرهای نقشه بازتاب داده شود. تقارن قطری فقط برای نقشهٔ مربع فعال است.");
        panel.Children.Add(Field("نقطهٔ شروع X", _curveStartX));
        panel.Children.Add(Field("نقطهٔ شروع Y", _curveStartY));
        panel.Children.Add(Field("کنترل اول X", _curveControl1X));
        panel.Children.Add(Field("کنترل اول Y", _curveControl1Y));
        panel.Children.Add(Field("کنترل دوم X", _curveControl2X));
        panel.Children.Add(Field("کنترل دوم Y", _curveControl2Y));
        panel.Children.Add(Field("نقطهٔ پایان X", _curveEndX));
        panel.Children.Add(Field("نقطهٔ پایان Y", _curveEndY));
        panel.Children.Add(Field("رنگ ترسیم", _curveColor));
        AddEnumItems(_curveSymmetry,
        [
            ("بدون تقارن", CarpetSymmetryAxes.None),
            ("محور عمودی", CarpetSymmetryAxes.Vertical),
            ("محور افقی", CarpetSymmetryAxes.Horizontal),
            ("عمودی و افقی", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal),
            ("قطر اصلی", CarpetSymmetryAxes.MainDiagonal),
            ("قطر فرعی", CarpetSymmetryAxes.AntiDiagonal),
            ("هر دو قطر", CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal),
            ("چهار محور", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal |
                CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)
        ]);
        panel.Children.Add(Field("نوع تقارن", _curveSymmetry));
        panel.Children.Add(CreateButton("رسم منحنی روی نقشه", DrawCurve_Click));
        panel.Children.Add(ResultCard(_curveResult, "گزارش ترسیم منحنی"));
        return Tab("ترسیم منحنی", panel);
    }

    private void DrawCurve_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadFiniteDouble(_curveStartX, "شروع X", out var x0) ||
            !TryReadFiniteDouble(_curveStartY, "شروع Y", out var y0) ||
            !TryReadFiniteDouble(_curveControl1X, "کنترل اول X", out var x1) ||
            !TryReadFiniteDouble(_curveControl1Y, "کنترل اول Y", out var y1) ||
            !TryReadFiniteDouble(_curveControl2X, "کنترل دوم X", out var x2) ||
            !TryReadFiniteDouble(_curveControl2Y, "کنترل دوم Y", out var y2) ||
            !TryReadFiniteDouble(_curveEndX, "پایان X", out var x3) ||
            !TryReadFiniteDouble(_curveEndY, "پایان Y", out var y3))
            return;
        try
        {
            var grid = CarpetCurvePainter.DrawCubicBezier(_document.Grid,
                (x0, y0), (x1, y1), (x2, y2), (x3, y3),
                SelectedInt(_curveColor), _document.Palette.Count,
                SelectedEnum<CarpetSymmetryAxes>(_curveSymmetry));
            var changed = 0;
            for (var y = 0; y < grid.Height; y++)
            for (var x = 0; x < grid.Width; x++)
                if (grid.GetColorIndex(x, y) != _document.Grid.GetColorIndex(x, y))
                    changed++;
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _curveResult.Text = $"منحنی و بازتاب‌های انتخاب‌شده رسم شدند؛ {changed:N0} گره تغییر کرد. نقشهٔ قبلی در سند اصلی دست‌نخورده باقی می‌ماند تا تغییرات اعمال شوند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("ترسیم منحنی ناموفق بود", exception);
        }
    }

    private TabItem CreateSpiralDrawingTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "ترسیم مارپیچ (Spiral)");
        AddNote(panel, "مارپیچ آرشمیدسی را روی نقشهٔ گره‌ای رسم می‌کند. مرکز، تعداد دور، شعاع شروع و پایان و ضخامت قلم قابل تنظیم است؛ تقارن چندمحوره نیز پشتیبانی می‌شود. شعاع نهایی باید در اطراف مرکز داخل نقشه جا شود.");
        panel.Children.Add(Field("مرکز X", _spiralCenterX));
        panel.Children.Add(Field("مرکز Y", _spiralCenterY));
        panel.Children.Add(Field("تعداد دور", _spiralTurns));
        panel.Children.Add(Field("شعاع شروع (گره)", _spiralStartRadius));
        panel.Children.Add(Field("شعاع پایان (گره)", _spiralEndRadius));
        panel.Children.Add(Field("شعاع قلم (گره؛ صفر = یک گره)", _spiralBrushRadius));
        panel.Children.Add(Field("رنگ ترسیم", _spiralColor));
        panel.Children.Add(_spiralClockwise);
        AddEnumItems(_spiralSymmetry,
        [
            ("بدون تقارن", CarpetSymmetryAxes.None),
            ("محور عمودی", CarpetSymmetryAxes.Vertical),
            ("محور افقی", CarpetSymmetryAxes.Horizontal),
            ("عمودی و افقی", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal),
            ("قطر اصلی", CarpetSymmetryAxes.MainDiagonal),
            ("قطر فرعی", CarpetSymmetryAxes.AntiDiagonal),
            ("هر دو قطر", CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal),
            ("چهار محور", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal |
                CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)
        ]);
        panel.Children.Add(Field("نوع تقارن", _spiralSymmetry));
        panel.Children.Add(CreateButton("رسم مارپیچ روی نقشه", DrawSpiral_Click));
        panel.Children.Add(ResultCard(_spiralResult, "گزارش ترسیم مارپیچ"));
        return Tab("ترسیم مارپیچ", panel);
    }

    private void DrawSpiral_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadFiniteDouble(_spiralCenterX, "مرکز X", out var centerX) ||
            !TryReadFiniteDouble(_spiralCenterY, "مرکز Y", out var centerY) ||
            !TryReadFiniteDouble(_spiralTurns, "تعداد دور", out var turns) ||
            !TryReadNonNegativeDouble(_spiralStartRadius, "شعاع شروع", out var startRadius) ||
            !TryReadNonNegativeDouble(_spiralEndRadius, "شعاع پایان", out var endRadius) ||
            !TryReadInt(_spiralBrushRadius, "شعاع قلم", out var brushRadius))
            return;
        try
        {
            var grid = CarpetSpiralPainter.Draw(_document.Grid, centerX, centerY, turns,
                startRadius, endRadius, SelectedInt(_spiralColor), _document.Palette.Count,
                _spiralClockwise.IsChecked == true, brushRadius,
                SelectedEnum<CarpetSymmetryAxes>(_spiralSymmetry));
            var changed = 0;
            for (var y = 0; y < grid.Height; y++)
            for (var x = 0; x < grid.Width; x++)
                if (grid.GetColorIndex(x, y) != _document.Grid.GetColorIndex(x, y))
                    changed++;
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _spiralResult.Text = $"مارپیچ رسم شد؛ {changed:N0} گره تغییر کرد. نسخهٔ قبلی نقشه حفظ شده است.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("ترسیم مارپیچ ناموفق بود", exception);
        }
    }

    private TabItem CreatePrimitiveDrawingTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "ترسیم اشکال هندسی روی نقشه");
        AddNote(panel, "خط مستقیم، مستطیل و بیضی را با مختصات دو گوشه رسم کنید. مستطیل و بیضی می‌توانند توپر یا فقط دورخط باشند. تقارن چندمحوره روی تمام گره‌های شکل اعمال می‌شود؛ تقارن قطری به نقشهٔ مربع نیاز دارد.");
        AddEnumItems(_primitiveShape,
        [
            ("خط مستقیم", CarpetPrimitiveShape.Line),
            ("مستطیل", CarpetPrimitiveShape.Rectangle),
            ("بیضی", CarpetPrimitiveShape.Ellipse)
        ]);
        panel.Children.Add(Field("نوع شکل", _primitiveShape));
        panel.Children.Add(Field("گوشه / نقطهٔ اول X", _primitiveFirstX));
        panel.Children.Add(Field("گوشه / نقطهٔ اول Y", _primitiveFirstY));
        panel.Children.Add(Field("گوشه / نقطهٔ دوم X", _primitiveSecondX));
        panel.Children.Add(Field("گوشه / نقطهٔ دوم Y", _primitiveSecondY));
        panel.Children.Add(_primitiveFilled);
        panel.Children.Add(Field("رنگ ترسیم", _primitiveColor));
        AddEnumItems(_primitiveSymmetry,
        [
            ("بدون تقارن", CarpetSymmetryAxes.None),
            ("محور عمودی", CarpetSymmetryAxes.Vertical),
            ("محور افقی", CarpetSymmetryAxes.Horizontal),
            ("عمودی و افقی", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal),
            ("قطر اصلی", CarpetSymmetryAxes.MainDiagonal),
            ("قطر فرعی", CarpetSymmetryAxes.AntiDiagonal),
            ("هر دو قطر", CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal),
            ("چهار محور", CarpetSymmetryAxes.Vertical | CarpetSymmetryAxes.Horizontal |
                CarpetSymmetryAxes.MainDiagonal | CarpetSymmetryAxes.AntiDiagonal)
        ]);
        panel.Children.Add(Field("نوع تقارن", _primitiveSymmetry));
        panel.Children.Add(CreateButton("رسم شکل روی نقشه", DrawPrimitive_Click));
        panel.Children.Add(ResultCard(_primitiveResult, "گزارش ترسیم شکل"));
        return Tab("اشکال هندسی", panel);
    }

    private void DrawPrimitive_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_primitiveFirstX, "نقطهٔ اول X", out var x1) ||
            !TryReadInt(_primitiveFirstY, "نقطهٔ اول Y", out var y1) ||
            !TryReadInt(_primitiveSecondX, "نقطهٔ دوم X", out var x2) ||
            !TryReadInt(_primitiveSecondY, "نقطهٔ دوم Y", out var y2))
            return;
        try
        {
            var shape = SelectedEnum<CarpetPrimitiveShape>(_primitiveShape);
            var symmetry = SelectedEnum<CarpetSymmetryAxes>(_primitiveSymmetry);
            var color = SelectedInt(_primitiveColor);
            var filled = _primitiveFilled.IsChecked == true;
            var grid = shape switch
            {
                CarpetPrimitiveShape.Line => CarpetPrimitivePainter.DrawLine(
                    _document.Grid, x1, y1, x2, y2, color, _document.Palette.Count, symmetry),
                CarpetPrimitiveShape.Rectangle => CarpetPrimitivePainter.DrawRectangle(
                    _document.Grid, x1, y1, x2, y2, color, _document.Palette.Count, filled, symmetry),
                CarpetPrimitiveShape.Ellipse => CarpetPrimitivePainter.DrawEllipse(
                    _document.Grid, x1, y1, x2, y2, color, _document.Palette.Count, filled, symmetry),
                _ => throw new ArgumentOutOfRangeException(nameof(shape))
            };
            var changed = 0;
            for (var y = 0; y < grid.Height; y++)
            for (var x = 0; x < grid.Width; x++)
                if (grid.GetColorIndex(x, y) != _document.Grid.GetColorIndex(x, y))
                    changed++;
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _primitiveResult.Text = $"شکل رسم شد؛ {changed:N0} گره تغییر کرد. نقشهٔ ورودی در محاسبه دست‌نخورده باقی ماند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("ترسیم شکل ناموفق بود", exception);
        }
    }

    private TabItem CreateLassoTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "انتخاب آزاد چندضلعی (Lasso)");
        AddNote(panel, "رأس‌های چندضلعی را به‌شکل X,Y وارد کنید و با نقطه‌ویرگول از هم جدا کنید؛ مختصات بر حسب گره و از گوشهٔ بالا-چپ با شروع از صفر است. گره‌های داخل و روی مرز انتخاب می‌شوند.");
        panel.Children.Add(Field("رأس‌ها: X,Y; X,Y; ...", _lassoVertices));
        panel.Children.Add(CreateButton("محاسبهٔ ناحیهٔ انتخاب", SelectLasso_Click));
        panel.Children.Add(Field("رنگ جایگزین", _lassoReplacement));
        panel.Children.Add(CreateButton("تغییر رنگ ناحیهٔ انتخاب‌شده", ReplaceLasso_Click));
        panel.Children.Add(ResultCard(_lassoResult, "گزارش Lasso"));
        return Tab("انتخاب آزاد", panel);
    }

    private void SelectLasso_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var points = new List<CarpetSelectionPoint>();
            foreach (var token in _lassoVertices.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pair = token.Split(',', StringSplitOptions.TrimEntries);
                if (pair.Length != 2 ||
                    !double.TryParse(pair[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                    !double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                    throw new ArgumentException($"مختصات «{token}» معتبر نیست؛ قالب صحیح X,Y است.");
                points.Add(new CarpetSelectionPoint(x, y));
            }
            _lassoSelection = CarpetPolygonSelector.Select(_document.Grid, points);
            _lassoResult.Text =
                $"{_lassoSelection.KnotCount:N0} گره انتخاب شد. محدوده: X {_lassoSelection.MinimumX} تا {_lassoSelection.MaximumX} و Y {_lassoSelection.MinimumY} تا {_lassoSelection.MaximumY}.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _lassoSelection = null;
            ShowError("انتخاب آزاد ناموفق بود", exception);
        }
    }

    private void ReplaceLasso_Click(object sender, RoutedEventArgs e)
    {
        if (_lassoSelection is null)
        {
            _lassoResult.Text = "ابتدا ناحیهٔ چندضلعی را محاسبه کنید.";
            return;
        }
        try
        {
            var paletteIndex = SelectedInt(_lassoReplacement);
            if ((uint)paletteIndex >= (uint)_document.Palette.Count)
                throw new ArgumentOutOfRangeException(nameof(paletteIndex));
            var grid = CarpetPolygonSelector.Replace(_document.Grid, _lassoSelection, paletteIndex);
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _lassoResult.Text = $"رنگ {_lassoSelection.KnotCount:N0} گره تغییر کرد.";
            _lassoSelection = null;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جایگزینی ناحیه ناموفق بود", exception);
        }
    }

    private TabItem CreateMapColorOperationsTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "جست‌وجو، جایگزینی و جابه‌جایی رنگ‌ها");
        AddNote(panel, "این عملیات روی اندیس‌های گره‌های نقشه انجام می‌شود و تعریف پالت و مشخصات نخ را دست‌کاری نمی‌کند. جایگزینی، تعداد موارد پیدا شده و تعداد گره‌های تغییرکرده را گزارش می‌دهد.");
        panel.Children.Add(Field("رنگ اول / رنگ مورد جست‌وجو", _mapColorA));
        panel.Children.Add(Field("رنگ دوم / رنگ جایگزین", _mapColorB));
        panel.Children.Add(CreateButton("یافتن و جایگزینی همهٔ موارد", ReplaceMapColor_Click));
        panel.Children.Add(CreateButton("جابه‌جایی دو رنگ در نقشه", SwapMapColors_Click));
        panel.Children.Add(CreateButton("میانگین دو رنگ و افزودن به پالت", AverageMapColors_Click));
        AddHeading(panel, "جابجایی چرخه‌ای بازهٔ اندیس‌ها");
        panel.Children.Add(Field("اندیس شروع", _shiftFirst));
        panel.Children.Add(Field("اندیس پایان", _shiftLast));
        panel.Children.Add(Field("میزان جابه‌جایی (منفی یا مثبت)", _shiftOffset));
        panel.Children.Add(CreateButton("جابجایی بازهٔ رنگ", ShiftMapColors_Click));
        AddHeading(panel, "مدیریت و مرتب‌سازی پالت");
        AddNote(panel, "مرتب‌سازی، اندیس رنگ‌ها را در تمام گره‌های نقشه و سوابق پروفایل نخ/گردش انبار بازنگاشت می‌کند؛ ظاهر نقشه تغییر نمی‌کند. حذف رنگ فقط وقتی مجاز است که هیچ گره و سابقهٔ انباری به آن وابسته نباشد.");
        AddEnumItems(_paletteSortMode,
        [
            ("ترتیب RGB", CarpetPaletteSortMode.RedGreenBlue),
            ("روشنایی ادراکی", CarpetPaletteSortMode.PerceptualBrightness),
            ("فام رنگ (Hue)", CarpetPaletteSortMode.Hue)
        ]);
        panel.Children.Add(Field("روش مرتب‌سازی پالت", _paletteSortMode));
        panel.Children.Add(CreateButton("مرتب‌سازی پالت و حفظ ارتباط‌ها", SortPalette_Click));
        panel.Children.Add(CreateButton("گزارش مصرف دقیق رنگ‌ها", PaletteUsageReport_Click));
        panel.Children.Add(CreateButton("حذف رنگ استفاده‌نشدهٔ انتخاب‌شده", RemoveUnusedPaletteColor_Click));
        panel.Children.Add(ResultCard(_paletteManagementResult, "گزارش مدیریت پالت"));
        panel.Children.Add(ResultCard(_mapColorOpsResult, "گزارش عملیات رنگ"));
        return Tab("عملیات رنگ", panel);
    }

    private void ApplyMapColorResult(CarpetMapColorOperationResult result, string description)
    {
        _document = RebuildDocument(result.Grid, _document.Palette);
        UpdatedDocument = _document;
        _mapColorOpsResult.Text =
            $"{description}\nموارد پیدا شده: {result.MatchingKnotCount:N0} گره؛ گره‌های تغییرکرده: {result.ChangedKnotCount:N0}.";
    }

    private void ReplaceMapColor_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = CarpetMapColorOperations.ReplaceIndex(_document.Grid,
                SelectedInt(_mapColorA), SelectedInt(_mapColorB), _document.Palette.Count);
            ApplyMapColorResult(result, "جست‌وجو و جایگزینی انجام شد.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جایگزینی رنگ ناموفق بود", exception);
        }
    }

    private void SwapMapColors_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = CarpetMapColorOperations.SwapIndexes(_document.Grid,
                SelectedInt(_mapColorA), SelectedInt(_mapColorB), _document.Palette.Count);
            ApplyMapColorResult(result, "جابه‌جایی دو رنگ انجام شد.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جابه‌جایی رنگ ناموفق بود", exception);
        }
    }

    private void AverageMapColors_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var first = _document.Palette[SelectedInt(_mapColorA)];
            var second = _document.Palette[SelectedInt(_mapColorB)];
            var average = CarpetPaletteColorMath.Average([first, second]);
            var previousPaletteCount = _document.Palette.Count;
            var result = CarpetPaletteEditor.AddColor(_document, average);
            _document = result.Document;
            var wasAdded = _document.Palette.Count > previousPaletteCount;
            if (wasAdded)
                UpdatedDocument = _document;
            RefreshPaletteControls();
            _mapColorA.SelectedIndex = Math.Min(result.Index, _mapColorA.Items.Count - 1);
            _mapColorB.SelectedIndex = Math.Min(result.Index, _mapColorB.Items.Count - 1);
            _mapColorOpsResult.Text =
                $"میانگین خطی دو رنگ محاسبه شد: #{average.Red:X2}{average.Green:X2}{average.Blue:X2}.\n" +
                $"رنگ در اندیس {result.Index} {(wasAdded ? "افزوده شد" : "از قبل در پالت وجود داشت")}.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("میانگین‌گیری رنگ ناموفق بود", exception);
        }
    }

    private void ShiftMapColors_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_shiftFirst, "اندیس شروع", out var first) ||
            !TryReadInt(_shiftLast, "اندیس پایان", out var last) ||
            !TryReadInt(_shiftOffset, "میزان جابه‌جایی", out var offset))
            return;
        try
        {
            var result = CarpetMapColorOperations.ShiftRange(_document.Grid,
                first, last, offset, _document.Palette.Count);
            ApplyMapColorResult(result, "جابجایی چرخه‌ای بازهٔ اندیس‌ها انجام شد.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("جابجایی بازهٔ رنگ ناموفق بود", exception);
        }
    }

    private void PaletteUsageReport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var analysis = CarpetAnalyzer.Analyze(_document);
            var usageByIndex = analysis.Colors.ToDictionary(item => item.PaletteIndex);
            var lines = new List<string>
            {
                $"کل گره‌ها: {analysis.TotalKnots:N0} | رنگ‌های مصرف‌شده: {analysis.UsedColorCount:N0} از {_document.Palette.Count:N0}",
                "اندیس | رنگ | تعداد گره | درصد مصرف"
            };
            for (var index = 0; index < _document.Palette.Count; index++)
            {
                var color = _document.Palette[index];
                if (usageByIndex.TryGetValue(index, out var usage))
                    lines.Add($"{index} | #{color.Red:X2}{color.Green:X2}{color.Blue:X2} | {usage.KnotCount:N0} | {usage.Percentage:0.##}%");
                else
                    lines.Add($"{index} | #{color.Red:X2}{color.Green:X2}{color.Blue:X2} | 0 | 0% (استفاده‌نشده)");
            }
            _paletteManagementResult.Text = string.Join("\\n", lines);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("گزارش مصرف رنگ ناموفق بود", exception);
        }
    }

    private void SortPalette_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var before = _document.Palette.ToArray();
            var sorted = CarpetPaletteEditor.Sort(_document, SelectedEnum<CarpetPaletteSortMode>(_paletteSortMode));
            var changedOrder = !before.SequenceEqual(sorted.Palette.ToArray());
            _document = sorted;
            UpdatedDocument = _document;
            RefreshPaletteControls();
            _paletteManagementResult.Text = changedOrder
                ? $"پالت با روش «{((ComboBoxItem)_paletteSortMode.SelectedItem).Content}» مرتب شد. {sorted.Palette.Count:N0} رنگ بازچینی و اندیس تمام گره‌ها و سوابق نخ/انبار بازنگاشت شدند؛ ظاهر نقشه ثابت ماند."
                : "ترتیب پالت از قبل با روش انتخاب‌شده هماهنگ بود؛ تغییری لازم نبود.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("مرتب‌سازی پالت ناموفق بود", exception);
        }
    }

    private void RemoveUnusedPaletteColor_Click(object sender, RoutedEventArgs e)
    {
        var index = SelectedInt(_mapColorA);
        try
        {
            var color = _document.Palette[index];
            var usage = 0;
            for (var y = 0; y < _document.Grid.Height; y++)
            for (var x = 0; x < _document.Grid.Width; x++)
                if (_document.Grid.GetColorIndex(x, y) == index)
                    usage++;

            var result = CarpetPaletteEditor.RemoveUnusedColor(_document, index);
            _document = result;
            UpdatedDocument = _document;
            RefreshPaletteControls();
            _paletteManagementResult.Text =
                $"رنگ اندیس {index} با مقدار #{color.Red:X2}{color.Green:X2}{color.Blue:X2} حذف شد. " +
                $"تعداد گره‌های مصرف‌کننده: {usage}؛ پالت اکنون {_document.Palette.Count} رنگ دارد. " +
                "اندیس‌های بالاتر و پروفایل‌های نخ بازشماری شدند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _paletteManagementResult.Text = exception.Message;
            ShowError("حذف رنگ پالت انجام نشد", exception);
        }
    }

    private TabItem CreatePaperRemovalTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "حذف کاغذ شطرنجی و خطوط اسکن");
        AddNote(panel, "رنگ کاغذ را مشخص کنید. فقط سطرها و ستون‌هایی که نسبت پوشش آن‌ها از آستانه بالاتر باشد به‌عنوان خط راهنما شناسایی می‌شوند؛ جایگزینی هر نقطه از نزدیک‌ترین حلقهٔ همسایه‌های غیرکاغذی رأی‌گیری می‌شود.");
        panel.Children.Add(Field("رنگ کاغذ/خط راهنما", _paperColor));
        panel.Children.Add(Field("حداقل نسبت پوشش خط (۰ تا ۱)", _paperCoverage));
        panel.Children.Add(Field("حداکثر شعاع جست‌وجوی رنگ جایگزین", _paperSearchRadius));
        panel.Children.Add(Field("جهت بررسی خطوط", _paperDirection));
        AddEnumItems(_paperDirection,
        [
            ("افقی و عمودی", CarpetPaperGridDirections.Both),
            ("فقط افقی", CarpetPaperGridDirections.Horizontal),
            ("فقط عمودی", CarpetPaperGridDirections.Vertical)
        ]);
        panel.Children.Add(CreateButton("تشخیص خودکار رنگ کاغذ", DetectPaperColor_Click));
        panel.Children.Add(CreateButton("شناسایی و حذف خطوط کاغذ", RemovePaperGrid_Click));
        panel.Children.Add(ResultCard(_paperRemovalResult, "گزارش حذف خطوط"));
        return Tab("حذف کاغذ شطرنجی", panel);
    }

    private TabItem CreatePatternRepeatTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "کتابخانهٔ نقش — تکرار و چیدمان کاشی‌وار");
        AddNote(panel, "نقشهٔ فعلی را می‌توانید با نام دلخواه به فایل مستقل نقش ذخیره کنید و بعداً دوباره بارگذاری کنید. هنگام بارگذاری، رنگ‌های نقش به پالت سند افزوده می‌شوند و اندیس‌های رنگی نقش حفظ می‌شوند.");
        panel.Children.Add(Field("نام نقش برای ذخیره", _motifName));
        panel.Children.Add(CreateButton("ذخیرهٔ نقش فعلی در کتابخانه", SaveMotif_Click));
        panel.Children.Add(CreateButton("بارگذاری نقش از کتابخانه", LoadMotif_Click));
        AddNote(panel, "برای واردکردن نمونه‌های تصویری کتابخانه‌های Booria، فایل PNG، BMP، JPEG یا TIFF را انتخاب کنید. تصویر با تطبیق ادراکی CIE Lab و اختیاری‌سازی خطای Floyd–Steinberg به پالت فعال تبدیل می‌شود؛ نقشهٔ اصلی تغییر نمی‌کند.");
        panel.Children.Add(CreateButton("واردکردن نقش از تصویر", ImportRasterMotif_Click));
        panel.Children.Add(CreateButton("استفاده از نقشهٔ فعال به‌عنوان نقش", UseActiveMapAsMotif_Click));
        panel.Children.Add(ResultCard(_motifLibraryResult, "وضعیت کتابخانهٔ نقش"));
        AddHeading(panel, "فهرست محلی و جست‌وجوی نقش‌ها");
        AddNote(panel, "یک فایل نقش را از پوشهٔ موردنظر انتخاب کنید تا پوشه شناسایی شود. سپس فهرست فایل‌های pcmotif.json همان پوشه را جست‌وجو و از داخل همین پنجره بارگذاری کنید.");
        panel.Children.Add(Field("مسیر پوشهٔ نقش‌ها", _motifCatalogDirectory));
        panel.Children.Add(CreateButton("انتخاب پوشه با انتخاب یک فایل نقش", BrowseMotifCatalogFolder_Click));
        panel.Children.Add(Field("جست‌وجو در نام نقش", _motifCatalogSearch));
        panel.Children.Add(CreateButton("به‌روزرسانی فهرست", ScanMotifCatalog_Click));
        panel.Children.Add(_motifCatalogList);
        panel.Children.Add(CreateButton("بارگذاری نقش انتخاب‌شده", LoadCatalogMotif_Click));
        panel.Children.Add(ResultCard(_motifCatalogResult, "نتیجهٔ فهرست نقش‌ها"));
        AddHeading(panel, "تنظیمات تکرار نقش");
        AddNote(panel, "اگر یک فایل نقش بارگذاری کرده باشید، همان نقش منبع تکرار خواهد بود؛ در غیر این صورت از نقشهٔ فعال استفاده می‌شود.");
        panel.Children.Add(Field("تعداد تکرار افقی (۱ تا ۶۴)", _repeatColumns));
        panel.Children.Add(Field("تعداد تکرار عمودی (۱ تا ۶۴)", _repeatRows));
        panel.Children.Add(Field("فاصلهٔ افقی بین نقش‌ها (گره)", _repeatGapX));
        panel.Children.Add(Field("فاصلهٔ عمودی بین نقش‌ها (گره)", _repeatGapY));
        panel.Children.Add(Field("رنگ فاصله‌ها", _repeatGapColor));
        panel.Children.Add(_repeatMirrorColumns);
        panel.Children.Add(_repeatMirrorRows);
        panel.Children.Add(_repeatStaggerRows);
        panel.Children.Add(CreateButton("ساخت نقشهٔ تکرارشونده", RepeatPattern_Click));
        panel.Children.Add(ResultCard(_patternRepeatResult, "گزارش تکرار نقش"));
        return Tab("تکرار نقش", panel);
    }

    private void SaveMotif_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Persian Carpet motif (*.pcmotif.json)|*.pcmotif.json|JSON (*.json)|*.json",
                FileName = "motif.pcmotif.json",
                AddExtension = true,
                DefaultExt = ".pcmotif.json"
            };
            if (dialog.ShowDialog(this) != true) return;
            var sourceGrid = _savedMotifGrid ?? _document.Grid;
            var json = CarpetMotifLibraryFile.Serialize(_motifName.Text, sourceGrid, _document.Palette);
            File.WriteAllText(dialog.FileName, json, new System.Text.UTF8Encoding(false));
            _savedMotifGrid = sourceGrid;
            _savedMotifName = _motifName.Text.Trim();
            _motifLibraryResult.Text = $"نقش «{_motifName.Text.Trim()}» با ابعاد {sourceGrid.Width:N0} × {sourceGrid.Height:N0} و {_document.Palette.Count} رنگ ذخیره شد.\n{dialog.FileName}";
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or OverflowException)
        {
            _motifLibraryResult.Text = exception.Message;
            ShowError("ذخیرهٔ نقش ناموفق بود", exception);
        }
    }

    private void LoadMotif_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Persian Carpet motif (*.pcmotif.json;*.json)|*.pcmotif.json;*.json|All files (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) != true) return;
            ApplyMotifEntry(CarpetMotifLibraryFile.Parse(File.ReadAllText(dialog.FileName)));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            _motifLibraryResult.Text = exception.Message;
            ShowError("بارگذاری نقش ناموفق بود", exception);
        }
    }

    private void ImportRasterMotif_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب تصویر نقش برای تبدیل به نقشهٔ گره‌ای",
            Filter = "Raster images|*.png;*.bmp;*.jpg;*.jpeg;*.tif;*.tiff|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            BitmapImage bitmap;
            using (var stream = File.OpenRead(dialog.FileName))
            {
                bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = stream;
                bitmap.EndInit();
                bitmap.Freeze();
            }

            var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
            var width = converted.PixelWidth;
            var height = converted.PixelHeight;
            if (width <= 0 || height <= 0 || width > 4096 || height > 4096 ||
                (long)width * height > CarpetMotifLibraryFile.MaximumMotifKnots)
                throw new ArgumentOutOfRangeException(nameof(dialog.FileName),
                    "ابعاد تصویر از حد مجاز واردسازی نقش (حداکثر ۴۰۹۶ در هر ضلع و ۴ میلیون گره) بیشتر است.");
            var stride = checked(width * 4);
            var bgra = new byte[checked(stride * height)];
            converted.CopyPixels(bgra, stride, 0);
            var rgba = new byte[bgra.Length];
            for (var index = 0; index < bgra.Length; index += 4)
            {
                rgba[index] = bgra[index + 2];
                rgba[index + 1] = bgra[index + 1];
                rgba[index + 2] = bgra[index];
                rgba[index + 3] = bgra[index + 3];
            }

            var imported = CarpetRasterMotifImporter.ImportRgba(
                width, height, rgba, _document.Palette,
                new CarpetRasterMotifImportOptions { UseFloydSteinbergDithering = true });
            _savedMotifGrid = imported.Grid;
            _savedMotifName = Path.GetFileNameWithoutExtension(dialog.FileName);
            _motifName.Text = _savedMotifName;
            _motifLibraryResult.Text =
                $"تصویر «{_savedMotifName}» به نقش اندیس‌دار تبدیل شد: {width:N0} × {height:N0} گره. " +
                $"میانگین اختلاف رنگ Delta E: {imported.MeanDeltaE76:0.##}؛ " +
                $"بیشینه: {imported.MaximumDeltaE76:0.##}؛ " +
                $"پیکسل شفاف: {imported.TransparentPixelCount:N0}. " +
                "نقشهٔ اصلی دست‌نخورده ماند و تصویر به‌عنوان منبع تکرار نقش انتخاب شد.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or
                                           ArgumentException or InvalidOperationException or
                                           NotSupportedException or OverflowException or FormatException)
        {
            _motifLibraryResult.Text = exception.Message;
            ShowError("واردکردن تصویر نقش ناموفق بود", exception);
        }
    }

    private void ApplyMotifEntry(CarpetMotifLibraryEntry entry)
    {
        var mergedColors = _document.Palette.ToArray().ToList();
        var colorMap = new int[entry.Palette.Count];
        for (var index = 0; index < entry.Palette.Count; index++)
        {
            var color = entry.Palette[index];
            var mapped = mergedColors.IndexOf(color);
            if (mapped < 0)
            {
                if (mergedColors.Count >= CarpetPalette.MaximumWeavingColorCount)
                    throw new InvalidOperationException("برای افزودن رنگ‌های نقش، ظرفیت ۲۵۶ رنگ پالت سند کافی نیست.");
                mapped = mergedColors.Count;
                mergedColors.Add(color);
            }
            colorMap[index] = mapped;
        }

        var mappedGrid = new KnotGrid(entry.Grid.Width, entry.Grid.Height);
        for (var y = 0; y < entry.Grid.Height; y++)
        for (var x = 0; x < entry.Grid.Width; x++)
            mappedGrid.SetColorIndex(x, y, colorMap[entry.Grid.GetColorIndex(x, y)]);

        var mergedPalette = new CarpetPalette(mergedColors);
        if (mergedPalette.Count != _document.Palette.Count)
        {
            _document = RebuildDocument(_document.Grid, mergedPalette);
            UpdatedDocument = _document;
            RefreshPaletteControls();
        }

        _savedMotifGrid = mappedGrid;
        _savedMotifName = entry.Name;
        _motifName.Text = entry.Name;
        _motifLibraryResult.Text = $"نقش «{entry.Name}» بارگذاری شد: {mappedGrid.Width:N0} × {mappedGrid.Height:N0} گره. {entry.Palette.Count} رنگ ذخیره‌شده با پالت سند تطبیق یافت؛ رنگ‌های جدید به انتهای پالت افزوده شدند.";
    }

    private void BrowseMotifCatalogFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Persian Carpet motif (*.pcmotif.json)|*.pcmotif.json",
            Title = "یک فایل نقش از پوشهٔ کتابخانه انتخاب کنید"
        };
        if (dialog.ShowDialog(this) != true) return;
        _motifCatalogDirectory.Text = Path.GetDirectoryName(dialog.FileName) ?? "";
        ScanMotifCatalog_Click(sender, e);
    }

    private void ScanMotifCatalog_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var result = CarpetMotifCatalog.Scan(_motifCatalogDirectory.Text, _motifCatalogSearch.Text);
            _motifCatalogList.Items.Clear();
            foreach (var item in result.Items)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(3) };
                try
                {
                    var entry = CarpetMotifCatalog.Load(item);
                    row.Children.Add(new Image
                    {
                        Source = CreateMotifThumbnail(entry),
                        Width = 112,
                        Height = 72,
                        Stretch = Stretch.Uniform,
                        Margin = new Thickness(0, 0, 10, 0)
                    });
                }
                catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException)
                {
                    row.Children.Add(new TextBlock
                    {
                        Text = "پیش‌نمایش در دسترس نیست",
                        Width = 112,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 10, 0)
                    });
                }
                row.Children.Add(new TextBlock
                {
                    Text = $"{item.Name} — {item.Width:N0} × {item.Height:N0} — {item.PaletteColorCount} رنگ",
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                });
                _motifCatalogList.Items.Add(new ListBoxItem { Content = row, Tag = item });
            }
            _motifCatalogResult.Text =
                $"{result.Items.Count:N0} نقش پیدا شد؛ {result.Issues.Count:N0} فایل نامعتبر یا غیرقابل‌خواندن." +
                (result.Issues.Count > 0 ? "\\n" + string.Join("\\n", result.Issues.Take(5).Select(issue => Path.GetFileName(issue.FilePath) + ": " + issue.Message)) : "");
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            _motifCatalogResult.Text = exception.Message;
            ShowError("فهرست‌کردن نقش‌ها ناموفق بود", exception);
        }
    }

    private void LoadCatalogMotif_Click(object sender, RoutedEventArgs e)
    {
        if (_motifCatalogList.SelectedItem is not ListBoxItem { Tag: CarpetMotifCatalogItem item })
        {
            _motifCatalogResult.Text = "ابتدا یک نقش از فهرست انتخاب کنید.";
            return;
        }
        try
        {
            ApplyMotifEntry(CarpetMotifCatalog.Load(item));
            _motifCatalogResult.Text = $"نقش «{item.Name}» از فهرست محلی بارگذاری شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        {
            _motifCatalogResult.Text = exception.Message;
            ShowError("بارگذاری نقش از فهرست ناموفق بود", exception);
        }
    }

    private static BitmapSource CreateMotifThumbnail(CarpetMotifLibraryEntry entry)
    {
        const int maximumWidth = 112;
        const int maximumHeight = 72;
        var scale = Math.Min((double)maximumWidth / entry.Grid.Width,
            (double)maximumHeight / entry.Grid.Height);
        var width = Math.Max(1, (int)Math.Round(entry.Grid.Width * scale));
        var height = Math.Max(1, (int)Math.Round(entry.Grid.Height * scale));
        var pixels = new byte[checked(width * height * 4)];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var sourceX = Math.Min(entry.Grid.Width - 1, (int)((long)x * entry.Grid.Width / width));
            var sourceY = Math.Min(entry.Grid.Height - 1, (int)((long)y * entry.Grid.Height / height));
            var color = entry.Palette[entry.Grid.GetColorIndex(sourceX, sourceY)];
            var offset = (y * width + x) * 4;
            pixels[offset] = color.Blue;
            pixels[offset + 1] = color.Green;
            pixels[offset + 2] = color.Red;
            pixels[offset + 3] = color.Alpha;
        }

        var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
        bitmap.Freeze();
        return bitmap;
    }

    private void UseActiveMapAsMotif_Click(object sender, RoutedEventArgs e)
    {
        _savedMotifGrid = null;
        _savedMotifName = null;
        _motifLibraryResult.Text = "نقشهٔ فعال سند، منبع تکرار نقش خواهد بود.";
    }

    private void RepeatPattern_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryReadInt(_repeatColumns, "تعداد تکرار افقی", out var columns) ||
                !TryReadInt(_repeatRows, "تعداد تکرار عمودی", out var rows) ||
                !TryReadInt(_repeatGapX, "فاصلهٔ افقی", out var gapX) ||
                !TryReadInt(_repeatGapY, "فاصلهٔ عمودی", out var gapY))
                return;
            var options = new CarpetPatternRepeatOptions(columns, rows, gapX, gapY,
                _repeatMirrorColumns.IsChecked == true,
                _repeatMirrorRows.IsChecked == true,
                _repeatStaggerRows.IsChecked == true,
                SelectedInt(_repeatGapColor));
            var sourceGrid = _savedMotifGrid ?? _document.Grid;
            var grid = CarpetPatternRepeater.Repeat(sourceGrid, _document.Palette.Count, options);
            _document = new CarpetDocument(_document.Name, grid, _document.Palette, _document.Density,
                yarnProfiles: _document.YarnProfiles, yarnStockMovements: _document.YarnStockMovements);
            UpdatedDocument = _document;
            _patternRepeatResult.Text = $"نقشهٔ جدید ساخته شد: {grid.Width:N0} × {grid.Height:N0} گره. تعداد قطعات: {columns * rows:N0}. منبع: {_savedMotifName ?? "نقشهٔ فعال"}. اندیس رنگ‌ها و مشخصات نخ حفظ شدند؛ نواحی معنایی نقشهٔ قبلی به طرح جدید منتقل نشدند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _patternRepeatResult.Text = exception.Message;
            ShowError("تکرار نقش ناموفق بود", exception);
        }
    }

    private TabItem CreateBorderWizardTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "Border Wizard — ساخت حاشیهٔ چندلایه");
        AddNote(panel, "سه نوار متوالی از لبه به داخل نقشه ساخته می‌شود. ضخامت هر لایه بر حسب گره است. می‌توانید یک، دو یا سه لایه را فعال کنید؛ نقشهٔ قبلی تا زمان اعمال این عملیات حفظ می‌شود.");
        AddEnumItems(_borderShape,
        [
            ("مستطیل", CarpetBorderShape.Rectangle),
            ("بیضی", CarpetBorderShape.Oval),
            ("بیضی کشیده", CarpetBorderShape.Ellipse),
            ("دایره", CarpetBorderShape.Circle),
            ("هشت‌ضلعی", CarpetBorderShape.Octagon)
        ]);
        panel.Children.Add(Field("شکل قاب", _borderShape));
        AddNote(panel, "برای شکل‌های هندسی، هر چهار ضلع باید انتخاب شده باشند؛ گزینهٔ شکل مستطیل همچنان انتخاب ضلع‌های مستقل را پشتیبانی می‌کند.");
        AddEnumItems(_borderSides,
        [
            ("چهار طرف", CarpetBorderSides.All),
            ("بالا و پایین", CarpetBorderSides.Top | CarpetBorderSides.Bottom),
            ("چپ و راست", CarpetBorderSides.Left | CarpetBorderSides.Right),
            ("فقط بالا", CarpetBorderSides.Top),
            ("فقط پایین", CarpetBorderSides.Bottom),
            ("فقط چپ", CarpetBorderSides.Left),
            ("فقط راست", CarpetBorderSides.Right)
        ]);
        panel.Children.Add(Field("طرف‌های حاشیه", _borderSides));
        AddNote(panel, "با فعال‌بودن حفظ گوشه‌ها، ناحیهٔ گوشه‌های اصلی حتی هنگام ساخت قاب چهارطرفه دست‌نخورده می‌ماند؛ برای رنگ‌آمیزی کامل گوشه‌ها این گزینه را خاموش کنید. این گزینه فقط برای قاب مستطیلی است.");
        AddHeading(panel, "لایهٔ بیرونی");
        panel.Children.Add(Field("رنگ لایهٔ اول", _borderColor1));
        panel.Children.Add(Field("ضخامت لایهٔ اول (گره)", _borderWidth1));
        AddHeading(panel, "لایهٔ میانی (ضخامت صفر = غیرفعال)");
        panel.Children.Add(Field("رنگ لایهٔ دوم", _borderColor2));
        panel.Children.Add(Field("ضخامت لایهٔ دوم (گره)", _borderWidth2));
        AddHeading(panel, "لایهٔ داخلی (ضخامت صفر = غیرفعال)");
        panel.Children.Add(Field("رنگ لایهٔ سوم", _borderColor3));
        panel.Children.Add(Field("ضخامت لایهٔ سوم (گره)", _borderWidth3));
        panel.Children.Add(_preserveBorderCorners);
        panel.Children.Add(CreateButton("ساخت و اعمال حاشیه", ApplyBorderWizard_Click));
        panel.Children.Add(ResultCard(_borderWizardResult, "گزارش Border Wizard"));

        AddHeading(panel, "چیدمان نقش ذخیره‌شده روی حاشیه");
        AddNote(panel, "ابتدا در زبانهٔ تکرار نقش، یک فایل نقش را بارگذاری کنید. نقش بدون تغییر اندازه در امتداد ضلع انتخابی تکرار می‌شود؛ عرض نقش، ضخامت حاشیهٔ بالا/پایین و ارتفاع نقش، ضخامت حاشیهٔ چپ/راست را تعیین می‌کند. گوشه‌ها به‌صورت پیش‌فرض متعلق به نوار بالا و پایین هستند.");
        AddEnumItems(_motifBorderSides,
        [
            ("چهار طرف", CarpetMotifBorderSides.All),
            ("بالا و پایین", CarpetMotifBorderSides.Top | CarpetMotifBorderSides.Bottom),
            ("چپ و راست", CarpetMotifBorderSides.Left | CarpetMotifBorderSides.Right),
            ("فقط بالا", CarpetMotifBorderSides.Top),
            ("فقط پایین", CarpetMotifBorderSides.Bottom),
            ("فقط چپ", CarpetMotifBorderSides.Left),
            ("فقط راست", CarpetMotifBorderSides.Right)
        ]);
        panel.Children.Add(Field("طرف‌های قرارگیری نقش", _motifBorderSides));
        panel.Children.Add(Field("جابجایی شروع نقش (گره)", _motifBorderOffset));
        panel.Children.Add(_motifBorderMirror);
        panel.Children.Add(_motifBorderPreserveCorners);
        panel.Children.Add(CreateButton("قرار دادن نقش ذخیره‌شده در حاشیه", ApplyMotifBorder_Click));
        panel.Children.Add(ResultCard(_motifBorderResult, "گزارش چیدمان نقش در حاشیه"));

        AddHeading(panel, "گوشه‌های تزئینی مستقل");
        AddNote(panel, "یک نقش ذخیره‌شده را بدون تغییر اندازه در گوشه‌های انتخابی قرار دهید. چرخش ۹۰ درجه‌ای و آینه‌سازی افقی/عمودی قابل تنظیم است. در صورت انتخاب دو گوشهٔ روبه‌رو، اندازهٔ نقش باید در هر دو جهت جا شود.");
        AddEnumItems(_motifCornerSelection,
        [
            ("چهار گوشه", CarpetMotifCorners.All),
            ("بالا چپ و راست", CarpetMotifCorners.TopLeft | CarpetMotifCorners.TopRight),
            ("پایین چپ و راست", CarpetMotifCorners.BottomLeft | CarpetMotifCorners.BottomRight),
            ("فقط بالا چپ", CarpetMotifCorners.TopLeft),
            ("فقط بالا راست", CarpetMotifCorners.TopRight),
            ("فقط پایین راست", CarpetMotifCorners.BottomRight),
            ("فقط پایین چپ", CarpetMotifCorners.BottomLeft)
        ]);
        AddEnumItems(_motifCornerRotation,
        [
            ("۰°", CarpetMotifCornerRotation.Degrees0), ("۹۰° ساعت‌گرد", CarpetMotifCornerRotation.Degrees90), ("۱۸۰°", CarpetMotifCornerRotation.Degrees180), ("۲۷۰° ساعت‌گرد", CarpetMotifCornerRotation.Degrees270)
        ]);
        panel.Children.Add(Field("گوشه‌های هدف", _motifCornerSelection));
        panel.Children.Add(Field("چرخش نقش", _motifCornerRotation));
        panel.Children.Add(_motifCornerMirrorHorizontal);
        panel.Children.Add(_motifCornerMirrorVertical);
        panel.Children.Add(CreateButton("اعمال نقش در گوشه‌ها", ApplyMotifCorners_Click));
        panel.Children.Add(ResultCard(_motifCornerResult, "گزارش گوشه‌های تزئینی"));
        return Tab("Border Wizard", panel);
    }

    private void ApplyBorderWizard_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var layers = new List<CarpetBorderWizardLayer>();
            var settings = new[]
            {
                (_borderWidth1, _borderColor1, "لایهٔ اول"),
                (_borderWidth2, _borderColor2, "لایهٔ دوم"),
                (_borderWidth3, _borderColor3, "لایهٔ سوم")
            };
            foreach (var (widthBox, colorBox, label) in settings)
            {
                if (!TryReadInt(widthBox, $"ضخامت {label}", out var width) || width < 0 || width > 4096)
                    throw new ArgumentException($"ضخامت {label} باید بین صفر تا ۴۰۹۶ گره باشد.");
                if (width == 0) continue;
                layers.Add(new CarpetBorderWizardLayer(width, SelectedInt(colorBox)));
            }
            var options = new CarpetBorderWizardOptions(
                SelectedEnum<CarpetBorderSides>(_borderSides), layers, _preserveBorderCorners.IsChecked == true,
                SelectedEnum<CarpetBorderShape>(_borderShape));
            var grid = CarpetBorderWizard.Apply(_document.Grid, _document.Palette.Count, options);
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _borderWizardResult.Text = $"حاشیهٔ چندلایه با موفقیت ساخته شد. ابعاد نقشه: {grid.Width:N0} × {grid.Height:N0} گره. نتیجه در سند جدید ثبت شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _borderWizardResult.Text = exception.Message;
            ShowError("ساخت حاشیه ناموفق بود", exception);
        }
    }

    private void ApplyMotifBorder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var motif = _savedMotifGrid ??
                throw new InvalidOperationException("ابتدا در زبانهٔ تکرار نقش، فایل نقش را بارگذاری کنید.");
            if (!TryReadInt(_motifBorderOffset, "جابجایی شروع نقش", out var offset)) return;
            var options = new CarpetMotifBorderOptions(
                SelectedEnum<CarpetMotifBorderSides>(_motifBorderSides),
                offset,
                _motifBorderMirror.IsChecked == true,
                _motifBorderPreserveCorners.IsChecked == true);
            var grid = CarpetMotifBorderPlacer.Apply(_document.Grid, motif, _document.Palette.Count, options);
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _motifBorderResult.Text = $"نقش «{_savedMotifName ?? "بدون نام"}» در حاشیه قرار گرفت. ابعاد نقش: {motif.Width:N0} × {motif.Height:N0} گره؛ ضخامت بالا/پایین: {motif.Height:N0} گره؛ ضخامت چپ/راست: {motif.Width:N0} گره. رنگ‌ها با اندیس پالت سند اعمال شدند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _motifBorderResult.Text = exception.Message;
            ShowError("چیدمان نقش در حاشیه ناموفق بود", exception);
        }
    }

    private void ApplyMotifCorners_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var motif = _savedMotifGrid ??
                throw new InvalidOperationException("ابتدا در زبانهٔ تکرار نقش، فایل نقش را بارگذاری کنید.");
            var options = new CarpetMotifCornerOptions(
                SelectedEnum<CarpetMotifCorners>(_motifCornerSelection),
                (int)SelectedEnum<CarpetMotifCornerRotation>(_motifCornerRotation),
                _motifCornerMirrorHorizontal.IsChecked == true,
                _motifCornerMirrorVertical.IsChecked == true);
            var grid = CarpetMotifCornerPlacer.Apply(_document.Grid, motif, _document.Palette.Count, options);
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _motifCornerResult.Text =
                $"نقش «{_savedMotifName ?? "بدون نام"}» در گوشه‌های انتخابی قرار گرفت. " +
                $"ابعاد نقش پس از چرخش: {(options.RotationQuarterTurns % 2 == 0 ? motif.Width : motif.Height):N0} × " +
                $"{(options.RotationQuarterTurns % 2 == 0 ? motif.Height : motif.Width):N0} گره. " +
                "رنگ‌ها با اندیس پالت سند اعمال شدند؛ نقشهٔ اصلی خارج از نواحی گوشه تغییر نکرد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            _motifCornerResult.Text = exception.Message;
            ShowError("قرار دادن نقش در گوشه‌ها ناموفق بود", exception);
        }
    }

    private TabItem CreateInteropTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "ورود و خروج فایل‌های Booria");
        AddNote(panel, "فایل‌های متنی پالت (.pal)، فرهنگ رنگ (.bcd) و فرادادهٔ حاشیه (.brd) قابل خواندن هستند. تصاویر و داده‌های اختصاصی نقوش به‌صورت خودکار به کد داخلی تبدیل نمی‌شوند.");
        panel.Children.Add(CreateButton("ورود پالت از فایل PAL", ImportPalette_Click));
        panel.Children.Add(CreateButton("افزودن رنگ‌های فایل به پالت فعلی", AppendImportedPalette_Click));
        panel.Children.Add(CreateButton("ذخیرهٔ پالت به فرمت PAL", ExportPalette_Click));
        panel.Children.Add(CreateButton("انتقال طراحی به پالت بارگذاری‌شده", ApplyImportedPalette_Click));
        panel.Children.Add(CreateButton("بارگذاری فرهنگ رنگ BCD", ImportColorDictionary_Click));
        panel.Children.Add(CreateButton("ذخیرهٔ فرهنگ رنگ BCD", ExportColorDictionary_Click));
        panel.Children.Add(CreateButton("تطبیق نام رنگ‌های پالت", MatchColorDictionary_Click));
        panel.Children.Add(CreateButton("خواندن فرادادهٔ حاشیه BRD", ReadBorderMetadata_Click));
        panel.Children.Add(CreateButton("ذخیرهٔ فرادادهٔ حاشیه BRD", ExportBorderMetadata_Click));
        panel.Children.Add(ResultCard(_interopResult, "وضعیت ورود و خروج"));
        return Tab("ورود / خروج Booria", panel);
    }

    private TabItem CreatePerspectiveTab()
    {
        var panel = NewPanel();
        AddHeading(panel, "اصلاح پرسپکتیو نقشه");
        AddNote(panel, "چهار گوشهٔ ناحیهٔ فرش را روی نقشهٔ ورودی وارد کنید؛ خروجی با تبدیل پرسپکتیو به مستطیل صاف تبدیل می‌شود. مختصات برحسب گره و مبدأ گوشهٔ بالا-چپ است. نمونهٔ پیش‌فرض تمام نقشه را انتخاب می‌کند.");
        panel.Children.Add(Field("گوشهٔ بالا-چپ X", _perspectiveTlX));
        panel.Children.Add(Field("گوشهٔ بالا-چپ Y", _perspectiveTlY));
        panel.Children.Add(Field("گوشهٔ بالا-راست X", _perspectiveTrX));
        panel.Children.Add(Field("گوشهٔ بالا-راست Y", _perspectiveTrY));
        panel.Children.Add(Field("گوشهٔ پایین-راست X", _perspectiveBrX));
        panel.Children.Add(Field("گوشهٔ پایین-راست Y", _perspectiveBrY));
        panel.Children.Add(Field("گوشهٔ پایین-چپ X", _perspectiveBlX));
        panel.Children.Add(Field("گوشهٔ پایین-چپ Y", _perspectiveBlY));
        panel.Children.Add(Field("عرض خروجی (گره)", _perspectiveWidth));
        panel.Children.Add(Field("ارتفاع خروجی (گره)", _perspectiveHeight));
        panel.Children.Add(CreateButton("اصلاح و تولید نقشهٔ صاف", CorrectPerspective_Click));
        panel.Children.Add(ResultCard(_perspectiveResult, "نتیجهٔ اصلاح پرسپکتیو"));
        return Tab("اصلاح پرسپکتیو", panel);
    }

    private void RefreshPaletteControls()
    {
        PopulatePalette(_vectorColor, includeAll: true);
        PopulatePalette(_floatColor);
        PopulatePalette(_floatReplacement);
        PopulatePalette(_pileSource);
        PopulatePalette(_pileForeground);
        PopulatePalette(_pileBackground);
        PopulatePalette(_harmonySource);
        PopulatePalette(_gradientStart);
        PopulatePalette(_gradientEnd);
        PopulatePalette(_cleanupColor);
        PopulatePalette(_patternFilterReplacement);
        PopulatePalette(_conditionalTarget);
        PopulatePalette(_conditionalReplacement);
        PopulatePalette(_conditionalNeighbor);
        PopulatePalette(_regionReplacement);
        PopulatePalette(_airbrushColor);
        PopulatePalette(_lassoReplacement);
        PopulatePalette(_clipboardTransparentColor, includeAll: true);
        PopulatePalette(_curveColor);
        PopulatePalette(_spiralColor);
        PopulatePalette(_primitiveColor);
        PopulatePalette(_mapColorA);
        PopulatePalette(_mapColorB);
        PopulatePalette(_paperColor);
        PopulatePalette(_edgeColor);
        PopulatePalette(_edgeBackground);
        PopulatePalette(_borderColor1);
        PopulatePalette(_borderColor2);
        PopulatePalette(_borderColor3);
        PopulatePalette(_repeatGapColor);
        _vectorColor.SelectedIndex = 0;
        _floatColor.SelectedIndex = 0;
        _floatReplacement.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _floatRepairStrategy.SelectedIndex = 0;
        _pileSource.SelectedIndex = 0;
        _pileBackground.SelectedIndex = 0;
        _pileForeground.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _harmonySource.SelectedIndex = 0;
        _gradientStart.SelectedIndex = 0;
        _gradientEnd.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _cleanupColor.SelectedIndex = 0;
        _patternFilterReplacement.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _regionReplacement.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _curveColor.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _clipboardTransparentColor.SelectedIndex = 0;
        _spiralColor.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _primitiveColor.SelectedIndex = _document.Palette.Count > 1 ? 1 : 0;
        _mapColorA.SelectedIndex = 0;
        _mapColorB.SelectedIndex = Math.Min(1, _document.Palette.Count - 1);
        _regionSelection = null;
        _paperColor.SelectedIndex = 0;
        _edgeColor.SelectedIndex = Math.Min(1, _document.Palette.Count - 1);
        _edgeBackground.SelectedIndex = 0;
        _borderColor1.SelectedIndex = Math.Min(1, _document.Palette.Count - 1);
        _borderColor2.SelectedIndex = Math.Min(2, _document.Palette.Count - 1);
        _borderColor3.SelectedIndex = Math.Min(3, _document.Palette.Count - 1);
        _repeatGapColor.SelectedIndex = 0;
        _vectorMode.SelectedIndex = 0;
        _vectorDirection.SelectedIndex = 0;
        _pilePattern.SelectedIndex = 0;
        _harmonyKind.SelectedIndex = 0;
    }

    private void PopulatePalette(ComboBox combo, bool includeAll = false)
    {
        combo.Items.Clear();
        if (includeAll)
            combo.Items.Add(new ComboBoxItem { Content = "همهٔ رنگ‌ها", Tag = -1 });
        for (var index = 0; index < _document.Palette.Count; index++)
        {
            var color = _document.Palette[index];
            combo.Items.Add(new ComboBoxItem
            {
                Content = $"{index}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2}",
                Tag = index
            });
        }
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private void PrintVector_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرهای برداری را بسازید.";
            return;
        }

        try
        {
            new CarpetVectorPrintWindow(
                _vectorPaths,
                _document.Palette,
                _document.Grid.Width,
                _document.Grid.Height,
                _document.Density)
            {
                Owner = this
            }.ShowDialog();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            _vectorResult.Text = exception.Message;
        }
    }

    private void Vectorize_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryReadInt(_minimumComponent, "حداقل تعداد گره", out var minimum) || minimum < 1)
                return;
            var selected = SelectedInt(_vectorColor);
            var mode = SelectedEnum<CarpetVectorizationMode>(_vectorMode);
            var direction = SelectedEnum<CarpetVectorFillDirection>(_vectorDirection);
            if (!double.TryParse(_fillAngle.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var fillAngle) ||
                !double.IsFinite(fillAngle) || fillAngle is < -180 or > 180)
            {
                _vectorResult.Text = "زاویه باید عددی بین ۱۸۰- تا ۱۸۰ درجه باشد.";
                return;
            }
            var result = CarpetVectorizer.Vectorize(_document, new CarpetVectorizationOptions
            {
                PaletteIndex = selected < 0 ? null : selected,
                Mode = mode,
                FillDirection = direction,
                FillAngleDegrees = fillAngle,
                MinimumComponentKnots = minimum
            });
            _vectorPaths = result.Paths;
            RefreshVectorPathSelectors();
            _vectorResult.Text =
                $"تعداد ناحیه‌ها: {result.ComponentCount:N0}\n" +
                $"ناحیه‌های کوچک حذف‌شده: {result.OmittedSmallComponentCount:N0}\n" +
                $"تعداد مسیرهای ساخته‌شده: {_vectorPaths.Count:N0}\n" +
                $"طول کل خطوط: {_vectorPaths.Sum(path => path.Length):N1} گره\n" +
                "نقشهٔ اصلی تغییر نکرده است.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OperationCanceledException)
        {
            ShowError("خطا در برداری‌سازی", exception);
        }
    }

    private void DrawPolylineWithMouse_Click(object sender, RoutedEventArgs e)
    {
        var drawing = new CarpetVectorPolylineDrawingWindow(
            _document.Grid.Width, _document.Grid.Height, _document.Palette) { Owner = this };
        if (drawing.ShowDialog() != true || drawing.Path is null) return;
        _vectorPaths = _vectorPaths.Append(drawing.Path).ToArray();
        RefreshVectorPathSelectors();
        _vectorResult.Text =
            $"مسیر با ماوس ترسیم و اضافه شد: {drawing.Path.Points.Count:N0} نقطه، " +
            $"رنگ {drawing.Path.PaletteIndex}، نوع {drawing.Path.Kind}. " +
            $"تعداد کل مسیرها: {_vectorPaths.Count:N0}.";
    }

    private void AddManualPolyline_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var rawPoints = _manualPolylinePoints.Text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (rawPoints.Length is < 2 or > 100_000)
                throw new ArgumentException("مسیر باید دست‌کم دو نقطه و حداکثر ۱۰۰ هزار نقطه داشته باشد.");

            var points = new List<CarpetVectorPoint>(rawPoints.Length + 1);
            foreach (var rawPoint in rawPoints)
            {
                var coordinates = rawPoint.Split(',', StringSplitOptions.TrimEntries);
                if (coordinates.Length != 2 ||
                    !double.TryParse(coordinates[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                    !double.TryParse(coordinates[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) ||
                    !double.IsFinite(x) || !double.IsFinite(y) ||
                    x < 0 || x > _document.Grid.Width || y < 0 || y > _document.Grid.Height)
                    throw new ArgumentException($"مختصات «{rawPoint}» نامعتبر یا خارج از محدودهٔ نقشه است.");

                points.Add(new CarpetVectorPoint(x, y));
            }

            var isClosed = _manualPolylineClosed.IsChecked == true;
            if (isClosed && points[^1] != points[0])
                points.Add(points[0]);
            if (isClosed && points.Distinct().Count() < 3)
                throw new ArgumentException("مسیر بسته باید دست‌کم سه رأس متمایز داشته باشد.");

            var paletteIndex = SelectedInt(_vectorColor);
            var kind = isClosed ? CarpetVectorPathKind.Outline : CarpetVectorPathKind.Centerline;
            var path = new CarpetVectorPath(paletteIndex, kind, isClosed, points);
            _vectorPaths = _vectorPaths.Append(path).ToArray();
            RefreshVectorPathSelectors();
            _vectorResult.Text =
                $"مسیر چندخطی دستی اضافه شد: {points.Count:N0} نقطه، رنگ پالت {paletteIndex}، " +
                (isClosed ? "کانتور بسته." : "مسیر باز.") +
                $" تعداد کل مسیرها: {_vectorPaths.Count:N0}.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or FormatException)
        {
            _vectorResult.Text = exception.Message;
            ShowError("ترسیم چندخطی ناموفق بود", exception);
        }
    }

    private void MeasureVectorPaths_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        try
        {
            var report = CarpetVectorPathMetrics.Analyze(_vectorPaths, _document.Density);
            var lines = report.Paths.Select(metric =>
                $"مسیر {metric.PathIndex + 1}: {metric.Kind}، رنگ {metric.PaletteIndex}، " +
                $"{metric.LengthMillimeters:N2} میلی‌متر، {metric.PointCount} گره، " +
                $"محدودهٔ X={metric.MinimumX:N2}..{metric.MaximumX:N2} و Y={metric.MinimumY:N2}..{metric.MaximumY:N2}" +
                (metric.IsClosed ? $"، مساحت {Math.Abs(metric.SignedAreaSquareMillimeters):N2} میلی‌متر مربع" : ""));
            _vectorResult.Text =
                $"اندازه‌گیری فیزیکی بر اساس تراکم سند ({_document.Density.Horizontal:N2} × {_document.Density.Vertical:N2} گره در ۷ سانتی‌متر)\n" +
                $"طول کل مسیرها: {report.TotalLengthMillimeters:N2} میلی‌متر\n" +
                $"مساحت مجموع کانتورهای بسته: {report.TotalClosedAreaSquareMillimeters:N2} میلی‌متر مربع\n" +
                $"مسیرهای بسته: {report.ClosedPathCount:N0}؛ مسیرهای باز: {report.OpenPathCount:N0}\n" +
                string.Join("\n", lines);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اندازه‌گیری مسیرها ناموفق بود", exception);
        }
    }

    private void Optimize_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        try
        {
            if (!TryReadDouble(_stitchSpeed, "سرعت بافت", out var stitchSpeed) ||
                !TryReadDouble(_travelSpeed, "سرعت حرکت", out var travelSpeed))
                return;
            var result = CarpetToolpathOptimizer.Optimize(_vectorPaths, _document.Density,
                new CarpetToolpathOptimizationOptions
                {
                    StitchSpeedMmPerSecond = stitchSpeed,
                    TravelSpeedMmPerSecond = travelSpeed
                });
            _vectorPaths = result.Paths;
            RefreshVectorPathSelectors();
            _vectorResult.Text =
                $"مسیرها: {_vectorPaths.Count:N0}\n" +
                $"حرکت بدون بافت قبل: {result.BeforeTravelLengthMm:N1} میلی‌متر\n" +
                $"حرکت بدون بافت بعد: {result.AfterTravelLengthMm:N1} میلی‌متر\n" +
                $"طول بافت: {result.StitchingLengthMm:N1} میلی‌متر\n" +
                $"زمان تخمینی قبل: {TimeSpan.FromSeconds(result.BeforeProductionTimeSeconds):g}\n" +
                $"زمان تخمینی بعد: {TimeSpan.FromSeconds(result.AfterProductionTimeSeconds):g}\n" +
                $"بهبود تخمینی: {result.OptimizationPercentage:N2}%\n" +
                (result.SearchSkippedForPerformance
                    ? "تعداد مسیرها زیاد بود؛ جست‌وجوی ترتیب برای سرعت کنار گذاشته شد."
                    : result.OrOptApplied ? "بهبود جابه‌جایی زنجیره‌ای Or-opt نیز انجام شد."
                    : result.ThreeOptApplied ? "بهبود تکمیلی 3-opt نیز انجام شد."
                    : result.TwoOptApplied ? "بهبود تکمیلی 2-opt نیز انجام شد."
                    : "بهبود ترتیب با جست‌وجوی نزدیک‌ترین مسیر انجام شد.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("خطا در بهینه‌سازی مسیر", exception);
        }
    }

    private void RefreshVectorPathSelectors()
    {
        _editPathIndex.Items.Clear();
        _joinPathIndex.Items.Clear();
        for (var index = 0; index < _vectorPaths.Count; index++)
        {
            var path = _vectorPaths[index];
            var label = $"{index}: {path.Kind}، {path.Points.Count} گره، رنگ {path.PaletteIndex}";
            _editPathIndex.Items.Add(new ComboBoxItem { Content = label, Tag = index });
            _joinPathIndex.Items.Add(new ComboBoxItem { Content = label, Tag = index });
        }
        if (_vectorPaths.Count > 0)
        {
            _editPathIndex.SelectedIndex = 0;
            _joinPathIndex.SelectedIndex = _vectorPaths.Count > 1 ? 1 : 0;
        }
    }

    private int SelectedVectorPathIndex(ComboBox combo) =>
        combo.SelectedItem is ComboBoxItem { Tag: int value } ? value : -1;

    private bool TryGetSelectedVectorPath(out int pathIndex, out CarpetVectorPath path)
    {
        pathIndex = SelectedVectorPathIndex(_editPathIndex);
        if ((uint)pathIndex >= (uint)_vectorPaths.Count)
        {
            path = null!;
            _vectorResult.Text = "ابتدا مسیرها را بسازید و یک مسیر انتخاب کنید.";
            return false;
        }
        path = _vectorPaths[pathIndex];
        return true;
    }

    private bool TryGetPointIndex(CarpetVectorPath path, out int index)
    {
        var uniquePointCount = path.IsClosed ? path.Points.Count - 1 : path.Points.Count;
        if (TryReadInt(_editPointIndex, "شمارهٔ گره", out index) &&
            (uint)index < (uint)uniquePointCount)
            return true;
        _vectorResult.Text = $"شمارهٔ گره باید بین صفر و {uniquePointCount - 1} باشد.";
        return false;
    }

    private void AddVectorNode_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path) ||
            !TryGetPointIndex(path, out var index) ||
            !TryReadCoordinate(_editPointX, "مختصات X", out var x) ||
            !TryReadCoordinate(_editPointY, "مختصات Y", out var y))
            return;
        try
        {
            var segment = Math.Min(index, path.Points.Count - 2);
            var edited = CarpetVectorPathEditor.AddPoint(path, segment,
                new CarpetVectorPoint(x, y), _document.Grid.Width, _document.Grid.Height);
            ReplaceVectorPath(pathIndex, edited);
            _vectorResult.Text = $"گره پس از شمارهٔ {segment} افزوده شد؛ مسیر اکنون {edited.Points.Count} گره دارد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("افزودن گره ناموفق بود", exception);
        }
    }

    private void MoveVectorNode_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path) ||
            !TryGetPointIndex(path, out var index) ||
            !TryReadCoordinate(_editPointX, "مختصات X", out var x) ||
            !TryReadCoordinate(_editPointY, "مختصات Y", out var y))
            return;
        try
        {
            var edited = CarpetVectorPathEditor.MovePoint(path, index,
                new CarpetVectorPoint(x, y), _document.Grid.Width, _document.Grid.Height);
            ReplaceVectorPath(pathIndex, edited);
            _vectorResult.Text = $"گره {index} جابه‌جا شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("جابه‌جایی گره ناموفق بود", exception);
        }
    }

    private void DeleteVectorNode_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path) ||
            !TryGetPointIndex(path, out var index))
            return;
        try
        {
            var edited = CarpetVectorPathEditor.RemovePoint(path, index);
            ReplaceVectorPath(pathIndex, edited);
            _vectorResult.Text = $"گره {index} حذف شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("حذف گره ناموفق بود", exception);
        }
    }

    private void ReverseVectorPath_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path)) return;
        ReplaceVectorPath(pathIndex, CarpetVectorPathEditor.Reverse(path));
        _vectorResult.Text = "جهت مسیر انتخاب‌شده وارونه شد.";
    }

    private void SplitVectorPath_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path) ||
            !TryGetPointIndex(path, out var index))
            return;
        try
        {
            var split = CarpetVectorPathEditor.Split(path, index);
            var paths = _vectorPaths.ToList();
            paths[pathIndex] = split.First;
            paths.Insert(pathIndex + 1, split.Second);
            _vectorPaths = paths.AsReadOnly();
            RefreshVectorPathSelectors();
            _editPathIndex.SelectedIndex = pathIndex;
            _vectorResult.Text = $"مسیر در گره {index} به دو مسیر مستقل تقسیم شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("تقسیم مسیر ناموفق بود", exception);
        }
    }

    private void JoinVectorPaths_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var firstIndex, out var first)) return;
        var secondIndex = SelectedVectorPathIndex(_joinPathIndex);
        if ((uint)secondIndex >= (uint)_vectorPaths.Count || firstIndex == secondIndex)
        {
            _vectorResult.Text = "برای اتصال باید دو مسیر متفاوت انتخاب شوند.";
            return;
        }
        if (!TryReadNonNegativeDouble(_joinGap, "حداکثر فاصلهٔ اتصال", out var gap)) return;
        try
        {
            var joined = CarpetVectorPathEditor.Join(first, _vectorPaths[secondIndex], gap);
            var paths = _vectorPaths.ToList();
            paths[firstIndex] = joined;
            paths.RemoveAt(secondIndex);
            var resultingIndex = firstIndex > secondIndex ? firstIndex - 1 : firstIndex;
            _vectorPaths = paths.AsReadOnly();
            RefreshVectorPathSelectors();
            _editPathIndex.SelectedIndex = Math.Min(resultingIndex, _vectorPaths.Count - 1);
            _vectorResult.Text = "دو مسیر به یک مسیر باز متصل شدند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("اتصال مسیرها ناموفق بود", exception);
        }
    }

    private void SimplifyVectorPath_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetSelectedVectorPath(out var pathIndex, out var path) ||
            !TryReadNonNegativeDouble(_simplifyTolerance, "تلرانس ساده‌سازی", out var tolerance))
            return;
        try
        {
            var edited = CarpetVectorPathEditor.Simplify(path, tolerance);
            ReplaceVectorPath(pathIndex, edited);
            _vectorResult.Text = $"ساده‌سازی انجام شد؛ تعداد گره‌ها از {path.Points.Count} به {edited.Points.Count} رسید.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("ساده‌سازی مسیر ناموفق بود", exception);
        }
    }

    private void ReplaceVectorPath(int index, CarpetVectorPath path)
    {
        var paths = _vectorPaths.ToArray();
        paths[index] = path;
        _vectorPaths = Array.AsReadOnly(paths);
        RefreshVectorPathSelectors();
        _editPathIndex.SelectedIndex = index;
    }

    private void OffsetPaths_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }
        if (!TryReadFiniteDouble(_offsetDistance, "فاصلهٔ آفست", out var distance)) return;

        try
        {
            var output = new List<CarpetVectorPath>(_vectorPaths.Count);
            var offsetCount = 0;
            foreach (var path in _vectorPaths)
            {
                if (path.Kind == CarpetVectorPathKind.Outline && path.IsClosed)
                {
                    output.Add(CarpetPolygonOffsetter.Offset(path, distance));
                    offsetCount++;
                }
                else
                {
                    output.Add(path);
                }
            }
            _vectorPaths = output.AsReadOnly();
            RefreshVectorPathSelectors();
            _vectorResult.Text += $"\nآفست روی {offsetCount:N0} مسیر بسته اعمال شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("آفست مسیر نامعتبر است", exception);
        }
    }

    private void ExtractCenterline_Click(object sender, RoutedEventArgs e)
    {
        var selected = SelectedInt(_vectorColor);
        if (selected < 0)
        {
            _vectorResult.Text = "برای استخراج خط مرکزی، یک رنگ مشخص انتخاب کنید.";
            return;
        }
        var background = selected == 0 ? 1 : 0;
        if (background >= _document.Palette.Count)
        {
            _vectorResult.Text = "برای نمایش خط مرکزی، پالت باید دست‌کم دو رنگ داشته باشد.";
            return;
        }

        try
        {
            var result = CarpetSkeletonizer.Create(_document.Grid, selected, background);
            _vectorPaths = result.CenterlinePaths;
            RefreshVectorPathSelectors();
            _vectorResult.Text =
                $"تعداد گره‌های خط مرکزی: {result.SkeletonPixelCount:N0}\n" +
                $"تعداد مسیرهای خط مرکزی: {_vectorPaths.Count:N0}\n" +
                $"تعداد تکرارهای نازک‌سازی: {result.IterationCount:N0}\n" +
                "این خروجی یک تقریب هندسی از خط مرکزی است؛ نقشهٔ اصلی تغییر نکرده است.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("استخراج خط مرکزی ناموفق بود", exception);
        }
    }

    private CarpetMachineProfile? ReadMachineProfileFromControls()
    {
        if (!TryReadDouble(_stitchSpeed, "سرعت بافت", out var stitchSpeed) ||
            !TryReadDouble(_machineWidth, "عرض محدودهٔ کار", out var machineWidth) ||
            !TryReadDouble(_machineHeight, "ارتفاع محدودهٔ کار", out var machineHeight) ||
            !TryReadDouble(_machineOriginX, "جابجایی مبدأ X", out var originX) ||
            !TryReadDouble(_machineOriginY, "جابجایی مبدأ Y", out var originY))
            return null;

        var profile = new CarpetMachineProfile
        {
            Name = "پروفایل هندسی عمومی",
            MaximumWorkWidthMillimeters = machineWidth,
            MaximumWorkHeightMillimeters = machineHeight,
            OriginXMillimeters = originX,
            OriginYMillimeters = originY,
            ReverseXAxis = _reverseMachineX.IsChecked == true,
            ReverseYAxis = _reverseMachineY.IsChecked == true,
            StitchFeedRateMillimetersPerMinute = stitchSpeed * 60
        };
        profile.Validate();
        return profile;
    }

    private void SaveMachineProfile_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var profile = ReadMachineProfileFromControls();
            if (profile is null) return;
            var dialog = new SaveFileDialog
            {
                Title = "ذخیرهٔ پروفایل هندسی دستگاه",
                Filter = "Machine profile (*.pcsmachine.json)|*.pcsmachine.json|JSON (*.json)|*.json",
                DefaultExt = ".pcsmachine.json",
                AddExtension = true,
                FileName = "machine-profile.pcsmachine.json"
            };
            if (dialog.ShowDialog(this) != true) return;
            File.WriteAllText(dialog.FileName, CarpetMachineProfileFile.Serialize(profile),
                new System.Text.UTF8Encoding(false));
            _vectorResult.Text = $"پروفایل هندسی ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            ShowError("ذخیرهٔ پروفایل دستگاه ناموفق بود", exception);
        }
    }

    private void LoadMachineProfile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "بارگذاری پروفایل هندسی دستگاه",
            Filter = "Machine profile (*.pcsmachine.json;*.json)|*.pcsmachine.json;*.json|All files (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var profile = CarpetMachineProfileFile.Parse(File.ReadAllText(dialog.FileName));
            _machineWidth.Text = profile.MaximumWorkWidthMillimeters.ToString(CultureInfo.InvariantCulture);
            _machineHeight.Text = profile.MaximumWorkHeightMillimeters.ToString(CultureInfo.InvariantCulture);
            _machineOriginX.Text = profile.OriginXMillimeters.ToString(CultureInfo.InvariantCulture);
            _machineOriginY.Text = profile.OriginYMillimeters.ToString(CultureInfo.InvariantCulture);
            _reverseMachineX.IsChecked = profile.ReverseXAxis;
            _reverseMachineY.IsChecked = profile.ReverseYAxis;
            _stitchSpeed.Text = (profile.StitchFeedRateMillimetersPerMinute / 60)
                .ToString(CultureInfo.InvariantCulture);
            _vectorResult.Text = $"پروفایل «{profile.Name}» بارگذاری شد. توجه: این پروفایل فقط هندسه و سرعت را تعریف می‌کند، نه زبان اختصاصی کنترلر.";
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or IOException or UnauthorizedAccessException)
        {
            ShowError("بارگذاری پروفایل دستگاه ناموفق بود", exception);
        }
    }

    private void ExportGCode_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ خروجی عمومی G-code",
            Filter = "G-code (*.nc;*.gcode;*.tap)|*.nc;*.gcode;*.tap|All files (*.*)|*.*",
            DefaultExt = ".nc",
            AddExtension = true,
            FileName = Path.GetFileNameWithoutExtension(_document.Name) + ".nc"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            if (!TryReadDouble(_stitchSpeed, "سرعت بافت", out var stitchSpeed)) return;
            if (!TryReadDouble(_machineWidth, "عرض محدودهٔ کار", out var machineWidth) ||
                !TryReadDouble(_machineHeight, "ارتفاع محدودهٔ کار", out var machineHeight) ||
                !TryReadDouble(_machineOriginX, "جابجایی مبدأ X", out var originX) ||
                !TryReadDouble(_machineOriginY, "جابجایی مبدأ Y", out var originY))
                return;
            var profile = new CarpetMachineProfile
            {
                Name = "پروفایل هندسی عمومی",
                MaximumWorkWidthMillimeters = machineWidth,
                MaximumWorkHeightMillimeters = machineHeight,
                OriginXMillimeters = originX,
                OriginYMillimeters = originY,
                ReverseXAxis = _reverseMachineX.IsChecked == true,
                ReverseYAxis = _reverseMachineY.IsChecked == true,
                StitchFeedRateMillimetersPerMinute = stitchSpeed * 60
            };
            var gcode = CarpetGCodeExporter.ToGCode(_vectorPaths, _document.Density,
                profile, _pauseForColorChange.IsChecked == true);
            File.WriteAllText(dialog.FileName, gcode, new System.Text.UTF8Encoding(false));
            _vectorResult.Text +=
                $"\nG-code عمومی ذخیره شد: {dialog.FileName}\n" +
                "پروفایل هندسی اعمال شد (مبدأ، جهت محورها، محدودهٔ کار و سرعت). هشدار: این هنوز G-code عمومی است و فرمان‌های سوزن، نخ، کشش، Z، homing و قالب اختصاصی کنترلر را ندارد؛ پیش از تولید باید با شبیه‌ساز و دستگاه واقعی اعتبارسنجی شود.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("ذخیرهٔ G-code ناموفق بود", exception);
        }
    }

    private void ExportSvg_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ مسیرهای فرش به صورت SVG",
            Filter = "SVG vector file (*.svg)|*.svg",
            DefaultExt = ".svg",
            AddExtension = true,
            FileName = Path.GetFileNameWithoutExtension(_document.Name) + ".svg"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var svg = CarpetSvgExporter.ToSvg(_vectorPaths, _document.Palette,
                _document.Grid.Width, _document.Grid.Height, _document.Density);
            File.WriteAllText(dialog.FileName, svg, new System.Text.UTF8Encoding(false));
            _vectorResult.Text += $"\nفایل SVG ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("خطا در ذخیرهٔ SVG", exception);
        }
    }

    private void AnalyzeVectorGraph_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        try
        {
            var graph = CarpetVectorPathGraphAnalyzer.Analyze(_vectorPaths);
            _vectorResult.Text =
                $"گراف مسیرها: {graph.PathCount} مسیر (باز: {graph.OpenPathCount}، بسته: {graph.ClosedPathCount})\\n" +
                $"گره‌های اتصال: {graph.NodeCount}\\n" +
                $"اجزای جدا از هم: {graph.ConnectedComponentCount}\\n" +
                $"انتهای آزاد: {graph.DanglingNodeCount}\\n" +
                $"اتصال‌های شاخه‌ای (درجهٔ بیشتر از ۲): {graph.JunctionNodeCount}\\n" +
                "گره‌های نیازمند بازبینی (حداکثر ۲۰ مورد):\\n" +
                string.Join("\\n", graph.Nodes.Where(node => node.Degree != 2).Take(20)
                    .Select(node => $"#{node.Id}: ({node.X:0.###}, {node.Y:0.###})، درجه {node.Degree}، مسیرها: {string.Join(", ", node.PathIndices)}")) +
                "\\nاین گزارش اتصال هندسی انتهای مسیرها را با تلرانس ۰٫۰۱ گره بررسی می‌کند.";
        }
        catch (ArgumentException exception)
        {
            ShowError("خطا در تحلیل گراف مسیرها", exception);
        }
    }

    private void ExportDxf_Click(object sender, RoutedEventArgs e)
    {
        if (_vectorPaths.Count == 0)
        {
            _vectorResult.Text = "ابتدا مسیرها را بسازید.";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ مسیرهای فرش به صورت DXF",
            Filter = "AutoCAD DXF R2000 (*.dxf)|*.dxf",
            DefaultExt = ".dxf",
            AddExtension = true,
            FileName = Path.GetFileNameWithoutExtension(_document.Name) + ".dxf"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            var dxf = CarpetDxfExporter.ToDxf(_vectorPaths, _document.Palette,
                _document.Grid.Width, _document.Grid.Height, _document.Density);
            File.WriteAllText(dialog.FileName, dxf, new System.Text.UTF8Encoding(false));
            _vectorResult.Text += $"\nفایل DXF (میلی‌متر) ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("خطا در ذخیرهٔ DXF", exception);
        }
    }

    private void AnalyzeFloats_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_maximumFloat, "حداکثر گرهٔ پیوسته", out var maximum) || maximum < 1)
            return;
        var color = SelectedInt(_floatColor);
        try
        {
            var directions = _floatDirection.SelectedItem is ComboBoxItem directionItem &&
                directionItem.Tag is CarpetFloatDirections selectedDirections
                    ? selectedDirections
                    : CarpetFloatDirections.Both;
            _floatRuns = CarpetFloatAnalyzer.Analyze(_document.Grid, color, maximum, directions);
            var horizontal = _floatRuns.Count(run => run.Direction == CarpetFloatDirections.Horizontal);
            var vertical = _floatRuns.Count(run => run.Direction == CarpetFloatDirections.Vertical);
            _floatResult.Text =
                $"Floatهای پیدا شده: {_floatRuns.Count:N0}\n" +
                $"افقی: {horizontal:N0}\n" +
                $"عمودی: {vertical:N0}\n" +
                $"تعداد گره‌های درگیر: {_floatRuns.Sum(run => run.Length):N0}";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("خطا در بررسی Float", exception);
        }
    }

    private void RepairFloats_Click(object sender, RoutedEventArgs e)
    {
        if (_floatRuns.Count == 0)
        {
            _floatResult.Text = "ابتدا Floatها را بررسی کنید.";
            return;
        }
        var replacement = SelectedInt(_floatReplacement);
        var strategy = SelectedEnum<CarpetFloatRepairStrategy>(_floatRepairStrategy);
        if (strategy == CarpetFloatRepairStrategy.ExplicitColor &&
            _floatRuns.Any(run => run.PaletteIndex == replacement))
        {
            _floatResult.Text = "رنگ جایگزین باید با رنگی که Float آن بررسی شده متفاوت باشد.";
            return;
        }

        try
        {
            var result = CarpetFloatAnalyzer.Repair(_document.Grid, _floatRuns,
                new CarpetFloatRepairOptions
                {
                    Strategy = strategy,
                    ReplacementPaletteIndex = replacement,
                    IncludeDiagonalNeighbors = _floatIncludeDiagonals.IsChecked == true
                });
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _floatResult.Text =
                $"{result.ReplacedKnotCount:N0} گره با روش «{strategy}» اصلاح شد. " +
                "نتیجه در نسخهٔ جدید نقشه ثبت شد؛ نقشهٔ ورودی درجا تغییر نکرد.";
            RefreshPaletteControls();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اصلاح Float ناموفق بود", exception);
        }
    }

    private void ApplyCreelMap_Click(object sender, RoutedEventArgs e)
    {
        var assignments = new List<CarpetCreelAssignment>();
        foreach (var row in _creelRows)
        {
            var value = row.CreelNumber.Text.Trim();
            if (value.Length == 0) continue;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var slot) || slot < 1)
            {
                ShowError("شمارهٔ ماسوره نامعتبر است", new ArgumentException("شمارهٔ جایگاه باید عدد صحیح مثبت باشد."));
                return;
            }
            assignments.Add(new CarpetCreelAssignment(row.PaletteIndex, slot));
        }

        if (assignments.Count == 0)
        {
            MessageBox.Show(this, "حداقل برای یک رنگ شمارهٔ ماسوره وارد کنید.", "نقشهٔ ماسوره",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var result = CarpetCreelMap.Apply(_document, assignments);
            _document = result.Document;
            UpdatedDocument = _document;
            _creelRows.Clear();
            _creelRows.AddRange(Enumerable.Range(0, _document.Palette.Count).Select(index =>
                new CarpetCreelAssignmentRow(index, new TextBox { Width = 90, Margin = new Thickness(8, 2, 2, 2) })));
            MessageBox.Show(this,
                $"ترتیب {assignments.Count} رنگ بر اساس جایگاه ماسوره اعمال شد. نقشه، پروفایل نخ و گردش موجودی همراه پالت جابه‌جا شدند.",
                "نقشهٔ ماسوره", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("خطا در نقشهٔ ماسوره", exception);
        }
    }

    private void ApplyPileLoop_Click(object sender, RoutedEventArgs e)
    {
        var source = SelectedInt(_pileSource);
        var foreground = SelectedInt(_pileForeground);
        var background = SelectedInt(_pileBackground);
        if (!TryReadInt(_pileScale, "مقیاس الگو", out var scale) || scale < 1) return;
        if (source == foreground || source == background || foreground == background)
        {
            _pileResult.Text = "رنگ مبدأ، پیش‌زمینه و پس‌زمینه باید متفاوت و به‌درستی انتخاب شوند.";
            return;
        }

        try
        {
            var grid = CarpetPileLoopCombiner.Apply(_document.Grid,
                new CarpetPileLoopDefinition(source, foreground, background,
                    SelectedEnum<CarpetPileLoopPattern>(_pilePattern), scale,
                    _flipAlternateRows.IsChecked == true));
            _document = RebuildDocument(grid, _document.Palette);
            UpdatedDocument = _document;
            _pileResult.Text = "نقشهٔ جدید ساخته شد. نقشهٔ قبلی حفظ شده و تغییر در نسخهٔ جدید ثبت شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("خطا در ترکیب Pile / Loop", exception);
        }
    }

    private void AnalyzeCrossPlanting_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_plantHeight, "ارتفاع قاب", out var height) || height < 1 ||
            !TryReadInt(_maximumFrameColors, "حداکثر رنگ", out var maximum) || maximum < 1 ||
            !TryReadInt(_availablePlantSlots, "تعداد جایگاه‌های Plant", out var plantSlots) || plantSlots < 1)
            return;
        try
        {
            var report = CarpetCrossPlantingAnalyzer.Analyze(_document, height, maximum);
            var plan = CarpetCrossPlantingPlanner.Plan(report, plantSlots);
            var lines = report.Frames.Select(frame =>
                $"قاب {frame.FrameNumber}: ردیف {frame.StartRow} تا {frame.EndRowExclusive - 1}، " +
                $"{frame.Colors.Count} رنگ، {(frame.WithinColorLimit ? "مجاز" : "بیش از حد مجاز")}");
            var assignments = plan.Assignments.Select(item =>
                $"رنگ {item.PaletteIndex} ← Plant {item.PlantSlot}");
            var histogram = CarpetCrossPlantingColorHistogram.Analyze(report);
            var histogramLines = histogram.Colors.Select(item =>
                $"رنگ {item.PaletteIndex}: {item.TotalKnots:N0} گره، " +
                $"{item.FrameCount} قاب، {item.PercentageOfCarpet:P1} از کل، " +
                $"میانگین {item.AverageKnotsPerFrame:N1} گره در قاب‌های دارای رنگ");
            var schedule = CarpetCrossPlantingScheduler.Build(report, plan);
            _lastCrossPlantingCsv = CarpetCrossPlantingCsvExporter.ToCsv(report, histogram, schedule);
            _crossPlantingSourceGrid = _document.Grid;
            var scheduleLines = schedule.Frames.Select(frame =>
                $"قاب {frame.FrameNumber} (ردیف {frame.StartRow}–{frame.EndRowExclusive - 1}): " +
                string.Join(" | ", frame.Colors.Select(item =>
                    $"Plant {item.PlantSlot} ← رنگ {item.PaletteIndex} ({item.KnotCount:N0} گره)")) +
                (frame.FitsAvailablePlantSlots ? "" : " ⚠ خارج از ظرفیت Plant"));
            _crossPlantingResult.Text =
                $"تعداد قاب‌ها: {report.FrameCount}\n" +
                $"قاب‌های بیش از ظرفیت رنگ: {report.FramesOverColorLimit}\n" +
                $"Plant موردنیاز: {plan.RequiredPlantSlots} از {plan.AvailablePlantSlots}؛ " +
                $"{(plan.FitsAvailablePlants ? "در ظرفیت دستگاه" : "بیش از ظرفیت دستگاه")}\n\n" +
                "تخصیص پایدار رنگ به Plant:\n" + string.Join("\n", assignments) +
                "\n\nراهنمای مصرف رنگ (Histogram):\n" + string.Join("\n", histogramLines) +
                "\n\nزمان‌بندی قاب به قاب Plant:\n" + string.Join("\n", scheduleLines) +
                $"\nقاب‌های خارج از ظرفیت Plant: {schedule.FramesOverPlantCapacity}" +
                "\n\nگزارش قاب‌ها:\n" + string.Join("\n", lines);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("خطا در گزارش Cross Planting", exception);
        }
    }

    private void ExportCrossPlantingCsv_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_lastCrossPlantingCsv) || _crossPlantingSourceGrid is null)
        {
            _crossPlantingResult.Text = "ابتدا گزارش Cross Planting را تهیه کنید.";
            return;
        }
        if (!ReferenceEquals(_crossPlantingSourceGrid, _document.Grid))
        {
            _lastCrossPlantingCsv = string.Empty;
            _crossPlantingSourceGrid = null;
            _crossPlantingResult.Text = "نقشه پس از تهیهٔ گزارش تغییر کرده است؛ گزارش را دوباره تهیه کنید.";
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ گزارش تولید Cross Planting",
            Filter = "CSV UTF-8 (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = Path.GetFileNameWithoutExtension(_document.Name) + "-cross-planting.csv"
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, _lastCrossPlantingCsv, new System.Text.UTF8Encoding(true));
            _crossPlantingResult.Text += $"\nگزارش CSV ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ShowError("ذخیرهٔ گزارش Cross Planting ناموفق بود", exception);
        }
    }

    private IReadOnlyList<PaletteColor> _generatedHarmony = Array.Empty<PaletteColor>();

    private void GenerateHarmony_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_harmonyShades, "تعداد سایه", out var shades) || shades is < 1 or > 16)
            return;
        var source = _document.Palette[SelectedInt(_harmonySource)];
        _generatedHarmony = CarpetColorHarmonyGenerator.Generate(source,
            SelectedEnum<CarpetColorHarmonyKind>(_harmonyKind), shades);
        _harmonyResult.Text = string.Join("\n", _generatedHarmony.Select((color, index) =>
            $"{index + 1}. #{color.Red:X2}{color.Green:X2}{color.Blue:X2}  ({color.Red}, {color.Green}, {color.Blue})"));
    }

    private void AppendHarmony_Click(object sender, RoutedEventArgs e)
    {
        if (_generatedHarmony.Count == 0)
        {
            _harmonyResult.Text = "ابتدا پیشنهاد رنگ را بسازید.";
            return;
        }
        var colors = _document.Palette.ToArray().Concat(_generatedHarmony).Distinct().ToArray();
        if (colors.Length > CarpetPalette.MaximumWeavingColorCount)
        {
            _harmonyResult.Text = $"حداکثر {CarpetPalette.MaximumWeavingColorCount} رنگ برای نقشهٔ بافت پشتیبانی می‌شود.";
            return;
        }
        _document = RebuildDocument(_document.Grid, new CarpetPalette(colors));
        UpdatedDocument = _document;
        _harmonyResult.Text += $"\nتعداد رنگ‌های یکتای پالت اکنون {_document.Palette.Count} است.";
        RefreshPaletteControls();
    }

    private void ApplyGradient_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_gradientX, "مختصات X", out var x) ||
            !TryReadInt(_gradientY, "مختصات Y", out var y) ||
            !TryReadInt(_gradientWidth, "عرض محدوده", out var width) ||
            !TryReadInt(_gradientHeight, "ارتفاع محدوده", out var height) ||
            !TryReadInt(_gradientSteps, "تعداد رنگ‌ها", out var steps))
            return;

        try
        {
            var region = new CarpetRegion("Gradient selection", CarpetRegionKind.Custom,
                x, y, width, height, RegionResizePolicy.Independent);
            var result = CarpetGradientGenerator.Apply(_document, region,
                SelectedInt(_gradientStart), SelectedInt(_gradientEnd), steps,
                SelectedEnum<CarpetGradientDirection>(_gradientDirection));
            _document = result.Document;
            UpdatedDocument = _document;
            _gradientResult.Text = $"گرادیان اعمال شد. {result.ChangedKnotCount:N0} گره تغییر کرد و {result.Document.Palette.Count} رنگ در پالت وجود دارد.";
            RefreshPaletteControls();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اعمال گرادیان ناموفق بود", exception);
        }
    }

    private void ApplyMultiStopGradient_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_gradientX, "مختصات X", out var x) ||
            !TryReadInt(_gradientY, "مختصات Y", out var y) ||
            !TryReadInt(_gradientWidth, "عرض محدوده", out var width) ||
            !TryReadInt(_gradientHeight, "ارتفاع محدوده", out var height) ||
            !TryReadInt(_gradientSteps, "تعداد رنگ‌ها", out var steps))
            return;

        try
        {
            var stops = new List<CarpetGradientStop>();
            foreach (var token in _gradientStops.Text.Split(';',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var pair = token.Split(':', StringSplitOptions.TrimEntries);
                if (pair.Length != 2 ||
                    !double.TryParse(pair[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var position) ||
                    !int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var paletteIndex))
                    throw new ArgumentException($"توقف «{token}» معتبر نیست؛ قالب صحیح موقعیت:اندیس‌رنگ است.");
                stops.Add(new CarpetGradientStop(position, paletteIndex));
            }

            var region = new CarpetRegion("Multi-stop gradient selection", CarpetRegionKind.Custom,
                x, y, width, height, RegionResizePolicy.Independent);
            var result = CarpetMultiStopGradient.Apply(_document, region, stops, steps,
                SelectedEnum<CarpetGradientDirection>(_gradientDirection));
            _document = result.Document;
            UpdatedDocument = _document;
            _gradientResult.Text =
                $"گرادیان چندتوقفی با {stops.Count} توقف اعمال شد؛ {result.ChangedKnotCount:N0} گره تغییر کرد و پالت اکنون {_document.Palette.Count} رنگ دارد.";
            RefreshPaletteControls();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اعمال گرادیان چندتوقفی ناموفق بود", exception);
        }
    }

    private void ApplyVintage_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadFiniteDouble(_vintageIntensity, "شدت سپیا", out var intensity) ||
            !TryReadFiniteDouble(_vintageWarmth, "گرمی رنگ", out var warmth) ||
            !TryReadFiniteDouble(_vintageFade, "محو رنگ", out var fade))
            return;

        try
        {
            var result = CarpetVintageEffect.Apply(_document,
                new CarpetVintageOptions(intensity, warmth, fade));
            _document = result.Document;
            UpdatedDocument = _document;
            _vintageResult.Text =
                $"افکت وینتیج اعمال شد. {result.ChangedPaletteColors:N0} رنگ پالت تغییر کرد؛ " +
                $"{result.AffectedKnotCount:N0} گره از این رنگ‌ها استفاده می‌کند. " +
                "اندیس رنگ گره‌ها و پروفایل مواد ثابت ماند.";
            RefreshPaletteControls();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("اعمال افکت وینتیج ناموفق بود", exception);
        }
    }

    private void RemoveSmallSpots_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_smallComponentLimit, "حداکثر اندازهٔ لکه", out var maximum) || maximum < 1)
            return;
        try
        {
            var connectivity = SelectedEnum<CarpetNeighborConnectivity>(_spotConnectivity);
            var result = CarpetMapCleanup.RemoveSmallComponents(_document.Grid, maximum,
                SelectedInt(_cleanupColor), connectivity: connectivity);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text = $"{result.ProcessedComponentCount:N0} لکه حذف شد؛ {result.ChangedKnotCount:N0} گره با رنگ مرزی غالب جایگزین شد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("پاک‌سازی لکه‌ها ناموفق بود", exception);
        }
    }

    private void ApplyNeighborFilter_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadInt(_neighborVotes, "حداقل رأی همسایه", out var votes) || votes is < 1 or > 8)
            return;
        try
        {
            var connectivity = SelectedEnum<CarpetNeighborConnectivity>(_neighborConnectivity);
            var maximumVotes = connectivity == CarpetNeighborConnectivity.FourWay ? 4 : 8;
            if (votes > maximumVotes)
            {
                ShowError("تعداد رأی نامعتبر است", new ArgumentException($"برای این نوع همسایگی حداکثر {maximumVotes} رأی مجاز است."));
                return;
            }
            var result = CarpetMapCleanup.ApplyNeighborFilter(_document.Grid, votes,
                SelectedInt(_cleanupColor), connectivity: connectivity);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text = $"فیلتر همسایگی {result.ChangedKnotCount:N0} گره را با رنگ غالب اطراف جایگزین کرد.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("فیلتر همسایگی ناموفق بود", exception);
        }
    }

    private void DetectEdges_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadDouble(_edgeThreshold, "حداقل اختلاف رنگ", out var threshold)) return;
        try
        {
            var result = CarpetEdgeDetector.Detect(_document, threshold,
                SelectedInt(_edgeColor), SelectedInt(_edgeBackground),
                _edgeDiagonals.IsChecked == true);
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _cleanupResult.Text =
                $"لبه‌های شناسایی‌شده: {result.EdgeKnotCount:N0} گره\n" +
                $"آستانهٔ Delta E: {threshold:0.##}\n" +
                "خروجی به‌صورت نقشهٔ اندیس‌دار دودویی ساخته شد؛ سند ورودی دست‌نخورده باقی می‌ماند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("تشخیص لبه ناموفق بود", exception);
        }
    }

    private void DetectPaperColor_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryReadDouble(_paperCoverage, "حداقل نسبت پوشش خط", out var coverage))
                return;
            var directions = SelectedEnum<CarpetPaperGridDirections>(_paperDirection);
            var candidates = CarpetPointPaperRemover.DetectPaperColors(
                _document.Grid, _document.Palette.Count, coverage, directions);
            if (candidates.Count == 0)
            {
                _paperRemovalResult.Text = "رنگی با الگوی سطر/ستون کاغذی پیدا نشد. آستانه یا جهت بررسی را تغییر دهید.";
                return;
            }

            var best = candidates[0];
            _paperColor.SelectedIndex = best.PaletteIndex;
            _paperRemovalResult.Text =
                $"رنگ پیشنهادی کاغذ: اندیس {best.PaletteIndex}، امتیاز پوشش {best.Score:P1}، " +
                $"سطرهای افقی: {best.HorizontalLineCount:N0}، ستون‌های عمودی: {best.VerticalLineCount:N0}. " +
                "رنگ فقط پیشنهاد شده است؛ برای حذف، دکمهٔ جداگانه را بزنید.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OperationCanceledException)
        {
            ShowError("تشخیص رنگ کاغذ ناموفق بود", exception);
        }
    }

    private void RemovePaperGrid_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadDouble(_paperCoverage, "حداقل نسبت پوشش", out var coverage) ||
            coverage > 1 ||
            !TryReadInt(_paperSearchRadius, "شعاع جست‌وجو", out var radius) ||
            radius < 1)
        {
            _paperRemovalResult.Text = "نسبت پوشش باید بیشتر از صفر و حداکثر ۱ باشد و شعاع جست‌وجو باید مثبت باشد.";
            return;
        }

        try
        {
            var result = CarpetPointPaperRemover.Remove(_document.Grid,
                new CarpetPointPaperRemovalOptions
                {
                    PaperPaletteIndex = SelectedInt(_paperColor),
                    MinimumLineCoverageRatio = coverage,
                    MaximumSearchRadius = radius,
                    Directions = SelectedEnum<CarpetPaperGridDirections>(_paperDirection)
                });
            _document = RebuildDocument(result.Grid, _document.Palette);
            UpdatedDocument = _document;
            _paperRemovalResult.Text =
                $"سطرهای شناسایی‌شده: {string.Join(", ", result.DetectedHorizontalRows)}\n" +
                $"ستون‌های شناسایی‌شده: {string.Join(", ", result.DetectedVerticalColumns)}\n" +
                $"گره‌های جایگزین‌شده: {result.ChangedKnotCount:N0}\n" +
                "نقشهٔ اصلی قبل از اجرای این ابزار در حافظهٔ سند قبلی محفوظ بود.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("حذف کاغذ شطرنجی ناموفق بود", exception);
        }
    }

    private void CorrectPerspective_Click(object sender, RoutedEventArgs e)
    {
        if (!TryReadCoordinate(_perspectiveTlX, "گوشهٔ بالا-چپ X", out var tlx) ||
            !TryReadCoordinate(_perspectiveTlY, "گوشهٔ بالا-چپ Y", out var tly) ||
            !TryReadCoordinate(_perspectiveTrX, "گوشهٔ بالا-راست X", out var trx) ||
            !TryReadCoordinate(_perspectiveTrY, "گوشهٔ بالا-راست Y", out var tryValue) ||
            !TryReadCoordinate(_perspectiveBrX, "گوشهٔ پایین-راست X", out var brx) ||
            !TryReadCoordinate(_perspectiveBrY, "گوشهٔ پایین-راست Y", out var bry) ||
            !TryReadCoordinate(_perspectiveBlX, "گوشهٔ پایین-چپ X", out var blx) ||
            !TryReadCoordinate(_perspectiveBlY, "گوشهٔ پایین-چپ Y", out var bly) ||
            !TryReadInt(_perspectiveWidth, "عرض خروجی", out var width) ||
            !TryReadInt(_perspectiveHeight, "ارتفاع خروجی", out var height))
            return;

        if (width < 1 || height < 1)
        {
            _perspectiveResult.Text = "ابعاد خروجی باید بزرگ‌تر از صفر باشند.";
            return;
        }

        try
        {
            var corners = new CarpetPerspectiveCorners(
                new CarpetVectorPoint(tlx, tly),
                new CarpetVectorPoint(trx, tryValue),
                new CarpetVectorPoint(brx, bry),
                new CarpetVectorPoint(blx, bly));
            var corrected = CarpetPerspectiveCorrector.Correct(_document, corners, width, height);
            _document = corrected;
            UpdatedDocument = corrected;
            _perspectiveResult.Text =
                $"اصلاح پرسپکتیو انجام شد. ابعاد خروجی: {width:N0} × {height:N0} گره.\n" +
                $"تراکم جدید: افقی {corrected.Density.Horizontal:N2} و عمودی {corrected.Density.Vertical:N2} گره در ۷ سانتی‌متر.\n" +
                "اندیس رنگ‌ها حفظ شده و مناطق معنایی داخل تصویر به خروجی نگاشت شده‌اند.";
            _gradientWidth.Text = width.ToString(CultureInfo.InvariantCulture);
            _gradientHeight.Text = height.ToString(CultureInfo.InvariantCulture);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            ShowError("اصلاح پرسپکتیو ناموفق بود", exception);
        }
    }

    private static bool TryReadCoordinate(TextBox box, string label, out double value)
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value) && value >= 0)
            return true;
        MessageBox.Show($"مختصات «{label}» باید عددی محدود و صفر یا مثبت باشد (با نقطه برای اعشار).",
            "مختصات نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private void ImportPalette_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب فایل پالت Booria",
            Filter = "Booria palette (*.pal)|*.pal|Text files (*.txt)|*.txt|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var imported = CarpetPaletteFileParser.ParseBooriaText(File.ReadAllText(dialog.FileName));
            _importedPalette = imported;
            _interopResult.Text = $"{imported.Count} رنگ از فایل PAL بارگذاری شد. می‌توانید رنگ‌ها را به پالت فعلی اضافه کنید یا کل طراحی را با تطبیق سراسری به این پالت منتقل کنید.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or ArgumentException or InvalidOperationException)
        {
            ShowError("ورود پالت ناموفق بود", exception);
        }
    }

    private void AppendImportedPalette_Click(object sender, RoutedEventArgs e)
    {
        if (_importedPalette is null)
        {
            _interopResult.Text = "ابتدا یک فایل PAL بارگذاری کنید.";
            return;
        }
        try
        {
            var merged = _document.Palette.ToArray()
                .Concat(_importedPalette.ToArray()).Distinct().ToArray();
            if (merged.Length > CarpetPalette.MaximumWeavingColorCount)
                throw new InvalidOperationException(
                    $"افزودن این پالت تعداد رنگ‌ها را از حد مجاز {CarpetPalette.MaximumWeavingColorCount} بیشتر می‌کند.");
            _document = RebuildDocument(_document.Grid, new CarpetPalette(merged));
            UpdatedDocument = _document;
            RefreshPaletteControls();
            _interopResult.Text = $"{_importedPalette.Count} رنگ بررسی شد؛ پالت فعلی {_document.Palette.Count} رنگ یکتا دارد. اندیس‌های رنگ قبلی جابه‌جا نشدند.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("افزودن رنگ‌های پالت ناموفق بود", exception);
        }
    }

    private void ApplyImportedPalette_Click(object sender, RoutedEventArgs e)
    {
        if (_importedPalette is null)
        {
            _interopResult.Text = "ابتدا یک فایل PAL بارگذاری کنید.";
            return;
        }
        try
        {
            var result = CarpetPaletteTransfer.Apply(_document, _importedPalette);
            _document = result.Document;
            UpdatedDocument = _document;
            _interopResult.Text =
                $"انتقال پالت با تطبیق سراسری CIE Lab انجام شد.\n" +
                $"میانگین اختلاف رنگ ΔE76: {result.AverageDeltaE76:N2}\n" +
                $"بیشترین اختلاف رنگ ΔE76: {result.MaximumDeltaE76:N2}\n" +
                "همهٔ گره‌ها، پروفایل نخ و سوابق موجودی با نگاشت یک‌به‌یک جابه‌جا شدند.";
            RefreshPaletteControls();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            ShowError("انتقال پالت ناموفق بود", exception);
        }
    }

    private void ExportPalette_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ پالت Booria",
            Filter = "Booria palette (*.pal)|*.pal",
            DefaultExt = ".pal",
            AddExtension = true,
            FileName = Path.GetFileNameWithoutExtension(_document.Name) + ".pal"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, CarpetPaletteFileParser.ToBooriaText(_document.Palette),
                new System.Text.UTF8Encoding(false));
            _interopResult.Text = $"پالت با {_document.Palette.Count} رنگ ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("ذخیرهٔ پالت ناموفق بود", exception);
        }
    }

    private void ImportColorDictionary_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب فرهنگ رنگ Booria",
            Filter = "Booria color dictionary (*.bcd)|*.bcd|Text files (*.txt)|*.txt|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            _colorDictionary = CarpetColorDictionary.ParseBooriaText(File.ReadAllText(dialog.FileName));
            _interopResult.Text = $"فرهنگ رنگ بارگذاری شد: {_colorDictionary.Entries.Count} نام رنگ.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
        {
            ShowError("بارگذاری فرهنگ رنگ ناموفق بود", exception);
        }
    }

    private void MatchColorDictionary_Click(object sender, RoutedEventArgs e)
    {
        if (_colorDictionary is null)
        {
            _interopResult.Text = "ابتدا فایل فرهنگ رنگ BCD را بارگذاری کنید.";
            return;
        }
        var matches = Enumerable.Range(0, _document.Palette.Count).Select(index =>
        {
            var color = _document.Palette[index];
            var match = _colorDictionary.FindNearest(color);
            return $"{index}: #{color.Red:X2}{color.Green:X2}{color.Blue:X2}  ←  {match.Name}";
        });
        _interopResult.Text = string.Join("\n", matches);
    }

    private void ExportColorDictionary_Click(object sender, RoutedEventArgs e)
    {
        if (_colorDictionary is null)
        {
            _interopResult.Text = "ابتدا یک فرهنگ رنگ BCD را بارگذاری کنید.";
            return;
        }
        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ فرهنگ رنگ Booria",
            Filter = "Booria color dictionary (*.bcd)|*.bcd",
            DefaultExt = ".bcd",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, _colorDictionary.ToBooriaText(),
                new System.Text.UTF8Encoding(false));
            _interopResult.Text = $"فرهنگ رنگ با {_colorDictionary.Entries.Count} نام ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            ShowError("ذخیرهٔ فرهنگ رنگ ناموفق بود", exception);
        }
    }

    private void ExportBorderMetadata_Click(object sender, RoutedEventArgs e)
    {
        if (_borderTemplate is null)
        {
            _interopResult.Text = "ابتدا یک فایل BRD را بخوانید.";
            return;
        }
        var dialog = new SaveFileDialog
        {
            Title = "ذخیرهٔ فرادادهٔ حاشیه Booria",
            Filter = "Booria border metadata (*.brd)|*.brd",
            DefaultExt = ".brd",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, CarpetBorderTemplateReader.ToBooriaText(_borderTemplate),
                new System.Text.UTF8Encoding(false));
            _interopResult.Text = $"فرادادهٔ {_borderTemplate.Entries.Count} جزء حاشیه ذخیره شد: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("ذخیرهٔ فرادادهٔ حاشیه ناموفق بود", exception);
        }
    }

    private void ReadBorderMetadata_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "انتخاب فایل فرادادهٔ حاشیه Booria",
            Filter = "Booria border metadata (*.brd)|*.brd|Text files (*.txt)|*.txt|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var template = CarpetBorderTemplateReader.ParseBooriaText(File.ReadAllText(dialog.FileName));
            _borderTemplate = template;
            _interopResult.Text = $"اجزای حاشیه: {template.Entries.Count}\n" +
                string.Join("\n", template.Entries.Select((entry, index) =>
                    $"{index}: رنگ {entry.ColorIndex}، اندازه {entry.Width}×{entry.Height}، فاصله {entry.Rest}، شفافیت {(entry.TransparencyEnabled ? "روشن" : "خاموش")}")) +
                "\nاین فایل فقط فراداده است و تصویر اصلی نقش را دربر ندارد.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
        {
            ShowError("خواندن فایل حاشیه ناموفق بود", exception);
        }
    }

    private CarpetDocument RebuildDocument(KnotGrid grid, CarpetPalette palette) =>
        new(_document.Name, grid, palette, _document.Density,
            _document.Regions, _document.YarnProfiles, _document.YarnStockMovements);

    private static TabItem Tab(string header, UIElement content) =>
        new() { Header = header, Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };

    private static StackPanel NewPanel() => new()
    {
        Margin = new Thickness(14),
        Orientation = Orientation.Vertical
    };

    private static void AddHeading(Panel panel, string text) =>
        panel.Children.Add(new TextBlock
        {
            Text = text,
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
            Margin = new Thickness(0, 0, 0, 8)
        });

    private static void AddNote(Panel panel, string text) =>
        panel.Children.Add(new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(Color.FromRgb(190, 201, 214)),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        });

    private static StackPanel Field(string title, Control control)
    {
        control.Margin = new Thickness(0, 3, 0, 8);
        control.MinHeight = 28;
        control.MaxWidth = 480;
        return new StackPanel
        {
            Children =
            {
                new TextBlock
                {
                    Text = title,
                    Foreground = new SolidColorBrush(Color.FromRgb(190, 201, 214)),
                    Margin = new Thickness(0, 2, 0, 1)
                },
                control
            }
        };
    }

    private static Border ResultCard(TextBlock text, string title)
    {
        text.Margin = new Thickness(2);
        text.Foreground = Brushes.White;
        return new Border
        {
            BorderBrush = new SolidColorBrush(Color.FromRgb(61, 82, 105)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10),
            Margin = new Thickness(0, 10, 0, 0),
            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = title,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(Color.FromRgb(240, 199, 119)),
                        Margin = new Thickness(0, 0, 0, 6)
                    },
                    text
                }
            }
        };
    }

    private static Button CreateButton(string label, RoutedEventHandler handler)
    {
        var button = new Button
        {
            Content = label,
            Padding = new Thickness(12, 7, 12, 7),
            Margin = new Thickness(3),
            MinWidth = 110
        };
        button.Click += handler;
        return button;
    }

    private static void AddEnumItems<T>(ComboBox combo, IEnumerable<(string Label, T Value)> values)
        where T : struct, Enum
    {
        combo.Items.Clear();
        foreach (var value in values)
            combo.Items.Add(new ComboBoxItem { Content = value.Label, Tag = value.Value });
        if (combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    private static T SelectedEnum<T>(ComboBox combo) where T : struct, Enum =>
        combo.SelectedItem is ComboBoxItem { Tag: T value } ? value : default;

    private static int SelectedInt(ComboBox combo) =>
        combo.SelectedItem is ComboBoxItem { Tag: int value } ? value : 0;

    private static bool TryReadInt(TextBox box, string label, out int value)
    {
        if (int.TryParse(box.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return true;
        MessageBox.Show($"مقدار «{label}» باید عدد صحیح باشد.", "ورودی نامعتبر",
            MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private static bool TryReadFiniteDouble(TextBox box, string label, out double value)
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value))
            return true;
        MessageBox.Show($"مقدار «{label}» باید یک عدد محدود باشد (با نقطه برای اعشار).",
            "ورودی نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private static bool TryReadNonNegativeDouble(TextBox box, string label, out double value)
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value) && value >= 0)
            return true;
        MessageBox.Show($"مقدار «{label}» باید صفر یا مثبت باشد (با نقطه برای اعشار).",
            "ورودی نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private static bool TryReadDouble(TextBox box, string label, out double value)
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value) && value > 0)
            return true;
        MessageBox.Show($"مقدار «{label}» باید عددی بزرگ‌تر از صفر باشد (با نقطه برای اعشار).",
            "ورودی نامعتبر", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private void ShowError(string title, Exception exception) =>
        MessageBox.Show(this, exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    private sealed record CarpetCreelAssignmentRow(int PaletteIndex, TextBox CreelNumber);
}
