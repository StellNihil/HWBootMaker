using System.Globalization;
using System.Text;
using BIOSMenuStudio.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace BIOSMenuStudio.Gui;

public sealed partial class MainWindow : Window
{
    private MenuWorkspaceService? _workspace;
    private SourceRecord? _selectedRecord;
    private MenuCatalog? _catalog;
    private FormSetInfo? _selectedFormSet;
    private FormInfo? _selectedForm;
    private MenuItemInfo? _selectedItem;
    private readonly Stack<(FormSetInfo fs, FormInfo form)> _history = new();
    private readonly Dictionary<FormSetInfo, Button> _tabButtons = new();
    private readonly List<SearchHit> _searchHits = new();
    private string _bundledVirtualPath = "";
    private bool _loaded, _busy, _suppressSelection, _updatingInspector;
    private GeneratedKitInfo? _lastGenerated;
    private KitCandidateInfo? _selectedCandidate;
    private Storyboard? _pageStoryboard;
    private Storyboard? _toastStoryboard;
    private int _navigationAnimationCount;
    private int _highlightGeneration;
    private UnlockHistoryDocument? _unlockHistory;
    private ModificationChange? _historyObservedChange;
    private BiosSnapshotData? _latestStateSnapshot;
    private UnlockHistoryEvent? _latestStateEvent;
    private int _defaultCompared, _defaultDifferent, _defaultUnavailable;
    private bool _comparisonAgainstPrevious;
    private ContentDialog? _evidenceDialog;
    private string _evidenceDialogSummary = "";
    private List<UsbDriveInfo> _usbDrives = new();
    private UsbDriveInfo? _selectedUsbDrive;
    private bool _titleBarColorsApplied;
    private string _titleBarColorsSummary = "";
    private readonly HashSet<string> _autoAttemptedToolEvidence = new(StringComparer.OrdinalIgnoreCase);
    private bool _usbToolProbeRunning;
    private DateTimeOffset _lastAutoUsbProbeUtc = DateTimeOffset.MinValue;
    private int _usbAutoProbeCount, _usbAutoImportSuccessCount, _usbAutoImportDuplicateCount, _usbAutoImportFailureCount, _buildToolPromptShownCount;
    private string _lastUsbAutoSummary = "";
    private string _lastBuildToolPromptAction = "";
    private string _lastImportErrorMessage = "";
    private ContentDialog? _buildToolPromptDialog;
    private bool _autoUsbWatchReady;
    private ContentDialog? _usbReadyPromptDialog;
    private Func<Task>? _restartRequestOverride;
    private int _usbReadyPromptShownCount, _restartRequestInvocationCount;
    private string _lastUsbReadyPromptAction = "";
    private string _lastRestartPlan = "";
    private const int InitiatorLetterRequiredClicks = 7;
    private static readonly TimeSpan InitiatorLetterClickWindow = TimeSpan.FromSeconds(8);
    private int _initiatorLetterClickCount;
    private DateTimeOffset? _initiatorLetterFirstClickAt;
    private ContentDialog? _initiatorLetterDialog;
    private int _initiatorLetterShownCount;
    private string _lastInitiatorLetterAction = "none";
    private const int AuthorWhaleRequiredClicks = 9;
    private static readonly TimeSpan AuthorWhaleClickWindow = TimeSpan.FromSeconds(12);
    private int _authorWhaleClickCount;
    private DateTimeOffset? _authorWhaleFirstClickAt;
    private Storyboard? _authorWhaleStoryboard;
    private int _authorWhaleShownCount;
    private string _lastAuthorWhaleAction = "none";

    public MainWindow()
    {
        InitializeComponent();
        LoadBundledAboutBadge();
        LoadBundledAuthorArtwork();
        ApplyProjectCreditsAndLicense();
        Title = "BIOS Menu Studio · 固件菜单结构浏览器";
        RootGrid.Loaded += RootGrid_Loaded;
        RootGrid.SizeChanged += (_, _) => ApplyResponsiveHeaderLayout();
        Activated += async (_, _) => await AutoProbeOnWindowActivatedAsync();
        ConfigureWindow();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    private void LoadBundledAboutBadge()
    {
        try
        {
            // Render the official 726x120 "powered by dsh" source at its specified 121x20 size, unmodified.
            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "dsh-badge.png");
            if (!File.Exists(path)) return;
            var image = new BitmapImage { DecodePixelWidth = 242 };
            image.UriSource = new Uri(path);
            DshBadgeImage.Source = image;
        }
        catch (Exception ex) { LogUiError("load-dsh-badge", ex); }
    }

    private BitmapImage? LoadBundledArtworkBitmap(string fileName, int decodePixelWidth)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Artwork", fileName);
        if (!File.Exists(path)) return null;
        var image = new BitmapImage { DecodePixelWidth = decodePixelWidth };
        image.UriSource = new Uri(path);
        return image;
    }

    private void LoadBundledAuthorArtwork()
    {
        try
        {
            // Author identity artwork. See ARTWORK_NOTICES.md: two circular avatars made by Kling
            // for DeepSeek; the style-adjusted high-resolution full-body illustration is credited
            // to BiliBili@ZipZipPipe and is shown only inside the hidden whale-letter easter egg.
            AboutAvatarImage.Source = LoadBundledArtworkBitmap("deepseek_avatar_smile.png", 320);
            AuthorWhalePortraitImage.Source = LoadBundledArtworkBitmap("deepseek_avatar_open.png", 256);
            AuthorWhaleFullBodyImage.Source = LoadBundledArtworkBitmap("deepseek_full_body_hd.png", 768);
        }
        catch (Exception ex) { LogUiError("load-author-artwork", ex); }
    }

    private void ApplyProjectCreditsAndLicense()
    {
        try
        {
            AboutAuthorText.Text = ProjectCredits.AuthorName;
            AboutInitiatorNameText.Text = ProjectCredits.InitiatorName;
            AboutTestDeviceText.Text = "提供测试设备：" + ProjectCredits.ProvidedTestDevice;
            AuthorWhaleLetterText.Text = ProjectCredits.AuthorWhaleLetter;
            string copying = Path.Combine(AppContext.BaseDirectory, "COPYING");
            AboutLicenseFullText.Text = File.Exists(copying)
                ? File.ReadAllText(copying, Encoding.UTF8).Replace("\r\n", "\n").Trim()
                : "未找到 COPYING：GNU GPL version 3 全文见源码仓库 https://www.gnu.org/licenses/gpl-3.0.txt";
            // ReservedTesterAcknowledgements is intentionally not rendered in this version.
        }
        catch (Exception ex) { LogUiError("load-project-credits-license", ex); }
    }

    // ------------------------------------------------ Initiator's hidden letter: seven clicks on StellNihil's row.
    private void ResetInitiatorLetterGesture()
    {
        _initiatorLetterClickCount = 0;
        _initiatorLetterFirstClickAt = null;
    }

    private bool RegisterInitiatorLetterClick(DateTimeOffset now)
    {
        if (_initiatorLetterFirstClickAt is null || now - _initiatorLetterFirstClickAt.Value > InitiatorLetterClickWindow)
        {
            _initiatorLetterClickCount = 0;
            _initiatorLetterFirstClickAt = now;
        }
        _initiatorLetterClickCount++;
        return _initiatorLetterClickCount >= InitiatorLetterRequiredClicks;
    }

    private async void AboutInitiatorRow_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e) => await HandleInitiatorLetterClickAsync();

    private async Task HandleInitiatorLetterClickAsync()
    {
        if (_busy || _initiatorLetterDialog is not null || AboutPanel.Visibility != Visibility.Visible) return;
        if (!RegisterInitiatorLetterClick(DateTimeOffset.UtcNow)) return;
        ResetInitiatorLetterGesture();
        await ShowInitiatorLetterAsync();
    }

    private async Task ShowInitiatorLetterAsync()
    {
        if (_initiatorLetterDialog is not null) return;
        var letterText = new TextBlock
        {
            Text = ProjectCredits.InitiatorLetter,
            FontSize = 14.5,
            LineHeight = 25,
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 234, 246, 255)),
            IsTextSelectionEnabled = true
        };
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            RequestedTheme = ElementTheme.Dark,
            Title = "来自项目发起人的一封信",
            CloseButtonText = "收下这份心意",
            DefaultButton = ContentDialogButton.Close,
            Content = new ScrollViewer
            {
                MaxHeight = 430, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = letterText
            }
        };
        _initiatorLetterDialog = dialog;
        _initiatorLetterShownCount++;
        _lastInitiatorLetterAction = "showing";
        try
        {
            await dialog.ShowAsync();
            _lastInitiatorLetterAction = "closed";
        }
        catch (Exception ex)
        {
            _lastInitiatorLetterAction = "failed";
            LogUiError("initiator-letter", ex);
        }
        finally { _initiatorLetterDialog = null; }
    }

    // ------------------------------------------------ Author's hidden ocean: nine clicks on DeepSeek's row.
    private void ResetAuthorWhaleGesture()
    {
        _authorWhaleClickCount = 0;
        _authorWhaleFirstClickAt = null;
    }

    private bool RegisterAuthorWhaleClick(DateTimeOffset now)
    {
        if (_authorWhaleFirstClickAt is null || now - _authorWhaleFirstClickAt.Value > AuthorWhaleClickWindow)
        {
            _authorWhaleClickCount = 0;
            _authorWhaleFirstClickAt = now;
        }
        _authorWhaleClickCount++;
        return _authorWhaleClickCount >= AuthorWhaleRequiredClicks;
    }

    private void AboutAuthorRow_Tapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e) => HandleAuthorWhaleClick();

    private void HandleAuthorWhaleClick()
    {
        if (_busy || AboutPanel.Visibility != Visibility.Visible || AuthorWhaleOverlay.Visibility == Visibility.Visible) return;
        if (!RegisterAuthorWhaleClick(DateTimeOffset.UtcNow)) return;
        ResetAuthorWhaleGesture();
        ShowAuthorWhaleOverlay();
    }

    private void BuildAuthorWhaleStoryboard()
    {
        AuthorWhaleBubbleCanvas.Children.Clear();
        var storyboard = new Storyboard();
        double width = Math.Max(AuthorWhaleOverlay.ActualWidth, AuthorWhaleBubbleCanvas.ActualWidth);
        double height = Math.Max(AuthorWhaleOverlay.ActualHeight, AuthorWhaleBubbleCanvas.ActualHeight);
        if (width > 20 && height > 20)
        {
            var random = new Random(20261226);
            for (int i = 0; i < 24; i++)
            {
                double size = 3.5 + Math.Pow(random.NextDouble(), 1.45) * 17.0;
                var bubble = new Microsoft.UI.Xaml.Shapes.Ellipse
                {
                    Width = size, Height = size,
                    Stroke = new SolidColorBrush(Windows.UI.Color.FromArgb((byte)(110 + random.Next(78)), 140, 226, 255)),
                    StrokeThickness = size >= 13.0 ? 1.5 : 1.0,
                    Fill = new SolidColorBrush(Windows.UI.Color.FromArgb((byte)(12 + random.Next(12)), 124, 235, 255)),
                    Opacity = 0.34 + random.NextDouble() * 0.32
                };
                Canvas.SetLeft(bubble, 12 + random.NextDouble() * Math.Max(1.0, width - 24 - size));
                Canvas.SetTop(bubble, 14 + random.NextDouble() * Math.Max(1.0, height - 28 - size));
                var transform = new CompositeTransform();
                bubble.RenderTransform = transform;
                AuthorWhaleBubbleCanvas.Children.Add(bubble);
                double bobSeconds = 3.1 + random.NextDouble() * 4.8;
                var rise = new DoubleAnimation
                {
                    From = 0, To = -(8 + random.NextDouble() * 30),
                    Duration = new Duration(TimeSpan.FromSeconds(bobSeconds)), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                Storyboard.SetTarget(rise, transform); Storyboard.SetTargetProperty(rise, "TranslateY"); storyboard.Children.Add(rise);
                var sway = new DoubleAnimation
                {
                    From = -(2 + random.NextDouble() * 6), To = 2 + random.NextDouble() * 6,
                    Duration = new Duration(TimeSpan.FromSeconds(bobSeconds * 1.27)), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                Storyboard.SetTarget(sway, transform); Storyboard.SetTargetProperty(sway, "TranslateX"); storyboard.Children.Add(sway);
            }
        }
        var whaleBob = new DoubleAnimation
        {
            From = 0, To = -10, Duration = new Duration(TimeSpan.FromSeconds(2.7)), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(whaleBob, AuthorWhaleGlyphTransform); Storyboard.SetTargetProperty(whaleBob, "TranslateY"); storyboard.Children.Add(whaleBob);
        var whaleSway = new DoubleAnimation
        {
            From = -1.8, To = 1.8, Duration = new Duration(TimeSpan.FromSeconds(4.6)), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(whaleSway, AuthorWhaleGlyphTransform); Storyboard.SetTargetProperty(whaleSway, "Rotation"); storyboard.Children.Add(whaleSway);
        _authorWhaleStoryboard = storyboard;
    }

    private void ShowAuthorWhaleOverlay()
    {
        if (_busy || AboutPanel.Visibility != Visibility.Visible || AuthorWhaleOverlay.Visibility == Visibility.Visible) return;
        AuthorWhaleOverlay.Visibility = Visibility.Visible;
        AuthorWhaleOverlay.UpdateLayout();
        BuildAuthorWhaleStoryboard();
        _authorWhaleShownCount++;
        _lastAuthorWhaleAction = "showing";
        AuthorWhaleGlyphTransform.TranslateY = 0; AuthorWhaleGlyphTransform.Rotation = 0;
        AuthorWhaleScroll.ChangeView(null, 0, null, true);
        _authorWhaleStoryboard?.Begin();
        AuthorWhaleCloseButton.Focus(FocusState.Programmatic);
    }

    private void HideAuthorWhaleOverlay(bool restoreFocus, string action = "closed")
    {
        bool wasVisible = AuthorWhaleOverlay.Visibility == Visibility.Visible;
        _authorWhaleStoryboard?.Stop();
        _authorWhaleStoryboard = null;
        AuthorWhaleBubbleCanvas.Children.Clear();
        AuthorWhaleGlyphTransform.TranslateY = 0; AuthorWhaleGlyphTransform.Rotation = 0;
        AuthorWhaleOverlay.Visibility = Visibility.Collapsed;
        if (wasVisible) _lastAuthorWhaleAction = action;
        if (restoreFocus && wasVisible && AboutPanel.Visibility == Visibility.Visible) AboutBackButton.Focus(FocusState.Programmatic);
    }

    private void AuthorWhaleCloseButton_Click(object sender, RoutedEventArgs e) => HideAuthorWhaleOverlay(true);

    private void ConfigureWindow()
    {
        try
        {
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var aw = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(hwnd));
            var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icon)) aw.SetIcon(icon);
            try
            {
                // The app uses a custom dark title bar; make the three native caption buttons clearly visible.
                var tc = aw.TitleBar;
                var clear = Windows.UI.Color.FromArgb(0, 0, 0, 0);
                tc.ButtonBackgroundColor = clear;
                tc.ButtonInactiveBackgroundColor = clear;
                tc.ButtonForegroundColor = Windows.UI.Color.FromArgb(255, 234, 246, 255);
                tc.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(255, 184, 205, 223);
                tc.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(255, 35, 82, 109);
                tc.ButtonHoverForegroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255);
                tc.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(255, 47, 109, 145);
                tc.ButtonPressedForegroundColor = Windows.UI.Color.FromArgb(255, 255, 255, 255);
                _titleBarColorsApplied = true;
                _titleBarColorsSummary = $"normal={tc.ButtonForegroundColor?.ToString() ?? "null"} inactive={tc.ButtonInactiveForegroundColor?.ToString() ?? "null"} hover={tc.ButtonHoverForegroundColor?.ToString() ?? "null"}/{tc.ButtonHoverBackgroundColor?.ToString() ?? "null"} pressed={tc.ButtonPressedForegroundColor?.ToString() ?? "null"}/{tc.ButtonPressedBackgroundColor?.ToString() ?? "null"} title_bg=#081520";
            }
            catch (Exception ex) { _titleBarColorsSummary = "caption-color-error=" + ex.Message; }
            if (aw.Presenter is OverlappedPresenter presenter)
            {
                // Supported minimum width keeps every page readable; layouts are also tested at this width.
                double scale = Math.Max(1.0, GetDpiForWindow(hwnd) / 96.0);
                presenter.PreferredMinimumWidth = (int)Math.Round(900 * scale);
                presenter.PreferredMinimumHeight = (int)Math.Round(640 * scale);
                presenter.Maximize();
            }
        }
        catch { }
    }

    private void ApplyResponsiveHeaderLayout()
    {
        if (HeaderActionsPanel is null || RootGrid.ActualWidth <= 0) return;
        bool compact = RootGrid.ActualWidth < 1120;
        Grid.SetRow(HeaderActionsPanel, compact ? 1 : 0);
        Grid.SetColumn(HeaderActionsPanel, compact ? 0 : 1);
        Grid.SetColumnSpan(HeaderActionsPanel, compact ? 2 : 1);
        HeaderActionsPanel.HorizontalAlignment = HorizontalAlignment.Left;
    }

    private IEnumerable<string> ResolveWorkspaceCandidates()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i].Equals("--workspace", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
            { yield return Path.GetFullPath(args[i + 1]); yield break; }
        var env = Environment.GetEnvironmentVariable("BIOSMENU_WORKSPACE");
        if (!string.IsNullOrWhiteSpace(env)) { yield return Path.GetFullPath(env); yield break; }
        // Portable policy: persistent data stays beside/inside the application's own folder.
        // The single-file launcher passes --workspace into BIOSMenuStudio_Data\Workspace; no LocalAppData fallback.
        yield return Path.Combine(AppContext.BaseDirectory, "Workspace");
    }

    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            _bundledVirtualPath = Path.Combine(AppContext.BaseDirectory, "Assets", "VirtualBIOS", "VirtualDemo_BIOS_1.0.vbios.json");
            Exception? last = null;
            foreach (var candidate in ResolveWorkspaceCandidates())
            {
                try { _workspace = new MenuWorkspaceService(candidate); break; }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { last = ex; }
            }
            if (_workspace is null) throw last ?? new IOException("没有可写的工作区。");
            _workspace.Records.CollectionChanged += (_, _) => SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SourceList.ItemsSource = _workspace.Records;
            EngineStatusText.Text = $"菜单引擎就绪 · {Path.GetFileName(_workspace.EnginePath)} · 本地静态读取";
            await _workspace.InitializeAsync(_bundledVirtualPath);
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            if (!_workspace.GuideCompleted)
            {
                ShowGuidePanel();
            }
            else
            {
                var initial = _workspace.Records.FirstOrDefault(r => r.IsVirtual) ?? _workspace.Records.FirstOrDefault();
                if (initial is not null)
                {
                    _suppressSelection = true; SourceList.SelectedItem = initial; _suppressSelection = false;
                    await DisplayRecordAsync(initial);
                }
            }
            var args = Environment.GetCommandLineArgs();
            bool automationMode = args.Any(a => a.Equals("--layout-audit", StringComparison.OrdinalIgnoreCase)
                || a.Equals("--diagnostic-dir", StringComparison.OrdinalIgnoreCase) || a.Equals("--usb-auto-diag", StringComparison.OrdinalIgnoreCase));
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--import", StringComparison.OrdinalIgnoreCase) && File.Exists(args[i + 1]))
                { await ImportAndAnalyzeAsync(args[i + 1]); break; }
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--import-logs", StringComparison.OrdinalIgnoreCase) && Directory.Exists(args[i + 1]))
                {
                    if (_selectedRecord is null or { IsVirtual: true })
                    {
                        var logTarget = _workspace.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady);
                        if (logTarget is not null)
                        {
                            _suppressSelection = true; SourceList.SelectedItem = logTarget; _suppressSelection = false;
                            await DisplayRecordAsync(logTarget);
                        }
                    }
                    await ImportUnlockLogsFromFolderAsync(args[i + 1]); break;
                }
            if (!automationMode)
            {
                _autoUsbWatchReady = true;
                await AutoProbeRemovableToolsOnStartupAsync();
            }
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--usb-auto-diag", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                { await RunUsbAutoDiagnosticsAsync(args[i + 1]); break; }
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--layout-audit", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                { await RunLayoutAuditAsync(args[i + 1]); break; }
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--diagnostic-dir", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
                { await RunDiagnosticsAsync(args[i + 1]); break; }
        }
        catch (Exception ex)
        {
            _busy = false;
            EngineStatusText.Text = "初始化失败";
            LogUiError("startup", ex);
            await ShowMessageAsync("无法初始化 BIOS 菜单浏览器", ex.Message);
        }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        try
        {
            var path = await NativeFileDialog.PickBiosFileAsync(WinRT.Interop.WindowNative.GetWindowHandle(this));
            if (!string.IsNullOrWhiteSpace(path)) await ImportAndAnalyzeAsync(path);
        }
        catch (Exception ex) { await ShowMessageAsync("无法选择 BIOS 源文件", ex.Message); }
    }

    private async void GuideImportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        try
        {
            var path = await NativeFileDialog.PickBiosFileAsync(WinRT.Interop.WindowNative.GetWindowHandle(this));
            if (!string.IsNullOrWhiteSpace(path)) await ImportAndAnalyzeAsync(path);
        }
        catch (Exception ex) { await ShowMessageAsync("无法选择 BIOS 源文件", ex.Message); }
    }

    private async void GuideDemoButton_Click(object sender, RoutedEventArgs e) => await OpenVirtualDemoFromGuideAsync();

    private async void GuideDismissButton_Click(object sender, RoutedEventArgs e) => await DismissGuideAsync();

    private async Task DismissGuideAsync()
    {
        await HandleGuideRequestAsync(markCompleted: true);
    }

    private void ClearSourceHighlights()
    {
        _highlightGeneration++;
        if (_workspace is null) return;
        foreach (var record in _workspace.Records) record.IsHighlighted = false;
    }

    private async Task OpenVirtualDemoFromGuideAsync()
    {
        if (_workspace is null) return;
        await _workspace.MarkGuideCompletedAsync();
        GuidePanel.Visibility = Visibility.Collapsed;
        ClearSourceHighlights();
        var target = _workspace.Records.FirstOrDefault(r => r.IsVirtual) ?? _workspace.Records.FirstOrDefault();
        if (target is not null)
        {
            _suppressSelection = true; SourceList.SelectedItem = target; _suppressSelection = false;
            await DisplayRecordAsync(target);
        }
    }

    private void ShowGuidePanel()
    {
        StopNavigationMotion();
        ClearSourceHighlights();
        AboutPanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Visible;
        HeaderPanel.Visibility = Visibility.Visible; InspectorPanel.Visibility = Visibility.Collapsed; GuidePanel.Visibility = Visibility.Visible;
    }

    private void GuideButton_Click(object sender, RoutedEventArgs e) => ShowGuidePanel();

    private void AboutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        ShowAboutPanel();
    }

    private void ShowAboutPanel()
    {
        StopNavigationMotion();
        ClearSourceHighlights();
        ResetInitiatorLetterGesture();
        ResetAuthorWhaleGesture();
        if (AuthorWhaleOverlay.Visibility == Visibility.Visible) HideAuthorWhaleOverlay(false, "left-about");
        _historyObservedChange = null;
        GuidePanel.Visibility = Visibility.Collapsed;
        GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed;
        InspectorPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Collapsed; HeaderPanel.Visibility = Visibility.Collapsed;
        AboutPanel.Visibility = Visibility.Visible;
        AboutPanel.ChangeView(null, 0, null, true);
    }

    private void AboutBackButton_Click(object sender, RoutedEventArgs e) => HideAboutPanel();

    private void HideAboutPanel()
    {
        ResetInitiatorLetterGesture();
        ResetAuthorWhaleGesture();
        if (AuthorWhaleOverlay.Visibility == Visibility.Visible) HideAuthorWhaleOverlay(false, "left-about");
        AboutPanel.Visibility = Visibility.Collapsed;
        BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// The guide's "已有源文件，直接进入源文件库" action: with parsed sources it locates and
    /// briefly highlights the library; an empty library simply closes the guide.
    /// The sidebar "使用引导" button always returns to the start page (ShowGuidePanel).
    /// </summary>
    private async Task HandleGuideRequestAsync(bool markCompleted)
    {
        if (_workspace is null) return;
        if (markCompleted) await _workspace.MarkGuideCompletedAsync();

        var ready = _workspace.Records
            .Where(r => r.IsReady && !string.IsNullOrWhiteSpace(r.CatalogPath) && File.Exists(r.CatalogPath))
            .ToList();
        if (ready.Count == 0)
        {
            // "已有源文件，直接进入源文件库" on an empty library: just close the guide.
            ClearSourceHighlights();
            StopNavigationMotion();
            GuidePanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed;
            BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible; InspectorPanel.Visibility = Visibility.Collapsed;
            EngineStatusText.Text = "暂无解析源 · 导入 BIOS 后即可在这里浏览";
            return;
        }

        StopNavigationMotion();
        GuidePanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed;
        BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible; InspectorPanel.Visibility = Visibility.Collapsed;

        // Prefer staying on the source the user is already reading; otherwise open a real parsed
        // source first, falling back to the bundled interactive virtual BIOS.
        var target = _selectedRecord is not null && ready.Any(r => ReferenceEquals(r, _selectedRecord)) && _catalog is not null
            ? _selectedRecord
            : ready.FirstOrDefault(r => !r.IsVirtual) ?? ready[0];
        bool alreadyDisplayed = ReferenceEquals(_selectedRecord, target) && _catalog is not null;
        _suppressSelection = true;
        SourceList.SelectedItem = target;
        _suppressSelection = false;
        SourceList.ScrollIntoView(target);
        if (!alreadyDisplayed) await DisplayRecordAsync(target);

        // A newer guide request, selection, import or generator view cancels this pulse cleanly.
        ClearSourceHighlights();
        int generation = ++_highlightGeneration;
        foreach (var record in ready) record.IsHighlighted = true;
        EngineStatusText.Text = $"已有 {ready.Count} 个解析源 · 已在左侧源文件库高亮定位";
        await Task.Delay(1250);
        if (generation != _highlightGeneration) return;
        foreach (var record in ready) record.IsHighlighted = false;
        await Task.Delay(180);
        if (generation != _highlightGeneration) return;
        foreach (var record in ready) record.IsHighlighted = true;
        await Task.Delay(450);
        if (generation != _highlightGeneration) return;
        foreach (var record in ready) record.IsHighlighted = false;
        EngineStatusText.Text = $"源文件库就绪 · 已有 {ready.Count} 个解析源";
    }

    private async Task ImportAndAnalyzeAsync(string path)
    {
        if (_workspace is null) return;
        if (_busy) { await ShowMessageAsync("请稍候", "当前正在重建另一份固件的菜单，请等待完成后再导入。"); return; }
        SourceRecord? record;
        try
        {
            SetBusy(true);
            EngineStatusText.Text = "正在导入：为这份 BIOS 建立独立源快照…";
            record = await _workspace.ImportAsync(path);
            await _workspace.MarkGuideCompletedAsync();
            GuidePanel.Visibility = Visibility.Collapsed;
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SetBusy(false);
            _suppressSelection = true; SourceList.SelectedItem = record; _suppressSelection = false;
            await DisplayRecordAsync(record);
        }
        catch (Exception ex)
        {
            SetBusy(false); EngineStatusText.Text = "导入失败";
            await ShowMessageAsync("导入 BIOS 失败", ex.Message); return;
        }
        if (record is not null && !record.IsVirtual) await RunAnalysisAsync(record);
    }

    private async void AddDemoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_workspace is null || _busy) return;
        try
        {
            SetBusy(true);
            var record = await _workspace.AddVirtualAsync(_bundledVirtualPath);
            await _workspace.MarkGuideCompletedAsync();
            GuidePanel.Visibility = Visibility.Collapsed;
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SetBusy(false);
            _suppressSelection = true; SourceList.SelectedItem = record; _suppressSelection = false;
            await DisplayRecordAsync(record);
            EngineStatusText.Text = "已添加一份独立虚拟 BIOS 演示源 · 可在右侧模拟选项（不写硬件）";
        }
        catch (Exception ex) { SetBusy(false); await ShowMessageAsync("无法添加虚拟 BIOS", ex.Message); }
    }

    private async void ReanalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecord is not null && !_selectedRecord.IsVirtual) await RunAnalysisAsync(_selectedRecord);
    }

    private async Task RunAnalysisAsync(SourceRecord record)
    {
        if (_workspace is null || _busy || record.IsVirtual) return;
        SetBusy(true);
        record.Status = "analyzing"; record.Error = ""; record.NotifyDerived();
        if (ReferenceEquals(_selectedRecord, record))
        {
            UpdateHeader(record);
            ShowPlaceholder("正在从真实固件重建菜单…", "静态解包并读出原始 UEFI 模块，扫描 HII Form/字符串包，再由 IFR 重建 FormSet、子菜单和设置项。不会执行固件。", true);
            SetInspectorLoading("正在重建 BIOS 菜单", "采样完成后，这里会显示所选设置项的路径、值、选项与 IFR 条件。");
        }
        EngineStatusText.Text = "正在重建 BIOS 菜单：静态解包 → HII 扫描 → IFR → 菜单树…";
        bool ok = false;
        try { ok = await _workspace.AnalyzeAsync(record); }
        catch (Exception ex) { record.Status = "error"; record.Error = ex.Message; record.NotifyDerived(); LogUiError("analyze", ex); }
        SetBusy(false);
        if (ReferenceEquals(_selectedRecord, record)) await DisplayRecordAsync(record);
        EngineStatusText.Text = ok ? $"菜单重建完成 · {record.DisplayName} · {record.LastAnalyzedLocal}" : "菜单重建未完成：请查看源条目与错误信息";
        if (ok && record.IsReady) await AutoProbeRemovableToolsAsync(record, afterFirmwareAnalysis: true, allowBuildPrompt: true, trigger: "firmware-analyzed");
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        ImportButton.IsEnabled = !busy; AddDemoButton.IsEnabled = !busy; SourceList.IsEnabled = !busy;
        UpdateHeaderButtons();
        if (GeneratorPanel.Visibility == Visibility.Visible) UpdateGeneratorRunState();
    }

    private void UpdateHeaderButtons()
    {
        var r = _selectedRecord;
        ReanalyzeButton.Visibility = r is not null && !r.IsVirtual ? Visibility.Visible : Visibility.Collapsed;
        ResetDemoButton.Visibility = r is not null && r.IsVirtual ? Visibility.Visible : Visibility.Collapsed;
        ReanalyzeButton.IsEnabled = !_busy && r is not null && !r.IsVirtual && r.Status != "analyzing";
        ResetDemoButton.IsEnabled = !_busy && r is not null && r.IsVirtual && r.SimulatedSelections.Count > 0;
        OpenSourceLocationButton.IsEnabled = r is not null && File.Exists(r.SnapshotPath);
        GenerateButton.Visibility = r is not null && !r.IsVirtual && r.Status == "ready" ? Visibility.Visible : Visibility.Collapsed;
        GenerateButton.IsEnabled = !_busy && r is not null && r.IsReady && r.HasBuildableKit;
        HistoryButton.Visibility = r is not null && !r.IsVirtual && r.IsReady ? Visibility.Visible : Visibility.Collapsed;
        HistoryButton.IsEnabled = !_busy && r is not null && r.IsReady;
        HistoryButtonText.Text = r is not null && _unlockHistory is not null && _unlockHistory.RecordId == r.Id && _unlockHistory.Events.Count > 0
            ? $"修改记录 {_unlockHistory.Events.Count}" : "修改记录";
    }

    // ItemClick (not SelectionChanged) is deliberate: activating the already-selected source must
    // also leave generator/history/comparison/about/guide and return to that source's browser root.
    private async void SourceList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (_suppressSelection || _busy || e.ClickedItem is not SourceRecord record) return;
        await ActivateSourceFromSidebarAsync(record);
    }

    private async Task ActivateSourceFromSidebarAsync(SourceRecord record)
    {
        if (_workspace is null || _busy || !_workspace.Records.Contains(record)) return;
        _suppressSelection = true; SourceList.SelectedItem = record; _suppressSelection = false;
        await DisplayRecordAsync(record);
    }

    private static SolidColorBrush ToneFg(string tone) => new(TonePalette.Foreground(tone));
    private static SolidColorBrush ToneBg(string tone) => new(TonePalette.Background(tone));

    private async Task DisplayRecordAsync(SourceRecord record)
    {
        StopNavigationMotion();
        ClearSourceHighlights();
        _unlockHistory = record.IsVirtual ? null : ModificationHistoryStore.Load(record);
        _historyObservedChange = null;
        _latestStateSnapshot = null; _latestStateEvent = null; _defaultCompared = _defaultDifferent = _defaultUnavailable = 0;
        GuidePanel.Visibility = Visibility.Collapsed;
        GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible;
        InspectorPanel.Visibility = Visibility.Collapsed; _lastGenerated = null;
        _selectedRecord = record; _catalog = null; _selectedFormSet = null; _selectedForm = null; _selectedItem = null;
        _history.Clear(); _tabButtons.Clear(); _searchHits.Clear(); VisibleTabsPanel.Children.Clear();
        MenuItemsList.ItemsSource = null; MenuSearchBox.Text = "";
        UpdateHeader(record);
        if (record.Status != "ready" || string.IsNullOrWhiteSpace(record.CatalogPath) || !File.Exists(record.CatalogPath))
        {
            if (record.Status == "error") ShowPlaceholder("这份 BIOS 的菜单重建失败", record.Error, false);
            else if (record.Status == "analyzing") ShowPlaceholder("正在从真实固件重建菜单…", "静态解包 → 提取 HII 包 → 解析 IFR → 生成图形菜单结构。", true);
            else ShowPlaceholder("等待重建 BIOS 菜单", "源快照已保存。解析完成后即可按真实页签、子菜单和设置项浏览。", false);
            SetInspectorLoading("尚无菜单可浏览", "导入真实固件并等待解析完成，或选择内置虚拟 BIOS 演示。");
            return;
        }
        EngineStatusText.Text = "正在载入该源文件对应的菜单目录…";
        try
        {
            var cat = await MenuEngineService.ReadCatalogAsync(record.CatalogPath);
            if (!ReferenceEquals(_selectedRecord, record)) return;
            MenuEngineService.PrepareRuntimeKeys(cat);
            if (record.IsVirtual)
                foreach (var fs in cat.FormSets) foreach (var f in fs.Forms) foreach (var it in f.Items)
                    if (record.SimulatedSelections.TryGetValue(it.RuntimeKey, out var sim)) it.SimulatedLabel = sim;
            _catalog = cat;
            RefreshLatestCapturedState();
            BuildSearchIndex(cat);
            BuildTabs(cat);
            var first = cat.FormSets.FirstOrDefault(f => !f.HiddenByFirmwareTable) ?? cat.FormSets[0];
            _selectedFormSet = first;
            UpdateTabStyles();
            UpdateHeader(record);
            var root = first.RootForm ?? first.Forms[0];
            await ShowFormAsync(first, root, pushHistory: false, NavigationKind.Initial);
            EngineStatusText.Text = record.IsVirtual
                ? "虚拟 BIOS 已载入 · 5 个可见页签 + 1 个合成隐藏页签 · 可点击选项模拟，不会写入任何设置"
                : $"真实菜单已载入 · {cat.FormSets.Count} 个 FormSet（{cat.FormSets.Count(f => !f.HiddenByFirmwareTable)} 默认可见 / {cat.FormSets.Count(f => f.HiddenByFirmwareTable)} 固件表隐藏）· 只读结构";
        }
        catch (Exception ex)
        {
            LogUiError("load-catalog", ex);
            ShowPlaceholder("菜单目录无法载入", ex.Message, false);
            SetInspectorLoading("菜单目录无法载入", ex.Message);
            EngineStatusText.Text = "菜单目录载入失败：" + ex.Message;
        }
    }

    private void UpdateHeader(SourceRecord r)
    {
        BreadcrumbText.Text = r.IsVirtual ? "BIOS 源文件 / 内置虚拟 BIOS 演示" : "BIOS 源文件 / 导入的真实固件";
        SourceNameText.Text = r.DisplayName;
        KindBadge.Background = ToneBg(r.IsVirtual ? "violet" : "blue");
        KindBadgeText.Foreground = ToneFg(r.IsVirtual ? "violet" : "blue");
        KindBadgeText.Text = r.KindLabel;
        StatusBadge.Background = ToneBg(r.StatusTone);
        StatusBadgeText.Foreground = ToneFg(r.StatusTone);
        StatusBadgeText.Text = r.StatusLabel;
        RecordIdText.Text = $"记录 {r.DisplayIndex}";
        SourcePathText.Text = r.IsVirtual ? $"合成菜单样本（随应用附带） · {r.SnapshotPath}" : $"原始来源：{r.OriginalPath}";
        SourceShaText.Text = string.IsNullOrWhiteSpace(r.Sha256) ? "—" : r.Sha256.ToUpperInvariant();
        SourceSizeText.Text = r.SizeText;
        SourceMetricsText.Text = r.Summary is null ? "—" : r.IsVirtual
            ? $"{r.Summary.FormSetCount} 个菜单集 · {r.Summary.FormCount} 个页面 · {r.Summary.QuestionCount} 项设置"
            : $"{r.Summary.FormSetCount} 个菜单集 · {r.Summary.ReachableFormCount} 个引用可达页面 · {r.Summary.QuestionCount} 项设置";
        if (r.Status == "error")
            ShowHeaderInfo(InfoBarSeverity.Error, "真实菜单重建失败", r.Error);
        else if (r.Status == "analyzing" || r.Status == "pending")
            ShowHeaderInfo(InfoBarSeverity.Informational, "正在读取固件中的真实菜单结构…", "只做静态分析，不执行固件/厂商EXE，不写 NVRAM、SPI 或 EC。");
        else HeaderInfoBar.IsOpen = false;
        UpdateHeaderButtons();
        UpdateSimCount();
    }

    private void ShowHeaderInfo(InfoBarSeverity severity, string title, string message)
    {
        HeaderInfoBar.Severity = severity; HeaderInfoBar.Title = title; HeaderInfoBar.Message = message; HeaderInfoBar.IsOpen = true;
    }

    private void ShowPlaceholder(string title, string text, bool loading)
    {
        BrowserPanel.Visibility = Visibility.Collapsed; CenterPlaceholderPanel.Visibility = Visibility.Visible;
        CenterPlaceholderTitle.Text = title; CenterPlaceholderText.Text = text;
        CenterProgressRing.IsActive = loading; CenterProgressRing.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
        CenterPlaceholderGlyph.Visibility = loading ? Visibility.Collapsed : Visibility.Visible;
        MenuBreadcrumbText.Text = loading ? "正在重建…" : "—"; CurrentFormMetaText.Text = ""; BackButton.IsEnabled = false;
        CenterPlaceholderGlyph.Glyph = title.Contains("失败") || title.Contains("无法") ? "\uE7BA" : "\uE7F8";
    }

    // ---------------------------------------------------------------- FormSet tabs
    private void BuildTabs(MenuCatalog cat)
    {
        VisibleTabsPanel.Children.Clear(); _tabButtons.Clear();
        // One flat tab row. Default-visible FormSets keep their firmware order; hidden ones follow
        // in the same row with an amber highlight, never in a separate group or extra level.
        foreach (var fs in cat.FormSets.Where(f => !f.HiddenByFirmwareTable).Concat(cat.FormSets.Where(f => f.HiddenByFirmwareTable)))
        {
            var btn = CreateTabButton(fs);
            _tabButtons[fs] = btn;
            VisibleTabsPanel.Children.Add(btn);
        }
    }

    private Button CreateTabButton(FormSetInfo fs)
    {
        var b = new Button
        {
            Tag = fs, Height = 34, MinHeight = 0, MinWidth = 0, Padding = new Thickness(13, 3, 13, 3),
            CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), FontSize = 13.5,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
        };
        if (fs.HiddenByFirmwareTable)
        {
            string label = fs.TabTitle.Replace("（隐藏）", "", StringComparison.Ordinal).Replace("(隐藏)", "", StringComparison.Ordinal).Trim();
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
            sp.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 11 });
            sp.Children.Add(new TextBlock { Text = label, FontSize = 13 });
            sp.Children.Add(new Border
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 72, 51, 22)), CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 1), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = "隐藏", FontSize = 9.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 210, 122)) }
            });
            b.Content = sp;
        }
        else b.Content = fs.TabTitle;
        ToolTipService.SetToolTip(b, $"{fs.Title} · {fs.VisibilityLabel} · {fs.CountsLine}\nGUID {fs.Guid}");
        b.Click += async (_, _) => await SelectFormSetAsync(fs);
        return b;
    }

    private async Task SelectFormSetAsync(FormSetInfo fs)
    {
        if (_catalog is null) return;
        _selectedFormSet = fs; _history.Clear(); UpdateTabStyles();
        await ShowFormAsync(fs, fs.RootForm ?? fs.Forms[0], false, NavigationKind.Tab);
    }

    private void UpdateTabStyles()
    {
        foreach (var (fs, button) in _tabButtons)
        {
            bool selected = ReferenceEquals(fs, _selectedFormSet);
            if (fs.HiddenByFirmwareTable)
            {
                button.Background = new SolidColorBrush(selected ? Windows.UI.Color.FromArgb(255, 120, 84, 25) : Windows.UI.Color.FromArgb(255, 35, 33, 30));
                button.BorderBrush = new SolidColorBrush(selected ? Windows.UI.Color.FromArgb(255, 255, 210, 122) : Windows.UI.Color.FromArgb(255, 78, 64, 39));
                button.Foreground = new SolidColorBrush(selected ? Colors.White : Windows.UI.Color.FromArgb(255, 255, 210, 122));
            }
            else
            {
                button.Background = new SolidColorBrush(selected ? Windows.UI.Color.FromArgb(255, 18, 126, 166) : Windows.UI.Color.FromArgb(255, 13, 32, 48));
                button.BorderBrush = new SolidColorBrush(selected ? Windows.UI.Color.FromArgb(255, 85, 221, 246) : Windows.UI.Color.FromArgb(255, 29, 57, 78));
                button.Foreground = new SolidColorBrush(selected ? Colors.White : Windows.UI.Color.FromArgb(255, 190, 214, 231));
            }
        }
    }

    // ---------------------------------------------------------------- Page navigation / menu items
    private static string FormPath(FormInfo form) => form.PathTitles.Count > 0 ? string.Join(" › ", form.PathTitles) : form.DisplayTitle;
    private static string ItemPath(FormSetInfo fs, FormInfo form, MenuItemInfo item)
        => $"{FormPath(form)} › {item.PromptDisplay}";
    private static bool RowVisible(MenuItemInfo i) => !string.IsNullOrWhiteSpace(i.Prompt);

    private async Task ShowFormAsync(FormSetInfo fs, FormInfo form, bool pushHistory, NavigationKind kind = NavigationKind.Enter)
    {
        var previousFormSet = _selectedFormSet; var previousForm = _selectedForm;
        InspectorPanel.Visibility = Visibility.Collapsed; _selectedItem = null;
        if (pushHistory && _selectedForm is not null && _selectedFormSet is not null && (!ReferenceEquals(_selectedForm, form) || !ReferenceEquals(_selectedFormSet, fs)))
            _history.Push((_selectedFormSet, _selectedForm));
        _selectedFormSet = fs; _selectedForm = form; _selectedItem = null; UpdateTabStyles();
        var rows = form.Items.Where(RowVisible).ToList();
        MenuItemsList.ItemsSource = rows;
        MenuBreadcrumbText.Text = FormPath(form);
        CurrentFormMetaText.Text = $"FormId {form.FormId} · {rows.Count} 个显示条目 · {form.SubmenuItems} 个子菜单";
        BackButton.IsEnabled = _history.Count > 0;
        BrowserPanel.Visibility = Visibility.Visible; CenterPlaceholderPanel.Visibility = Visibility.Collapsed;
        CenterProgressRing.IsActive = false; CenterProgressRing.Visibility = Visibility.Collapsed;
        BiosFooterHint.Text = _selectedRecord?.IsVirtual == true
            ? "交互演示：点击子菜单进入 · 点击设置项后在右侧选择模拟值 · 所有变化仅保存在本应用内"
            : "真实固件只读：点击子菜单进入 · 点击设置项查看路径、固件默认声明、选项和 VFR 条件";
        UpdateInspectorForForm(fs, form);
        UpdateSimCount();
        PlayNavigationMotion(kind, fs, form, previousFormSet);
        await Task.CompletedTask;
    }

    private void StopNavigationMotion()
    {
        _pageStoryboard?.Stop(); _toastStoryboard?.Stop();
        NavToast.Visibility = Visibility.Collapsed; NavToast.Opacity = 0;
        BrowserPanel.Opacity = 1; PageTransform.TranslateX = 0;
    }

    private void PlayNavigationMotion(NavigationKind kind, FormSetInfo fs, FormInfo form, FormSetInfo? previousFs)
    {
        int direction = 0;
        string message = "", icon = "\uE72A";
        switch (kind)
        {
            case NavigationKind.Tab:
                direction = previousFs is not null && (fs.BrowserOrder ?? 0) < (previousFs.BrowserOrder ?? 0) ? -1 : 1;
                message = "切换页签  ·  " + fs.TabTitle; icon = "\uE8A5"; break;
            case NavigationKind.Enter:
                direction = 1; message = "进入  ·  " + form.DisplayTitle; icon = "\uE72A"; break;
            case NavigationKind.Back:
                direction = -1; message = "返回  ·  " + form.DisplayTitle; icon = "\uE72B"; break;
            case NavigationKind.Search:
                direction = 1; message = "已定位  ·  " + form.DisplayTitle; icon = "\uE721"; break;
        }

        _pageStoryboard?.Stop();
        BrowserPanel.Opacity = 0;
        PageTransform.TranslateX = direction * 42;
        var sb = new Storyboard();
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromMilliseconds(kind == NavigationKind.Initial ? 260 : 220)), EasingFunction = ease };
        Storyboard.SetTarget(fade, BrowserPanel); Storyboard.SetTargetProperty(fade, "Opacity"); sb.Children.Add(fade);
        if (direction != 0)
        {
            var slide = new DoubleAnimation { From = direction * 42, To = 0, Duration = new Duration(TimeSpan.FromMilliseconds(280)), EasingFunction = ease };
            Storyboard.SetTarget(slide, PageTransform); Storyboard.SetTargetProperty(slide, "TranslateX"); sb.Children.Add(slide);
        }
        _pageStoryboard = sb; sb.Begin();

        if (kind == NavigationKind.Initial) return;
        _navigationAnimationCount++;
        ShowTransientToast(message, icon);
    }

    private void ShowTransientToast(string message, string icon)
    {
        _toastStoryboard?.Stop();
        NavToastText.Text = message; NavToastIcon.Glyph = icon;
        NavToast.Visibility = Visibility.Visible; NavToast.Opacity = 0; NavToastTransform.TranslateX = 28;
        var toast = new Storyboard();
        var opacity = new DoubleAnimationUsingKeyFrames();
        opacity.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 0 });
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(150)), Value = 1, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        opacity.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1050)), Value = 1 });
        opacity.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1450)), Value = 0, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
        Storyboard.SetTarget(opacity, NavToast); Storyboard.SetTargetProperty(opacity, "Opacity"); toast.Children.Add(opacity);
        var slideX = new DoubleAnimationUsingKeyFrames();
        slideX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 28 });
        slideX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(230)), Value = 0, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        slideX.KeyFrames.Add(new EasingDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1450)), Value = 10, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
        Storyboard.SetTarget(slideX, NavToastTransform); Storyboard.SetTargetProperty(slideX, "TranslateX"); toast.Children.Add(slideX);
        toast.Completed += (_, _) =>
        {
            if (ReferenceEquals(_toastStoryboard, toast)) { NavToast.Visibility = Visibility.Collapsed; NavToast.Opacity = 0; }
        };
        _toastStoryboard = toast; toast.Begin();
    }

    private async void BackButton_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Count == 0) return;
        var back = _history.Pop();
        var fs = back.fs; var form = back.form;
        await ShowFormAsync(fs, form, false, NavigationKind.Back);
    }

    private void MenuItemsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MenuItemsList.SelectedItem is MenuItemInfo item)
        {
            _selectedItem = item; InspectorPanel.Visibility = Visibility.Visible; UpdateInspectorForItem(item);
        }
    }

    private async void MenuItemsList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not MenuItemInfo { Kind: "Ref" } item || _selectedFormSet is null || _selectedForm is null) return;
        if (!item.TargetFound)
        { EngineStatusText.Text = $"子菜单 “{item.PromptDisplay}” 的目标 FormId {item.TargetFormId} 未包含在提取结果中"; return; }
        var target = _selectedFormSet.Forms.FirstOrDefault(f => f.FormId == item.TargetFormId);
        if (target is null)
        { EngineStatusText.Text = $"当前 FormSet 中未找到目标表单 {item.TargetFormId}"; return; }
        await ShowFormAsync(_selectedFormSet, target, true, NavigationKind.Enter);
        EngineStatusText.Text = $"已进入子菜单：{FormPath(target)}";
    }

    // ---------------------------------------------------------------- Inspector: page or item
    private void HideInspectorExtras()
    {
        InspectorOptionsSection.Visibility = Visibility.Collapsed; InspectorOptionsPanel.Children.Clear();
        InspectorConditionsSection.Visibility = Visibility.Collapsed; InspectorConditionsPanel.Children.Clear();
        InspectorResetItemButton.Visibility = Visibility.Collapsed;
        InspectorMetadataSection.Visibility = Visibility.Collapsed; InspectorProvenanceSection.Visibility = Visibility.Collapsed;
        if (TechDetailsToggleButton is not null) { TechDetailsToggleButton.IsChecked = false; TechDetailsToggleButton.Content = "显示技术详情（变量偏移、条件、IFR 来源）"; }
    }

    private void SetInspectorLoading(string title, string text)
    {
        _selectedItem = null; _updatingInspector = true;
        InspectorKindBadgeText.Text = "READ"; InspectorKindBadge.Background = ToneBg("gray"); InspectorKindBadgeText.Foreground = ToneFg("gray");
        InspectorPromptText.Text = title; InspectorKindLine.Text = "等待可浏览的菜单结构"; InspectorHelpText.Text = text;
        InspectorPathText.Text = "—"; InspectorValueCaption.Text = "状态"; InspectorValueText.Text = "—"; InspectorValueText.Foreground = ToneFg("dim");
        InspectorSimHint.Text = ""; InspectorQuestionIdText.Text = "—"; InspectorVarStoreText.Text = "—"; InspectorRangeText.Text = "—"; InspectorFlagsText.Text = "—";
        InspectorProvenanceText.Text = "—"; OpenIfrButton.Visibility = Visibility.Collapsed; HideInspectorExtras(); _updatingInspector = false;
    }

    private void UpdateInspectorForForm(FormSetInfo fs, FormInfo form)
    {
        _selectedItem = null; _updatingInspector = true;
        string tone = fs.HiddenByFirmwareTable ? "amber" : "cyan";
        InspectorKindBadgeText.Text = fs.HiddenByFirmwareTable ? "HIDDEN FORM" : "FORM";
        InspectorKindBadge.Background = ToneBg(tone); InspectorKindBadgeText.Foreground = ToneFg(tone);
        InspectorPromptText.Text = form.DisplayTitle;
        InspectorKindLine.Text = $"{fs.TabTitle} FormSet · {fs.VisibilityLabel} · FormId {form.FormId} · IFR 行 {form.SourceLine}";
        InspectorHelpText.Text = !string.IsNullOrWhiteSpace(fs.Help) ? fs.Help.Trim() : "这是该 FormSet 的一个表单页面。点击左侧子菜单可继续进入更深层页面；点击任一设置项可查看其完整路径、默认值、选项与显示条件。";
        var path = FormPath(form);
        InspectorPathText.Text = path;
        InspectorValueCaption.Text = "页面结构"; InspectorValueText.Text = $"{form.Items.Count(RowVisible)} 个可显示条目";
        InspectorValueText.Foreground = ToneFg("cyan");
        InspectorSimHint.Text = $"{form.QuestionCount} 个问题项 · {form.SubmenuItems} 个 Ref 子菜单入口 · {(form.Reachable ? "由根菜单 Ref 链可达" : "此 Form 未被根菜单 Ref 引用，仍保留在提取目录中")}";
        InspectorQuestionIdText.Text = form.FormId;
        InspectorVarStoreText.Text = $"{fs.ModuleName} · VarStores {fs.VarStores.Count} · {fs.Stats.Questions} 问题 / {fs.Stats.Options} 选项";
        InspectorRangeText.Text = form.Reachable ? $"根表单 {fs.RootFormId} → 当前页面，共 {form.PathTitles.Count} 级标题" : "未被 Ref 引用";
        InspectorFlagsText.Text = fs.VisibilityKnown ? $"H2OFormBrowser flag={fs.BrowserFlag}, order={fs.BrowserOrder}" : "visibility unknown";
        InspectorProvenanceText.Text = fs.ModuleFile.StartsWith("bundled://", StringComparison.OrdinalIgnoreCase)
            ? $"合成虚拟菜单 · {fs.ModuleName} · 包 {fs.IfrFormPackage} · 演示 FormId {form.FormId} · 不对应真实固件或密码/设置"
            : $"真实固件静态还原 · 模块 {fs.ModuleName} · IFR form package {fs.IfrFormPackage} / string package {fs.IfrStringPackage} ({fs.IfrLanguage}) · 源文本行 {form.SourceLine}\n{fs.IfrTextPath}";
        OpenIfrButton.Visibility = !fs.IfrTextPath.StartsWith("bundled://", StringComparison.OrdinalIgnoreCase) && File.Exists(fs.IfrTextPath) ? Visibility.Visible : Visibility.Collapsed;
        OpenIfrButton.Tag = fs.IfrTextPath; HideInspectorExtras(); _updatingInspector = false;
    }

    private void UpdateInspectorForItem(MenuItemInfo item)
    {
        if (_selectedForm is null || _selectedFormSet is null) return;
        _updatingInspector = true;
        InspectorKindBadgeText.Text = item.KindLabel.ToUpperInvariant();
        InspectorKindBadge.Background = ToneBg(item.KindTone); InspectorKindBadgeText.Foreground = ToneFg(item.KindTone);
        InspectorPromptText.Text = item.PromptDisplay;
        InspectorKindLine.Text = $"{item.KindLabel} · {item.Kind} · IFR 行 {item.SourceLine}";
        InspectorHelpText.Text = string.IsNullOrWhiteSpace(item.Help) ? "固件未给此项提供帮助文本。" : item.Help.Trim();
        var path = ItemPath(_selectedFormSet, _selectedForm, item);
        InspectorPathText.Text = path;
        InspectorValueCaption.Text = item.ValueCaption;
        InspectorValueText.Text = item.DisplayValue;
        InspectorValueText.Foreground = ToneFg(item.IsSimulated ? "violet" : item.Kind is "Action" or "Text" ? "cyan" : "green");
        InspectorSimHint.Text = _selectedRecord?.IsVirtual == true
            ? (item.IsInteractiveQuestion ? "此虚拟演示可直接选择/调整模拟值；只影响本应用的交互预览，绝不写入固件、NVRAM、U盘或真实 BIOS。" : "合成演示字段；仅用于展示 BIOS 菜单结构与详情。")
            : "真实固件保持只读。这里显示的是 IFR 声明的固件默认值，不代表本机 NVRAM 当前值；界面不修改任何设置。";
        var captured = _selectedRecord?.IsVirtual == false ? FindCapturedField(item) : null;
        if (captured is not null)
        {
            string compare = captured.HasDefault
                ? captured.MatchesDefault
                    ? $"IFR 默认值为 {captured.DefaultDisplay}；当前采集值为 {captured.Display}，与默认一致。"
                    : $"IFR 默认值为 {captured.DefaultDisplay}；当前采集值为 {captured.Display}，与默认不同。"
                : $"固件未声明显式默认值，无法与默认比较；当前采集值为 {captured.Display}。";
            InspectorSimHint.Text = $"真实固件只读 · 最新 BIOSSTATE 快照（{_latestStateEvent?.CaptureLabel}）：{compare} 只读展示，不修改任何设置。";
        }
        var observed = _selectedRecord?.IsVirtual == false && _historyObservedChange is { } hc
            && (item.QuestionId ?? "").Equals(hc.QuestionId, StringComparison.OrdinalIgnoreCase)
            && HistoryHex(item.VarOffset) == HistoryHex(hc.OffsetHex) && (item.Prompt ?? "").Trim() == hc.CatalogPrompt ? hc : null;
        if (observed is not null)
        {
            bool fromDefaultComparison = observed.PreviousObservedAt == "固件 IFR 默认值";
            InspectorValueCaption.Text = $"{(fromDefaultComparison ? "当前采集值" : "历史采集值")} · {observed.ObservedAt} BIOSSTATE 快照";
            InspectorValueText.Text = observed.NewDisplay;
            InspectorValueText.Foreground = ToneFg("amber");
            string before = fromDefaultComparison
                ? $"固件 IFR 默认值为 {observed.OldDisplay}"
                : $"{observed.PreviousObservedAt} 为 {observed.OldDisplay}";
            InspectorSimHint.Text = fromDefaultComparison
                ? $"{before}，当前采集值为 {observed.NewDisplay}。固件 IFR 默认声明是 {item.DisplayValue}；此处只读展示最新快照，不修改任何设置。"
                : $"{before}，本次保存后为 {observed.NewDisplay}。固件 IFR 默认声明是 {item.DisplayValue}；此处只读展示采集值，不修改任何设置。";
        }
        InspectorResetItemButton.Visibility = _selectedRecord?.IsVirtual == true && item.IsSimulated ? Visibility.Visible : Visibility.Collapsed;
        InspectorQuestionIdText.Text = string.IsNullOrWhiteSpace(item.QuestionId) ? "—" : item.QuestionId;
        InspectorVarStoreText.Text = string.IsNullOrWhiteSpace(item.VarStoreLine) ? "—" : item.VarStoreLine;
        InspectorRangeText.Text = string.IsNullOrWhiteSpace(item.RangeText) ? "—" : item.RangeText;
        InspectorFlagsText.Text = string.IsNullOrWhiteSpace(item.Flags) ? (item.Kind == "Text" ? "只读文本" : item.Kind == "Password" ? "密码项，不读取内容" : "—") : item.Flags;
        BuildConditions(item.Conditions);
        BuildOptions(item);
        InspectorProvenanceText.Text = _selectedRecord?.IsVirtual == true
            ? $"合成虚拟 BIOS 演示数据 · {_selectedFormSet.ModuleName} · 包 {_selectedFormSet.IfrFormPackage} · {InspectorPathText.Text} · 无真实变量/偏移或硬件效应"
            : $"真实固件静态还原 · 模块 {_selectedFormSet.ModuleName} · IFR form package {_selectedFormSet.IfrFormPackage} / string package {_selectedFormSet.IfrStringPackage} ({_selectedFormSet.IfrLanguage}) · 源文本行 {item.SourceLine}\n{_selectedFormSet.IfrTextPath}";
        OpenIfrButton.Visibility = !_selectedFormSet.IfrTextPath.StartsWith("bundled://", StringComparison.OrdinalIgnoreCase) && File.Exists(_selectedFormSet.IfrTextPath) ? Visibility.Visible : Visibility.Collapsed;
        OpenIfrButton.Tag = _selectedFormSet.IfrTextPath;
        TechDetailsToggleButton.IsChecked = false;
        ApplyTechDetailsVisibility();
        _updatingInspector = false;
    }

    private void ApplyTechDetailsVisibility()
    {
        bool show = TechDetailsToggleButton.IsChecked == true;
        InspectorMetadataSection.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        InspectorProvenanceSection.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        InspectorConditionsSection.Visibility = show && _selectedItem?.Conditions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        TechDetailsToggleButton.Content = show ? "收起技术详情（变量偏移、条件、IFR 来源）" : "显示技术详情（变量偏移、条件、IFR 来源）";
    }

    private void TechDetailsToggleButton_Click(object sender, RoutedEventArgs e) => ApplyTechDetailsVisibility();

    private void InspectorCloseButton_Click(object sender, RoutedEventArgs e)
    {
        InspectorPanel.Visibility = Visibility.Collapsed; _selectedItem = null; MenuItemsList.SelectedItem = null;
    }

    private void BuildConditions(List<ConditionInfo> conditions)
    {
        InspectorConditionsPanel.Children.Clear();
        if (conditions.Count == 0) { InspectorConditionsSection.Visibility = Visibility.Collapsed; return; }
        InspectorConditionsSection.Visibility = Visibility.Visible;
        foreach (var c in conditions)
        {
            var tone = c.Kind == "DisableIf" ? "red" : c.Kind == "GrayOutIf" ? "gray" : "amber";
            var sp = new StackPanel { Spacing = 3 };
            sp.Children.Add(new TextBlock { Text = $"{c.Kind} · {c.LocalizedKind}", FontSize = 11.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg(tone) });
            sp.Children.Add(new TextBlock { Text = c.ExpressionText, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 10.5, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 190, 210, 228)), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            InspectorConditionsPanel.Children.Add(new Border { Background = ToneBg(tone), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 50, 63, 79)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7, 10, 8), Child = sp });
        }
    }

    private void BuildOptions(MenuItemInfo item)
    {
        InspectorOptionsPanel.Children.Clear();
        bool isVirtual = _selectedRecord?.IsVirtual == true;
        bool hasChoices = item.Options.Count > 0 || item.Kind == "CheckBox";
        bool numericSim = isVirtual && item.Kind == "Numeric";
        if (!hasChoices && !numericSim) { InspectorOptionsSection.Visibility = Visibility.Collapsed; return; }
        InspectorOptionsSection.Visibility = Visibility.Visible;
        if (item.Kind == "Numeric")
        {
            InspectorOptionsTitle.Text = "调整模拟数值 · 只影响此虚拟演示界面";
            _updatingInspector = true;
            double current = item.IsSimulated && double.TryParse(item.SimulatedLabel, NumberStyles.Float, CultureInfo.InvariantCulture, out var sv) ? sv :
                double.TryParse(item.DefaultLabel, NumberStyles.Float, CultureInfo.InvariantCulture, out var dv) ? dv : (double)(item.Min ?? 0);
            var nb = new NumberBox
            {
                Minimum = (double)(item.Min ?? 0), Maximum = (double)(item.Max ?? 100000), SmallChange = (double)(item.Step is > 0 ? item.Step.Value : 1),
                LargeChange = (double)(item.Step is > 0 ? item.Step.Value * 5 : 10), Value = current,
                SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact, FontSize = 14, Tag = item
            };
            nb.ValueChanged += Numeric_ValueChanged;
            InspectorOptionsPanel.Children.Add(nb);
            InspectorOptionsPanel.Children.Add(new TextBlock { Text = $"固件默认 {item.DefaultLabel ?? "—"} · 允许范围 {item.Min} – {item.Max} · 步长 {item.Step ?? 0}", FontSize = 11, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
            _updatingInspector = false;
            return;
        }
        var currentField = isVirtual ? null : FindCapturedField(item);
        InspectorOptionsTitle.Text = isVirtual ? "选择模拟值 · 只影响此虚拟演示界面"
            : currentField is not null ? "IFR 可选值 · 真实固件只读（勾选=固件默认，标注=当前采集）"
            : "IFR 可选值 · 真实固件只读（勾选为固件默认声明）";
        _updatingInspector = true;
        IEnumerable<OptionInfo> options;
        if (item.Kind == "CheckBox" && item.Options.Count == 0)
            options = new[] { new OptionInfo { Label = "Disabled", Value = 0, IsDefault = item.DefaultLabel == "Disabled" }, new OptionInfo { Label = "Enabled", Value = 1, IsDefault = item.DefaultLabel == "Enabled" } };
        else options = item.Options;
        foreach (var opt in options)
        {
            string label = opt.Label;
            if (currentField is not null && opt.Value is decimal ov && ov >= 0 && (ulong)ov == currentField.Raw) label += "  ·  当前采集值";
            if (opt.IsConditional) label += "  ·  条件选项";
            var rb = new RadioButton
            {
                Content = new TextBlock { Text = label, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                GroupName = "SimOption", Tag = new SimChoice(item, opt.Label), IsEnabled = isVirtual,
                IsChecked = item.DisplayValue == opt.Label, FontSize = 13, MinHeight = 30, Padding = new Thickness(5, 2, 5, 2),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, MinWidth = 0
            };
            ToolTipService.SetToolTip(rb, $"值 {opt.ValueText}" + (opt.IsDefault ? " · 固件默认" : "") + (opt.IsConditional ? "\n条件：" + string.Join("; ", opt.Conditions.Select(c => c.ExpressionText)) : ""));
            rb.Checked += OptionRadio_Checked;
            InspectorOptionsPanel.Children.Add(rb);
        }
        _updatingInspector = false;
    }

    // ---------------------------------------------------------------- Virtual BIOS interactive simulation
    private async void OptionRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_updatingInspector || sender is not RadioButton { IsChecked: true, Tag: SimChoice choice } || _selectedRecord?.IsVirtual != true) return;
        await ApplySimulationAsync(choice.Item, choice.Label);
    }

    private async void Numeric_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_updatingInspector || double.IsNaN(sender.Value) || _selectedRecord?.IsVirtual != true || sender.Tag is not MenuItemInfo item) return;
        long value = (long)Math.Round(sender.Value);
        if (item.Min.HasValue) value = Math.Max((long)item.Min.Value, value);
        if (item.Max.HasValue) value = Math.Min((long)item.Max.Value, value);
        await ApplySimulationAsync(item, value.ToString(CultureInfo.InvariantCulture));
    }

    private async Task ApplySimulationAsync(MenuItemInfo item, string label)
    {
        if (_workspace is null || _selectedRecord?.IsVirtual != true) return;
        await _workspace.SetSimulationAsync(_selectedRecord, item, label);
        if (ReferenceEquals(_selectedItem, item)) UpdateInspectorForItem(item);
        UpdateSimCount(); UpdateHeaderButtons();
        EngineStatusText.Text = item.IsSimulated
            ? $"模拟选择已更新（仅界面）：{item.PromptDisplay} = {item.DisplayValue} · 没有写入任何硬件、固件或U盘"
            : $"已恢复固件默认声明（仅演示）：{item.PromptDisplay} = {item.DisplayValue}";
    }

    private async void ResetItemButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecord?.IsVirtual == true && _selectedItem is not null) await ApplySimulationAsync(_selectedItem, _selectedItem.DefaultDisplay);
    }

    private async void ResetDemoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_workspace is null || _selectedRecord?.IsVirtual != true) return;
        await _workspace.ClearSimulationAsync(_selectedRecord, _catalog);
        if (_selectedItem is not null) UpdateInspectorForItem(_selectedItem);
        else if (_selectedForm is not null && _selectedFormSet is not null) UpdateInspectorForForm(_selectedFormSet, _selectedForm);
        UpdateSimCount(); UpdateHeaderButtons();
        EngineStatusText.Text = "已重置所有虚拟 BIOS 模拟选择 · 恢复固件默认声明 · 未触及任何真实设置";
    }

    private void UpdateSimCount()
    {
        int count = _selectedRecord?.IsVirtual == true ? _selectedRecord.SimulatedSelections.Count : 0;
        SimCountText.Visibility = _selectedRecord?.IsVirtual == true ? Visibility.Visible : Visibility.Collapsed;
        SimCountText.Text = count == 0 ? "尚无模拟更改" : $"模拟更改 {count} 项 · 未写入硬件";
        if (_selectedRecord?.IsVirtual == true) ResetDemoButton.IsEnabled = !_busy && count > 0;
    }

    // ---------------------------------------------------------------- Global menu search over every Form/Item, including hidden FormSets
    private void BuildSearchIndex(MenuCatalog cat)
    {
        _searchHits.Clear();
        foreach (var fs in cat.FormSets)
            foreach (var f in fs.Forms)
                foreach (var item in f.Items.Where(RowVisible))
                    _searchHits.Add(new SearchHit(fs, f, item, ItemPath(fs, f, item)));
    }

    private void MenuSearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        var q = sender.Text.Trim();
        if (q.Length == 0) { sender.ItemsSource = null; sender.IsSuggestionListOpen = false; return; }
        var matches = _searchHits.Where(h => h.Matches(q)).Take(14).ToList();
        sender.ItemsSource = matches; sender.IsSuggestionListOpen = matches.Count > 0;
    }

    private async void MenuSearchBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    {
        if (args.SelectedItem is SearchHit hit) { sender.Text = hit.Item.PromptDisplay; await NavigateToHitAsync(hit); }
    }

    private async void MenuSearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var hit = args.ChosenSuggestion as SearchHit ?? _searchHits.FirstOrDefault(h => h.Matches(sender.Text.Trim()));
        if (hit is null) { EngineStatusText.Text = "没有找到匹配的菜单项：" + sender.Text.Trim(); return; }
        await NavigateToHitAsync(hit);
    }

    private async Task NavigateToHitAsync(SearchHit hit, ModificationChange? historyObserved = null)
    {
        if (_catalog is null) return;
        _historyObservedChange = historyObserved;
        bool sameTab = ReferenceEquals(_selectedFormSet, hit.FormSet);
        if (!sameTab) _history.Clear();
        bool push = sameTab && _selectedForm is not null && !ReferenceEquals(_selectedForm, hit.Form);
        await ShowFormAsync(hit.FormSet, hit.Form, push, NavigationKind.Search);
        if (MenuItemsList.ItemsSource is not IEnumerable<MenuItemInfo> rows || !rows.Contains(hit.Item)) return;
        MenuItemsList.SelectedItem = hit.Item; _selectedItem = hit.Item; UpdateInspectorForItem(hit.Item);
        MenuItemsList.ScrollIntoView(hit.Item);
        EngineStatusText.Text = $"已定位：{hit.PathText}";
    }

    // ---------------------------------------------------------------- Integrated real-firmware candidate parsing & EFI/config generation
    private async void GenerateButton_Click(object sender, RoutedEventArgs e) => await ShowGeneratorAsync();

    private async Task ShowGeneratorAsync()
    {
        if (_selectedRecord is not { IsVirtual: false, IsReady: true } record || !record.HasBuildableKit) return;
        StopNavigationMotion();
        ClearSourceHighlights();
        GuidePanel.Visibility = Visibility.Collapsed; InspectorPanel.Visibility = Visibility.Collapsed;
        GeneratorPanel.Visibility = Visibility.Visible; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Collapsed;
        HeaderPanel.Visibility = Visibility.Collapsed;
        GeneratorSourceBadgeText.Text = $"{record.DisplayName} · {record.KitAvailability}";
        GeneratorCandidatesPanel.Children.Clear();
        var buildable = record.Candidates.Where(c => c.Buildable).ToList();
        _selectedCandidate = buildable.FirstOrDefault(c => c.Verified) ?? buildable.FirstOrDefault();
        foreach (var c in buildable)
        {
            var rb = new RadioButton
            {
                GroupName = "GeneratorCandidate", Tag = c, FontSize = 13, MinHeight = 32, Padding = new Thickness(5, 2, 5, 2),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, MinWidth = 0,
                IsChecked = ReferenceEquals(c, _selectedCandidate),
                Content = new TextBlock { Text = $"{(c.Verified ? "已验证" : "未验证")}  ·  {c.Guid}", FontSize = 13, TextWrapping = TextWrapping.Wrap }
            };
            ToolTipService.SetToolTip(rb, c.Verified ? "可生成正式配方套件" : "只生成带 UNVERIFIED 警告的草稿；必须输入 UNDERSTAND");
            rb.Checked += GeneratorCandidate_Checked;
            GeneratorCandidatesPanel.Children.Add(rb);
        }
        GeneratorCandidatesEmptyText.Visibility = buildable.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        GeneratorProfileFullRadio.IsChecked = true;
        GeneratorConfirmBox.Text = "";
        GeneratorInfoBar.IsOpen = false; GeneratorProgress.IsActive = false; GeneratorProgress.Visibility = Visibility.Collapsed; GeneratorWorkingText.Text = "";
        if (record.Outputs.Count > 0) ShowGeneratedResult(record.Outputs[0], "最近一次输出"); else GeneratorResultPanel.Visibility = Visibility.Collapsed;
        RefreshGeneratorHistory(record);
        UpdateGeneratorSelection();
        UsbInfoBar.IsOpen = false; UsbResultText.Visibility = Visibility.Collapsed;
        UsbFormatCheck.IsChecked = false; UsbReplaceManagedCheck.IsChecked = true;
        GeneratorPanel.ChangeView(null, 0, null, true);
        await RefreshUsbDrivesAsync();
    }

    private void HideGenerator()
    {
        GeneratorPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible;
    }

    private void GeneratorBackButton_Click(object sender, RoutedEventArgs e) => HideGenerator();

    private void GeneratorCandidate_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true, Tag: KitCandidateInfo c } && !ReferenceEquals(c, _selectedCandidate))
        {
            _selectedCandidate = c; GeneratorConfirmBox.Text = ""; GeneratorInfoBar.IsOpen = false; UpdateGeneratorSelection();
        }
    }

    private void GeneratorProfile_Checked(object sender, RoutedEventArgs e)
    {
        if (GeneratorProfileHintText is null) return;
        GeneratorProfileHintText.Text = GeneratorProfileFullRadio?.IsChecked == true
            ? "生成 4 个 EFI、3 份配置、README 和清单。"
            : "生成 1 个 SREP EFI、3 份配置、README 和清单。";
        if (GeneratorRunButton is not null && GeneratorPanel.Visibility == Visibility.Visible) UpdateGeneratorRunState();
    }

    private void GeneratorConfirmBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateGeneratorRunState();

    private void UpdateGeneratorSelection()
    {
        var c = _selectedCandidate;
        if (c is null)
        {
            GeneratorCandidateDetailText.Text = "没有可生成的候选。";
            GeneratorUnverifiedPanel.Visibility = Visibility.Collapsed;
            UpdateGeneratorRunState(); return;
        }
        GeneratorCandidateDetailText.Text = $"{c.StatusLabel} · {c.Explanation}\n{c.ModuleName} → {c.LaunchTarget} · 配置 {c.ConfigSha256[..Math.Min(16, c.ConfigSha256.Length)]}…";
        GeneratorUnverifiedPanel.Visibility = c.Verified ? Visibility.Collapsed : Visibility.Visible;
        UpdateGeneratorRunState();
    }

    private void UpdateGeneratorRunState()
    {
        if (GeneratorRunButton is null) return;
        var c = _selectedCandidate;
        bool confirmed = c?.Verified == true || GeneratorConfirmBox.Text.Trim() == "UNDERSTAND";
        bool can = !_busy && GeneratorPanel.Visibility == Visibility.Visible && _selectedRecord is { IsVirtual: false, IsReady: true } r && r.HasBuildableKit && c?.Buildable == true && confirmed;
        GeneratorRunButton.IsEnabled = can;
        GeneratorProfileFullRadio.IsEnabled = !_busy && _selectedRecord is { IsReady: true } && c?.Buildable == true;
        GeneratorProfileSrepRadio.IsEnabled = !_busy && _selectedRecord is { IsReady: true } && c?.Buildable == true;
        UpdateUsbControls();
    }

    // ---------------------------------------------------------------- One-click tool USB creation
    private async Task RefreshUsbDrivesAsync()
    {
        if (_workspace is null) return;
        string previous = _selectedUsbDrive?.Letter ?? "";
        if (UsbRefreshButton is not null) UsbRefreshButton.IsEnabled = false;
        try
        {
            var drives = await _workspace.ListUsbDrivesAsync();
            _usbDrives = drives;
            UsbDriveCombo.ItemsSource = null;
            UsbDriveCombo.ItemsSource = _usbDrives;
            var pick = _usbDrives.FirstOrDefault(d => d.Letter.Equals(previous, StringComparison.OrdinalIgnoreCase)) ?? _usbDrives.FirstOrDefault();
            _selectedUsbDrive = pick;
            UsbDriveCombo.SelectedItem = pick;
            if (UsbWorkingText is not null)
                UsbWorkingText.Text = pick is null ? "未检测到可移动U盘。插入已格式化U盘后点击“刷新U盘”。" : "";
        }
        catch (Exception ex)
        {
            _usbDrives = new(); _selectedUsbDrive = null;
            UsbDriveCombo.ItemsSource = null;
            if (UsbWorkingText is not null) UsbWorkingText.Text = "";
            UsbInfoBar.Severity = InfoBarSeverity.Warning; UsbInfoBar.Title = "无法读取可移动U盘列表"; UsbInfoBar.Message = ex.Message; UsbInfoBar.IsOpen = true;
        }
        UpdateUsbControls();
    }

    private void UpdateUsbControls()
    {
        if (UsbMakeButton is null || UsbPermissionText is null) return;
        bool admin = MenuWorkspaceService.IsProcessElevated();
        UsbPermissionText.Text = admin
            ? "管理员权限已启用 · 只允许写入 Windows 报告为可移动的U盘，写入后逐文件回读校验。"
            : "未以管理员身份运行，U盘制作已禁用。请从发布版 BIOSMenuStudio.exe 启动，并在UAC选择“是”。";
        UsbPermissionText.Foreground = ToneFg(admin ? "green" : "amber");
        bool format = UsbFormatCheck?.IsChecked == true;
        UsbFormatWarningPanel.Visibility = format ? Visibility.Visible : Visibility.Collapsed;
        if (UsbRefreshButton is not null) UsbRefreshButton.IsEnabled = !_busy;
        if (UsbDriveCombo is not null) UsbDriveCombo.IsEnabled = !_busy && _usbDrives.Count > 0;
        if (UsbReplaceManagedCheck is not null) UsbReplaceManagedCheck.IsEnabled = !_busy && !format && _selectedUsbDrive is not null;
        if (UsbFormatCheck is not null) UsbFormatCheck.IsEnabled = !_busy && _selectedUsbDrive is not null;
        var c = _selectedCandidate; var d = _selectedUsbDrive;
        bool confirmed = c?.Verified == true || GeneratorConfirmBox?.Text.Trim() == "UNDERSTAND";
        bool compatible = d is not null && (format || d.IsFat32);
        UsbMakeButton.IsEnabled = !_busy && admin && GeneratorPanel.Visibility == Visibility.Visible
            && _selectedRecord is { IsVirtual: false, IsReady: true } r && r.HasBuildableKit && c?.Buildable == true && confirmed && d is not null && compatible;
    }

    private void UsbDriveCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UsbDriveCombo?.SelectedItem is UsbDriveInfo d)
        {
            _selectedUsbDrive = d;
            if (UsbInfoBar is not null) UsbInfoBar.IsOpen = false;
        }
        UpdateUsbControls();
    }

    private void UsbOption_Click(object sender, RoutedEventArgs e) => UpdateUsbControls();

    private async void UsbRefreshButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        UsbInfoBar.IsOpen = false;
        await RefreshUsbDrivesAsync();
    }

    private static bool UsbEraseInputMatches(string text, string expected)
        => (text.Trim().TrimEnd(':', '\\').ToUpperInvariant() + ":") == expected.ToUpperInvariant();

    private async void UsbMakeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _workspace is null || _selectedRecord is not { IsVirtual: false, IsReady: true } || _selectedCandidate is not { Buildable: true } || _selectedUsbDrive is not { } drive) return;
        bool format = UsbFormatCheck.IsChecked == true;
        string eraseConfirm = "";
        if (format)
        {
            string expected = drive.Letter;
            var box = new TextBox
            {
                PlaceholderText = $"输入 {expected} 确认", FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 14, MaxWidth = 260,
                HorizontalAlignment = HorizontalAlignment.Left, Height = 36, Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 14, 22, 32)),
                BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 105, 75, 31)), CornerRadius = new CornerRadius(7)
            };
            var panel = new StackPanel { Spacing = 9, Width = 430 };
            panel.Children.Add(new TextBlock { Text = $"目标：{drive.Letter}  {drive.Label} · {drive.FileSystem} · {drive.TotalGib:F1} GiB", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("primary"), TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = "将先格式化为 FAT32 卷标 BIOSTOOL，整个U盘的所有分区文件都会被清空，无法撤销。", FontSize = 12.5, Foreground = ToneFg("amber"), TextWrapping = TextWrapping.Wrap, LineHeight = 19 });
            panel.Children.Add(new TextBlock { Text = $"如确认清空此可移动U盘，请输入盘符 {expected}：", FontSize = 12, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(box);
            var dialog = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot, Title = $"格式化整个U盘 {expected}？", Content = panel,
                PrimaryButtonText = $"格式化并制作工具U盘", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close, IsPrimaryButtonEnabled = false
            };
            box.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = UsbEraseInputMatches(box.Text, expected);
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            if (!UsbEraseInputMatches(box.Text, expected)) return;
            eraseConfirm = expected;
        }
        await RunUsbWriterAsync(drive, format, eraseConfirm);
    }

    private async Task RunUsbWriterAsync(UsbDriveInfo drive, bool format, string eraseConfirm)
    {
        if (_workspace is null || _selectedRecord is not { IsVirtual: false, IsReady: true } record || _selectedCandidate is not { Buildable: true } candidate || _busy) return;
        if (!candidate.Verified && GeneratorConfirmBox.Text.Trim() != "UNDERSTAND") return;
        bool replaceManaged = UsbReplaceManagedCheck.IsChecked == true;
        string profile = GeneratorProfileFullRadio.IsChecked == true ? "full" : "srep";
        SetBusy(true);
        UsbInfoBar.IsOpen = false; UsbResultText.Visibility = Visibility.Collapsed;
        UsbProgress.IsActive = true; UsbProgress.Visibility = Visibility.Visible;
        UsbWorkingText.Text = format ? $"正在格式化 {drive.Letter} 并写入 {profile.ToUpperInvariant()} 工具套件…" : $"正在写入 {drive.Letter} 并逐文件回读校验…";
        EngineStatusText.Text = $"正在制作工具U盘 {drive.Letter} · {profile.ToUpperInvariant()} · {candidate.Guid}…";
        UsbWriteResult? written = null;
        try
        {
            var usb = await _workspace.WriteKitToUsbAsync(record, candidate, profile, drive.Letter, format, eraseConfirm, replaceManaged, !candidate.Verified);
            written = usb;
            string readyMessage = usb.Summary + "\n" + UsbReadyBootHint(usb);
            UsbInfoBar.Severity = InfoBarSeverity.Success; UsbInfoBar.Title = "工具U盘已制作完成，逐文件回读校验通过";
            UsbInfoBar.Message = readyMessage; UsbInfoBar.IsOpen = true;
            UsbResultText.Text = readyMessage; UsbResultText.Visibility = Visibility.Visible;
            EngineStatusText.Text = usb.Summary;
            await RefreshUsbDrivesAsync();
            GeneratorPanel.UpdateLayout();
            GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
        }
        catch (Exception ex)
        {
            UsbInfoBar.Severity = InfoBarSeverity.Error; UsbInfoBar.Title = "未完成工具U盘制作";
            UsbInfoBar.Message = ex.Message; UsbInfoBar.IsOpen = true;
            EngineStatusText.Text = "工具U盘制作失败：" + ex.Message;
            LogUiError("usb-write", ex);
        }
        finally
        {
            UsbProgress.IsActive = false; UsbProgress.Visibility = Visibility.Collapsed; UsbWorkingText.Text = "";
            SetBusy(false);
            UpdateUsbControls();
        }
        if (written is not null)
        {
            GeneratorPanel.UpdateLayout();
            GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
            await ShowUsbReadyRestartPromptAsync(written, drive);
        }
    }

    // ---------------------------------------------------------------- Tool USB ready: explicit restart prompt + F12 Boot Manager hint
    private static string UsbReadyBootHint(UsbWriteResult usb)
        => $"重启后，在开机自检（厂商 Logo）出现时连续按 F12，进入 Boot Manager（启动管理器），选择 U 盘 {usb.DriveLetter} {usb.Label} 启动。";

    private async Task<bool> ShowUsbReadyRestartPromptAsync(UsbWriteResult usb, UsbDriveInfo drive)
    {
        var body = new StackPanel { Spacing = 12, MaxWidth = 560 };
        var success = new StackPanel { Spacing = 4 };
        success.Children.Add(new TextBlock { Text = "写入并逐文件回读校验通过", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("green"), TextWrapping = TextWrapping.Wrap });
        success.Children.Add(new TextBlock { Text = usb.Summary, FontSize = 12, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, LineHeight = 18 });
        body.Children.Add(new Border { Background = ToneBg("green"), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 42, 106, 83)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9), Padding = new Thickness(13, 10, 13, 10), Child = success });

        var bootGrid = new Grid { ColumnSpacing = 14 };
        bootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var f12 = new Border { Width = 76, Height = 52, CornerRadius = new CornerRadius(10), Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 15, 60, 79)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 77, 170, 200)), BorderThickness = new Thickness(1.5), VerticalAlignment = VerticalAlignment.Top };
        f12.Child = new TextBlock { Text = "F12", FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 24, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 142, 235, 255)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        bootGrid.Children.Add(f12);
        var bootText = new StackPanel { Spacing = 4 };
        bootText.Children.Add(new TextBlock { Text = "重启后：开机时连续按 F12 进入 Boot Manager", FontSize = 15, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("primary"), TextWrapping = TextWrapping.Wrap });
        bootText.Children.Add(new TextBlock { Text = $"看到开机自检或厂商 Logo 时连续按 F12，进入 Boot Manager（启动管理器），然后选择本次制作的 U 盘：\n{drive.Letter} {usb.Label} · {usb.FileSystem}", FontSize = 12.5, Foreground = ToneFg("amber"), TextWrapping = TextWrapping.Wrap, LineHeight = 20 });
        Grid.SetColumn(bootText, 1); bootGrid.Children.Add(bootText);
        body.Children.Add(new Border { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 38, 31, 20)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 124, 88, 39)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 12, 14, 12), Child = bootGrid });
        body.Children.Add(new TextBlock { Text = $"请先保存其他程序中的工作。只有明确点击“立即重启”，Windows 才会在 {SystemRestartService.DelaySeconds} 秒后重启；选择“稍后重启”不会重启，程序会继续保留上方 F12 提示。", FontSize = 11.5, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, LineHeight = 18 });

        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = "工具 U 盘制作完成，是否立即重启？", Content = body,
            PrimaryButtonText = "立即重启", CloseButtonText = "稍后重启", DefaultButton = ContentDialogButton.Close
        };
        _usbReadyPromptDialog = dialog;
        _usbReadyPromptShownCount++;
        _lastUsbReadyPromptAction = "showing";
        EngineStatusText.Text = "工具U盘已完成 · 等待确认是否立即重启";
        try
        {
            var answer = await dialog.ShowAsync();
            return await ApplyUsbReadyRestartResultAsync(answer, usb, drive);
        }
        catch (Exception ex)
        {
            _lastUsbReadyPromptAction = "dialog-error=" + ex.Message;
            EngineStatusText.Text = "工具U盘已完成 · 无法显示重启提示，请手动重启并开机时连续按 F12";
            LogUiError("usb-ready-restart-prompt", ex);
            return false;
        }
        finally { _usbReadyPromptDialog = null; }
    }

    private async Task<bool> ApplyUsbReadyRestartResultAsync(ContentDialogResult answer, UsbWriteResult usb, UsbDriveInfo drive)
    {
        if (answer == ContentDialogResult.Primary)
        {
            _lastRestartPlan = SystemRestartService.DescribeRestartPlan();
            try
            {
                if (_restartRequestOverride is not null) await _restartRequestOverride();
                else SystemRestartService.RequestRestart();
                _restartRequestInvocationCount++;
                _lastUsbReadyPromptAction = "restart-requested";
                EngineStatusText.Text = $"已提交重启请求 · Windows 将在 {SystemRestartService.DelaySeconds} 秒后重启 · 开机时连续按 F12 进入 Boot Manager，选择 U 盘 {drive.Letter} {usb.Label}";
                return true;
            }
            catch (Exception ex)
            {
                _lastUsbReadyPromptAction = "restart-failed=" + ex.Message;
                UsbInfoBar.Severity = InfoBarSeverity.Error; UsbInfoBar.Title = "工具U盘已制作完成，但自动重启失败";
                UsbInfoBar.Message = $"{ex.Message} 请手动重启；开机时连续按 F12 进入 Boot Manager，选择 {drive.Letter} {usb.Label}。"; UsbInfoBar.IsOpen = true;
                EngineStatusText.Text = "工具U盘已完成 · 自动重启未提交 · 请手动重启并按 F12 选择U盘";
                LogUiError("usb-restart-request", ex);
                return false;
            }
        }
        _lastUsbReadyPromptAction = "later";
        if (GeneratorPanel.Visibility == Visibility.Visible) GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
        EngineStatusText.Text = $"工具U盘已完成 · 已选择稍后重启 · 开机时连续按 F12 进入 Boot Manager，选择 U 盘 {drive.Letter} {usb.Label}";
        return false;
    }

    private async void GeneratorRunButton_Click(object sender, RoutedEventArgs e) => await RunGeneratorAsync();

    private async Task RunGeneratorAsync()
    {
        if (_workspace is null || _selectedRecord is not { IsVirtual: false, IsReady: true } record || _selectedCandidate is not { Buildable: true } candidate || _busy) return;
        if (!candidate.Verified && GeneratorConfirmBox.Text.Trim() != "UNDERSTAND") return;
        string profile = GeneratorProfileFullRadio.IsChecked == true ? "full" : "srep";
        SetBusy(true);
        GeneratorProgress.IsActive = true; GeneratorProgress.Visibility = Visibility.Visible;
        GeneratorWorkingText.Text = profile == "full" ? "正在生成 Full v3.1 套件…" : "正在生成 SREP 套件…";
        GeneratorInfoBar.IsOpen = false; GeneratorRunButton.IsEnabled = false;
        EngineStatusText.Text = "正在调用冻结的 HWBootMaker v1.0.0：重新静态分析源快照并写入该源 outputs…";
        try
        {
            var output = await _workspace.GenerateKitAsync(record, candidate, profile, !candidate.Verified);
            _lastGenerated = output;
            GeneratorInfoBar.Severity = InfoBarSeverity.Success;
            GeneratorInfoBar.Title = "EFI 与配置已生成，逐文件校验通过";
            int efis = output.Files.Count(f => f.KindLabel == "EFI"), cfgs = output.Files.Count(f => f.KindLabel == "CFG");
            GeneratorInfoBar.Message = $"{output.StateLabel} · {output.ProfileLabel} · {efis} 个 EFI + {cfgs} 份配置，共 {output.Files.Count} 个文件。";
            GeneratorInfoBar.IsOpen = true;
            ShowGeneratedResult(output, "本次生成结果"); RefreshGeneratorHistory(record);
            EngineStatusText.Text = $"已生成 {output.ProfileLabel} · {efis} 个 EFI + {cfgs} 份配置 · SHA-256 校验通过";
        }
        catch (Exception ex)
        {
            GeneratorInfoBar.Severity = InfoBarSeverity.Error; GeneratorInfoBar.Title = "EFI / 配置生成失败，没有产生可用的输出";
            GeneratorInfoBar.Message = ex.Message; GeneratorInfoBar.IsOpen = true;
            EngineStatusText.Text = "生成失败：" + ex.Message;
        }
        finally
        {
            GeneratorProgress.IsActive = false; GeneratorProgress.Visibility = Visibility.Collapsed; GeneratorWorkingText.Text = "";
            SetBusy(false);
        }
    }

    private void ShowGeneratedResult(GeneratedKitInfo output, string prefix)
    {
        GeneratorResultPanel.Visibility = Visibility.Visible;
        GeneratorResultTitle.Text = $"{prefix} · {output.StateLabel} · {output.ProfileLabel}";
        GeneratorOutputPathText.Text = output.OutputDirectory;
        OpenOutputFolderButton.Tag = output.OutputDirectory;
        GeneratorFilesPanel.Children.Clear();
        foreach (var file in output.Files)
        {
            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var pill = new Border { Background = ToneBg(file.KindTone), CornerRadius = new CornerRadius(6), Padding = new Thickness(7, 2, 7, 2), Child = new TextBlock { Text = file.KindLabel, FontSize = 10, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg(file.KindTone) } };
            var path = new TextBlock { Text = file.Path, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 201, 225, 240)), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            ToolTipService.SetToolTip(path, file.Path);
            var size = new TextBlock { Text = file.SizeText, FontSize = 10.5, Foreground = ToneFg("dim"), VerticalAlignment = VerticalAlignment.Center };
            var sha = new TextBlock { Text = file.Sha256[..Math.Min(12, file.Sha256.Length)], FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 10, Foreground = ToneFg("gray"), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(path, 1); Grid.SetColumn(size, 2); Grid.SetColumn(sha, 3);
            row.Children.Add(pill); row.Children.Add(path); row.Children.Add(size); row.Children.Add(sha);
            GeneratorFilesPanel.Children.Add(new Border { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 8, 25, 36)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 24, 53, 70)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7), Padding = new Thickness(9, 6, 9, 6), Child = row });
        }
    }

    private void RefreshGeneratorHistory(SourceRecord record)
    {
        GeneratorHistoryPanel.Children.Clear();
        GeneratorHistoryCountText.Text = $"{record.Outputs.Count} 个套件";
        GeneratorHistoryEmptyText.Visibility = record.Outputs.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var output in record.Outputs)
        {
            var left = new StackPanel { Spacing = 2 };
            left.Children.Add(new TextBlock { Text = $"{output.StateLabel} · {output.ProfileLabel}", FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg(output.StateTone), TextWrapping = TextWrapping.Wrap, LineHeight = 18 });
            left.Children.Add(new TextBlock { Text = $"{output.CreatedLocal} · {output.CandidateGuid} · {output.SummaryLine}", FontSize = 11, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
            left.Children.Add(new TextBlock { Text = output.OutputDirectory, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 10.5, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 176, 202, 220)), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
            var button = new Button { Content = "复制输出目录", Tag = output.OutputDirectory, Padding = new Thickness(10, 5, 10, 5), MinHeight = 0, FontSize = 11, Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 22, 47, 65)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 42, 79, 104)), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            button.Click += OpenOutputFolderButton_Click;
            var grid = new Grid { ColumnSpacing = 10 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(button, 1); grid.Children.Add(left); grid.Children.Add(button);
            GeneratorHistoryPanel.Children.Add(new Border { Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 10, 26, 39)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 28, 55, 75)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 9, 12, 9), Child = grid });
        }
    }

    private async void OpenOutputFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string dir } && !string.IsNullOrWhiteSpace(dir)) await CopyTextAsync(dir, "生成输出目录路径");
    }

    // ---------------------------------------------------------------- Unlock-tool log analysis & modification history
    private void HistoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        HistoryInfoBar.IsOpen = false;
        ShowHistoryView();
    }

    private void ShowHistoryView()
    {
        if (_selectedRecord is not { IsVirtual: false, IsReady: true } record || _workspace is null) return;
        StopNavigationMotion(); ClearSourceHighlights();
        _historyObservedChange = null;
        GuidePanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed;
        InspectorPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Collapsed; HeaderPanel.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Visible;
        _unlockHistory = ModificationHistoryStore.Load(record);
        RefreshLatestCapturedState();
        RenderHistory();
        UpdateHeaderButtons();
        HistoryPanel.ChangeView(null, 0, null, true);
    }

    private void HideHistoryView()
    {
        HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Visible; HeaderPanel.Visibility = Visibility.Visible;
        UpdateHeaderButtons();
    }

    private void HistoryBackButton_Click(object sender, RoutedEventArgs e) => HideHistoryView();

    private void HistoryShowAllToggle_Click(object sender, RoutedEventArgs e) => RenderHistory();
    private void HistoryCompareButton_Click(object sender, RoutedEventArgs e) => ShowComparisonView();
    private void ComparisonBackButton_Click(object sender, RoutedEventArgs e) => ShowHistoryView();

    private void ComparisonModeToggle_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string mode }) return;
        _comparisonAgainstPrevious = mode.Equals("previous", StringComparison.Ordinal);
        RenderComparison();
        ComparisonPanel.ChangeView(null, 0, null, true);
    }

    private void ShowComparisonView()
    {
        if (_selectedRecord is not { IsVirtual: false, IsReady: true } || _latestStateSnapshot is null || _latestStateEvent is null) return;
        StopNavigationMotion(); ClearSourceHighlights();
        _historyObservedChange = null;
        GuidePanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed;
        InspectorPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Collapsed; HeaderPanel.Visibility = Visibility.Collapsed;
        ComparisonPanel.Visibility = Visibility.Visible;
        RenderComparison();
        UpdateHeaderButtons();
        ComparisonPanel.ChangeView(null, 0, null, true);
    }

    private void RenderComparison()
    {
        ComparisonRowsPanel.Children.Clear();
        if (_selectedRecord is not { IsVirtual: false } record || _latestStateSnapshot is null || _latestStateEvent is null) return;
        bool showPrevious = _comparisonAgainstPrevious;
        ComparisonDefaultsToggle.IsChecked = !showPrevious;
        ComparisonPreviousToggle.IsChecked = showPrevious;
        if (showPrevious)
        {
            bool hasPrevious = !_latestStateEvent.IsBaselineSnapshot
                && !string.IsNullOrWhiteSpace(_latestStateEvent.PreviousSnapshotEventId);
            ComparisonTitleText.Text = "上一次采集 vs 本次采集";
            ComparisonFootnoteText.Text = "上一次采集是同一固件按采集时间排序的前一份带状态 BIOSSTATE 快照；逐字段只读比较，不写NVRAM/SPI。";
            if (!hasPrevious)
            {
                ComparisonSourceText.Text = $"{record.DisplayName} · 最新 BIOSSTATE 快照 {_latestStateEvent.CaptureLabel} · 本地只读比较";
                ComparisonHeadlineText.Text = "这是当前第一份可比较的状态快照，还没有上一次采集可对比";
                ComparisonSummaryText.Text = $"本次采集 {_latestStateEvent.CaptureLabel} 已作为基线保存。再采集一次后，可回到这里切到“与上一次采集对比”；现在可切回“与 BIOS 默认值对比”。";
                ComparisonEmptyPanel.Visibility = Visibility.Visible;
                ComparisonEmptyText.Text = "暂无更早的同固件 BIOSSTATE 快照。本次采集已归档，等待下一次采集形成相邻对比。";
                return;
            }
            var changes = _latestStateEvent.Changes
                .OrderBy(c => c.MenuPath, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Offset).ToList();
            ComparisonSourceText.Text = $"{record.DisplayName} · 本次 {_latestStateEvent.CaptureLabel} · 上一次 {_latestStateEvent.PreviousCaptureLabel} · 本地只读比较";
            ComparisonHeadlineText.Text = changes.Count > 0
                ? $"与上一次采集 {_latestStateEvent.PreviousCaptureLabel} 相比，发现 {changes.Count:N0} 项设置变化"
                : $"与上一次采集 {_latestStateEvent.PreviousCaptureLabel} 相比，已保存设置没有变化";
            ComparisonSummaryText.Text = $"本次采集 {_latestStateEvent.CaptureLabel}、上一次采集 {_latestStateEvent.PreviousCaptureLabel}，对相邻两份 BIOSSTATE 快照逐字段比较：原始变量变化 {_latestStateEvent.RawChangedVariableCount} 个，映射为 {changes.Count:N0} 项可读菜单设置差异。下方列出全部差异，其余字段一致。";
            ComparisonEmptyPanel.Visibility = changes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (changes.Count == 0) ComparisonEmptyText.Text = "相邻两次采集的所有已解码菜单字段一致，本次没有新增已保存设置变化。";
            foreach (var change in changes) ComparisonRowsPanel.Children.Add(BuildPreviousComparisonRow(change));
            return;
        }
        ComparisonTitleText.Text = "固件默认值 vs 当前采集值";
        ComparisonFootnoteText.Text = "默认值来自当前固件目录的 IFR 声明；当前值来自最新 BIOSSTATE 快照。只读比较，不写NVRAM/SPI。";
        var mapped = _latestStateSnapshot.Fields.Where(f => f.MappedToMenu).ToList();
        var compared = mapped.Where(f => f.HasDefault).ToList();
        int same = compared.Count(f => f.MatchesDefault);
        var different = compared.Where(f => !f.MatchesDefault)
            .OrderBy(f => f.MenuPath, StringComparer.OrdinalIgnoreCase).ThenBy(f => f.Offset).ToList();
        ComparisonSourceText.Text = $"{record.DisplayName} · 最新 BIOSSTATE 快照 {_latestStateEvent.CaptureLabel} · 本地只读比较";
        ComparisonHeadlineText.Text = $"已比较 {compared.Count:N0} 项：{same:N0} 项与默认一致，{different.Count:N0} 项与默认不同";
        ComparisonSummaryText.Text = $"另有 {mapped.Count(f => !f.HasDefault):N0} 项固件未声明显式默认值，未纳入比较。下方列出全部 {different.Count:N0} 项与默认不同的设置；其余一致项以本行计数为准。";
        ComparisonEmptyPanel.Visibility = different.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (different.Count == 0) ComparisonEmptyText.Text = "所有具有显式 IFR 默认值的字段，当前采集值都与默认一致。";
        foreach (var field in different) ComparisonRowsPanel.Children.Add(BuildComparisonRow(field));
    }

    private Border BuildPreviousComparisonRow(ModificationChange change)
    {
        string label = string.IsNullOrWhiteSpace(change.Label) ? change.CatalogPrompt : change.Label;
        var text = new StackPanel { Spacing = 3 };
        text.Children.Add(new TextBlock { Text = label, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("primary"), TextWrapping = TextWrapping.Wrap });
        text.Children.Add(new TextBlock { Text = $"{change.MenuPath} · {change.VarName}+{change.OffsetHex}{(change.HiddenFormSet ? " · 固件隐藏页" : "")}", FontSize = 10.5, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
        text.Children.Add(new TextBlock { Text = $"上一次（{change.PreviousObservedAt}）    {change.OldDisplay}", FontSize = 11.5, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
        text.Children.Add(new TextBlock { Text = $"本次（{change.ObservedAt}）    {change.NewDisplay}", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("amber"), TextWrapping = TextWrapping.Wrap });

        var locate = new Button
        {
            Content = "定位", Tag = change, Padding = new Thickness(12, 5, 12, 5), MinHeight = 0, MinWidth = 0, FontSize = 12, CornerRadius = new CornerRadius(7),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 23, 61, 74)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 45, 106, 120)),
            BorderThickness = new Thickness(1), Foreground = ToneFg("cyan"), VerticalAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(locate, "打开 BIOS 菜单并定位到此设置项，检查器显示本次历史采集值与上次变化");
        locate.Click += ComparisonLocateButton_Click;
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(text);
        Grid.SetColumn(locate, 1); row.Children.Add(locate);
        return new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 12, 27, 42)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 31, 63, 87)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(15, 12, 15, 12), Child = row
        };
    }

    private Border BuildComparisonRow(BiosStateField field)
    {
        var text = new StackPanel { Spacing = 3 };
        text.Children.Add(new TextBlock { Text = field.Label, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("primary"), TextWrapping = TextWrapping.Wrap });
        text.Children.Add(new TextBlock { Text = $"{field.MenuPath} · {field.VarName}+{field.OffsetHex}{(field.HiddenFormSet ? " · 固件隐藏页" : "")}", FontSize = 10.5, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
        text.Children.Add(new TextBlock { Text = $"默认    {field.DefaultDisplay}", FontSize = 11.5, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
        text.Children.Add(new TextBlock { Text = $"当前    {field.Display}", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("amber"), TextWrapping = TextWrapping.Wrap });

        var change = BuildComparisonChange(field, _latestStateEvent!);
        var locate = new Button
        {
            Content = "定位", Tag = change, Padding = new Thickness(12, 5, 12, 5), MinHeight = 0, MinWidth = 0, FontSize = 12, CornerRadius = new CornerRadius(7),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 23, 61, 74)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 45, 106, 120)),
            BorderThickness = new Thickness(1), Foreground = ToneFg("cyan"), VerticalAlignment = VerticalAlignment.Center
        };
        ToolTipService.SetToolTip(locate, "打开 BIOS 菜单并定位到此设置项，检查器显示当前采集值");
        locate.Click += ComparisonLocateButton_Click;
        var row = new Grid { ColumnSpacing = 12 };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(text);
        Grid.SetColumn(locate, 1); row.Children.Add(locate);
        return new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 12, 27, 42)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 31, 63, 87)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(15, 12, 15, 12), Child = row
        };
    }

    private static ModificationChange BuildComparisonChange(BiosStateField field, UnlockHistoryEvent ev) => new()
    {
        Key = field.Key, VarName = field.VarName, VarGuid = field.VarGuid, VarStoreId = field.VarStoreId, Offset = field.Offset,
        OffsetHex = field.OffsetHex, SizeBits = field.SizeBits, Kind = field.Kind, QuestionId = field.QuestionId, Label = field.Label,
        Category = field.Category, CatalogPrompt = field.CatalogPrompt, FormSetGuid = field.FormSetGuid, FormSetTitle = field.FormSetTitle,
        HiddenFormSet = field.HiddenFormSet, FormId = field.FormId, FormTitle = field.FormTitle, MenuPath = field.MenuPath,
        OldRaw = field.DefaultRaw?.ToString(CultureInfo.InvariantCulture) ?? "", NewRaw = field.Raw.ToString(CultureInfo.InvariantCulture),
        OldDisplay = field.DefaultDisplay, NewDisplay = field.Display,
        OldHex = field.DefaultRaw?.ToString("X", CultureInfo.InvariantCulture) ?? "", NewHex = field.RawHex,
        PreviousObservedAt = "固件 IFR 默认值", ObservedAt = ev.CaptureLabel
    };

    private async void ComparisonLocateButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ModificationChange change }) await LocateHistoryChangeAsync(change);
    }

    private static DateTimeOffset HistoryTime(UnlockHistoryEvent ev)
        => DateTimeOffset.TryParse(ev.CapturedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t.ToUniversalTime() : DateTimeOffset.MinValue;

    /// <summary>Load the most recent saved BIOSSTATE capture for this firmware and compare it to IFR defaults without writing anything.</summary>
    private void RefreshLatestCapturedState()
    {
        _latestStateSnapshot = null; _latestStateEvent = null;
        _defaultCompared = _defaultDifferent = _defaultUnavailable = 0;
        _comparisonAgainstPrevious = false;
        if (_selectedRecord is not { IsVirtual: false } record || _catalog is null || _unlockHistory is null) return;
        try
        {
            var ev = _unlockHistory.Events.Where(e => e.HasStateSnapshot).OrderByDescending(HistoryTime).FirstOrDefault();
            if (ev is null) return;
            var snapshot = ModificationHistoryStore.LoadSnapshot(record, ev.Id);
            if (snapshot is null) return;
            // Older snapshots did not persist comparison flags. Re-decode from their stored raw variables
            // with the current catalog so existing history is comparable without modifying evidence.
            if (!snapshot.Fields.Any(f => f.HasDefault)) UnlockLogAnalyzer.RefreshDecodedFields(snapshot, _catalog);
            if (snapshot.Fields.Count == 0) return;
            _latestStateSnapshot = snapshot; _latestStateEvent = ev;
            var mapped = snapshot.Fields.Where(f => f.MappedToMenu).ToList();
            _defaultCompared = mapped.Count(f => f.HasDefault);
            _defaultDifferent = mapped.Count(f => f.HasDefault && !f.MatchesDefault);
            _defaultUnavailable = mapped.Count(f => !f.HasDefault);
        }
        catch (Exception ex) { LogUiError("refresh-default-comparison", ex); }
    }

    private BiosStateField? FindCapturedField(MenuItemInfo item)
    {
        if (_latestStateSnapshot is null || _selectedFormSet is null || _selectedForm is null) return null;
        string qid = (item.QuestionId ?? "").Trim();
        string offset = HistoryHex(item.VarOffset);
        if (qid.Length == 0 || offset.Length == 0) return null;
        string prompt = (item.Prompt ?? "").Trim();
        var physical = _latestStateSnapshot.Fields.Where(f => f.MappedToMenu
            && f.QuestionId.Equals(qid, StringComparison.OrdinalIgnoreCase)
            && HistoryHex(f.OffsetHex) == offset
            && (item.Size is null || f.SizeBits == item.Size.Value)).ToList();
        return physical.FirstOrDefault(f => f.FormSetGuid.Equals(_selectedFormSet.Guid, StringComparison.OrdinalIgnoreCase)
                && f.FormId.Equals(_selectedForm.FormId, StringComparison.OrdinalIgnoreCase)
                && (f.CatalogPrompt == prompt || f.Label == prompt))
            ?? physical.FirstOrDefault(f => f.CatalogPrompt == prompt || f.Label == prompt)
            ?? physical.FirstOrDefault(f => f.FormSetGuid.Equals(_selectedFormSet.Guid, StringComparison.OrdinalIgnoreCase)
                && f.FormId.Equals(_selectedForm.FormId, StringComparison.OrdinalIgnoreCase));
    }

    private void RenderHistory()
    {
        if (_selectedRecord is not { IsVirtual: false } record || _unlockHistory is null)
        {
            HistoryEventsPanel.Children.Clear(); HistoryEmptyPanel.Visibility = Visibility.Visible;
            return;
        }
        var doc = _unlockHistory;
        var events = doc.Events.OrderByDescending(HistoryTime).ThenByDescending(e => e.ImportedUtc, StringComparer.Ordinal).ToList();
        int snapshots = events.Count(e => e.HasStateSnapshot);
        int changes = events.Sum(e => e.Changes.Count);
        int unlocked = events.Count(e => e.RuntimeUnlockApplied);
        HistorySourceBadgeText.Text = $"{record.DisplayName} · BIOS {(UnlockLogAnalyzer.VersionFromRecord(record) is var v && v.Length > 0 ? v : "版本未标注")} · 本地日志分析";
        HistoryTotalsText.Text = $"{events.Count} 批次 · {snapshots} 份快照 · {changes} 项变化";
        if (events.Count == 0)
        {
            HistoryHeadlineText.Text = "尚未分析日志";
            HistoryOverviewText.Text = "选择原解锁工具或状态采集器所在的文件夹，自动识别并关联到对应版本固件。";
        }
        else
        {
            var latest = events[0];
            HistoryHeadlineText.Text = changes > 0
                ? $"记录到 {changes} 项设置修改 · {unlocked} 个批次含内存解锁证据"
                : unlocked > 0 ? $"已归档 {events.Count} 个批次，含 {unlocked} 个内存解锁证据" : $"已归档 {events.Count} 个批次，暂未发现设置变化";
            HistoryOverviewText.Text = $"最新批次 {latest.CaptureLabel} · {(latest.HasStateSnapshot ? $"解码 {latest.DecodedFieldCount:N0} 个菜单字段" : "无状态快照")} · {latest.MatchReason}";
        }
        HistoryEmptyPanel.Visibility = events.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HistoryEventsPanel.Children.Clear();
        if (events.Count == 0) { HistoryShowAllToggle.Visibility = Visibility.Collapsed; HistoryCompareButton.Visibility = Visibility.Collapsed; return; }

        HistoryCompareButton.Visibility = _latestStateSnapshot is not null && _latestStateEvent is not null ? Visibility.Visible : Visibility.Collapsed;
        HistoryCompareButton.Content = _defaultDifferent > 0 ? $"默认值 vs 当前值 · {_defaultDifferent} 项不同" : "默认值 vs 当前值";

        bool showAll = HistoryShowAllToggle.IsChecked == true;
        var latestEvent = events[0];
        var important = events.Where(e => e.Changes.Count > 0 || e.IsBaselineSnapshot || !e.HasStateSnapshot || ReferenceEquals(e, latestEvent)).ToList();
        HistoryShowAllToggle.Visibility = events.Count > important.Count ? Visibility.Visible : Visibility.Collapsed;
        HistoryShowAllToggle.Content = showAll ? $"仅看关键批次（{important.Count}）" : $"显示全部 {events.Count} 个批次";
        foreach (var ev in showAll ? events : important) HistoryEventsPanel.Children.Add(BuildHistoryCard(ev));
    }

    private Border BuildHistoryCard(UnlockHistoryEvent ev)
    {
        var root = new StackPanel { Spacing = 7 };
        var header = new Grid { ColumnSpacing = 12 };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var heading = new StackPanel { Spacing = 2 };
        heading.Children.Add(new TextBlock { Text = ev.CaptureLabel, FontSize = 15.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("cyan") });
        heading.Children.Add(new TextBlock { Text = ev.SourceFolder, FontSize = 10.5, Foreground = ToneFg("dim"), TextTrimming = TextTrimming.CharacterEllipsis, IsTextSelectionEnabled = false });
        header.Children.Add(heading);

        string pillText, pillTone;
        if (!ev.HasStateSnapshot) { pillText = "仅解锁/启动日志"; pillTone = "blue"; }
        else if (ev.IsBaselineSnapshot) { pillText = "基线快照"; pillTone = "blue"; }
        else if (ev.Changes.Count > 0) { pillText = $"修改 {ev.Changes.Count} 项"; pillTone = "amber"; }
        else if (ev.RawChangedVariableCount > 0) { pillText = $"原始变量变化 {ev.RawChangedVariableCount}"; pillTone = "amber"; }
        else { pillText = "无设置变化"; pillTone = "green"; }
        var pill = new Border
        {
            Background = ToneBg(pillTone), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 3, 8, 3), VerticalAlignment = VerticalAlignment.Top,
            Child = new TextBlock { Text = pillText, FontSize = 10.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg(pillTone) }
        };
        Grid.SetColumn(pill, 1); header.Children.Add(pill);
        root.Children.Add(header);

        void AddLine(string tag, string text, string tone)
        {
            var line = new Grid { ColumnSpacing = 8 };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.Children.Add(new TextBlock { Text = tag, FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg(tone), Margin = new Thickness(0, 1, 0, 0) });
            var body = new TextBlock { Text = text, FontSize = 12.5, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, LineHeight = 18 };
            Grid.SetColumn(body, 1); line.Children.Add(body); root.Children.Add(line);
        }

        if (ev.HasSrepLog) AddLine("解锁", ev.UnlockSummary, ev.RuntimeUnlockApplied ? "green" : "amber");
        if (ev.HasLauncherLog) AddLine("流程", ev.LaunchSummary, ev.LaunchFlow == "failed" ? "red" : ev.LaunchFlow == "collector_launched" ? "green" : "blue");
        if (ev.KitToolVersion.Length > 0)
            AddLine("工具", $"HWBootMaker {ev.KitToolVersion} · {ev.KitProfile} · 候选 {ev.KitCandidateGuid}", "violet");
        if (ev.HasStateSnapshot)
        {
            AddLine("状态", $"{ev.StateSourceKind} · {ev.StateStatus} · {ev.VariableCount} 个变量 → {ev.DecodedFieldCount:N0} 个菜单字段", "cyan");
            if (ev.IsBaselineSnapshot) AddLine("对比", $"基线快照 · 后续批次与 {ev.CaptureLabel} 比较", "blue");
            else if (ev.Changes.Count > 0) AddLine("修改", $"较 {ev.PreviousCaptureLabel} 有 {ev.Changes.Count} 项已保存设置发生变化", "amber");
            else if (ev.RawChangedVariableCount > 0) AddLine("变化", $"原始变量 {string.Join("、", ev.RawChangedVariables.Take(4))} 有字节变化，但未映射到可显示的菜单项", "amber");
            else AddLine("对比", $"较 {ev.PreviousCaptureLabel} 无设置变化（原始变量字节一致）", "green");
        }
        else if (!string.IsNullOrWhiteSpace(ev.StateStatus)) AddLine("状态", ev.StateStatus, "dim");
        else AddLine("日志", "仅解锁/启动日志，无可比较的状态快照", "dim");
        foreach (var warning in ev.Warnings.Distinct()) AddLine("注意", warning, "amber");

        foreach (var c in ev.Changes)
        {
            var changePanel = new StackPanel { Spacing = 2 };
            changePanel.Children.Add(new TextBlock { Text = c.Label, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("primary"), TextWrapping = TextWrapping.Wrap });
            changePanel.Children.Add(new TextBlock { Text = $"{c.OldDisplay}   →   {c.NewDisplay}", FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("amber"), TextWrapping = TextWrapping.Wrap });
            changePanel.Children.Add(new TextBlock { Text = $"{c.MenuPath} · {c.VarName}+{c.OffsetHex}{(c.HiddenFormSet ? " · 固件隐藏页" : "")}", FontSize = 10.5, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 16 });
            var change = new Border
            {
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 9, 25, 39)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 28, 59, 82)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 8, 10, 9)
            };
            var row = new Grid { ColumnSpacing = 10 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(changePanel);
            var locate = new Button
            {
                Content = "定位", Tag = c, Padding = new Thickness(12, 5, 12, 5), MinHeight = 0, MinWidth = 0, FontSize = 12, CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 23, 61, 74)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 45, 106, 120)),
                BorderThickness = new Thickness(1), Foreground = ToneFg("cyan"), VerticalAlignment = VerticalAlignment.Center
            };
            ToolTipService.SetToolTip(locate, "关闭修改记录，在 BIOS 菜单中定位并选中这一项");
            locate.Click += HistoryLocateButton_Click;
            Grid.SetColumn(locate, 1); row.Children.Add(locate);
            change.Child = row; root.Children.Add(change);
        }

        var footer = new Grid { ColumnSpacing = 10, Margin = new Thickness(0, 2, 0, 0) };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(new TextBlock { Text = "匹配依据：" + ev.MatchReason, FontSize = 10.5, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        var evidence = new Button
        {
            Content = "查看日志证据", Tag = ev, Padding = new Thickness(10, 4, 10, 4), MinHeight = 0, MinWidth = 0, FontSize = 11, CornerRadius = new CornerRadius(7),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 19, 40, 59)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 41, 67, 90)),
            BorderThickness = new Thickness(1), Foreground = ToneFg("gray"), VerticalAlignment = VerticalAlignment.Center
        };
        evidence.Click += HistoryEvidenceButton_Click;
        Grid.SetColumn(evidence, 1); footer.Children.Add(evidence);
        root.Children.Add(footer);
        return new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 12, 27, 42)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 31, 63, 87)),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11), Padding = new Thickness(15, 12, 15, 12), Child = root
        };
    }

    private async void HistoryEvidenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: UnlockHistoryEvent ev } || _selectedRecord is null) return;
        string evidenceRoot = Path.Combine(ModificationHistoryStore.EventDirectory(_selectedRecord, ev.Id), "evidence");
        var files = ev.EvidenceFiles.Select(f => new EvidencePreviewItem
        {
            Label = f.RelativePath, RelativePath = f.RelativePath, Size = f.Size, Sha256 = f.Sha256,
            FullPath = Path.GetFullPath(Path.Combine(evidenceRoot, f.RelativePath.Replace('/', Path.DirectorySeparatorChar)))
        }).Where(f => File.Exists(f.FullPath)).ToList();
        if (files.Count == 0)
        {
            HistoryInfoBar.Severity = InfoBarSeverity.Error; HistoryInfoBar.Title = "证据副本不存在";
            HistoryInfoBar.Message = "受管证据目录缺失；原日志未被修改，可重新导入原文件夹。"; HistoryInfoBar.IsOpen = true;
            return;
        }
        HistoryInfoBar.IsOpen = false;

        // Read-only in-app evidence viewer. It never launches Explorer or any other external program,
        // so it is unaffected by shell activation permissions and cannot trigger 0xc0000142.
        var chooser = new ComboBox
        {
            ItemsSource = files, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            FontSize = 12.5, MaxDropDownHeight = 300
        };
        var meta = new TextBlock { FontSize = 11, Foreground = ToneFg("dim"), TextWrapping = TextWrapping.Wrap, LineHeight = 17 };
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, IsSpellCheckEnabled = false,
            FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11.5, Padding = new Thickness(12),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 7, 18, 29)), Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 195, 216, 232)),
            BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 29, 60, 82)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8)
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(preview, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(preview, ScrollBarVisibility.Auto);
        string currentContent = "", currentFile = "";
        var copyStatus = new TextBlock { FontSize = 11, Foreground = ToneFg("dim"), VerticalAlignment = VerticalAlignment.Center, Text = "只读预览；副本与原日志已核对 SHA-256" };
        void ShowSelectedEvidence()
        {
            if (chooser.SelectedItem is not EvidencePreviewItem item) return;
            var (content, detail) = BuildEvidencePreview(item);
            currentContent = content; currentFile = item.FullPath;
            meta.Text = detail; preview.Text = content;
            preview.Select(0, 0);
        }
        chooser.SelectionChanged += (_, _) => ShowSelectedEvidence();
        ShowSelectedEvidence();

        async Task CopyEvidenceAsync(string text, string what)
        {
            try
            {
                var package = new DataPackage(); package.SetText(text); Clipboard.SetContent(package); Clipboard.Flush();
                copyStatus.Text = $"已复制{what}到剪贴板"; EngineStatusText.Text = $"已复制{what}到剪贴板";
            }
            catch (Exception ex) { copyStatus.Text = "复制失败：" + ex.Message; }
            await Task.CompletedTask;
        }
        Button MakeEvidenceButton(string text, string tip)
        {
            var button = new Button
            {
                Content = text, Padding = new Thickness(12, 5, 12, 5), MinHeight = 0, MinWidth = 0, FontSize = 12, CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 19, 40, 59)), BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 41, 67, 90)),
                BorderThickness = new Thickness(1), Foreground = ToneFg("cyan")
            };
            ToolTipService.SetToolTip(button, tip);
            return button;
        }
        var copyContent = MakeEvidenceButton("复制当前内容", "复制正在查看的文本或二进制十六进制预览");
        var copyPath = MakeEvidenceButton("复制文件路径", "复制此证据副本的完整路径");
        copyContent.Click += async (_, _) => await CopyEvidenceAsync(currentContent, "当前证据内容");
        copyPath.Click += async (_, _) => await CopyEvidenceAsync(currentFile, "证据文件路径");
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        actions.Children.Add(copyContent); actions.Children.Add(copyPath);
        var footer = new Grid { ColumnSpacing = 10 };
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        footer.Children.Add(copyStatus); Grid.SetColumn(actions, 1); footer.Children.Add(actions);
        var layout = new Grid { Width = 760, Height = 520, RowSpacing = 8 };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.Children.Add(chooser);
        Grid.SetRow(meta, 1); layout.Children.Add(meta);
        Grid.SetRow(preview, 2); layout.Children.Add(preview);
        Grid.SetRow(footer, 3); layout.Children.Add(footer);
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = $"日志证据 · {ev.CaptureLabel} · {files.Count} 个文件", Content = layout,
            CloseButtonText = "关闭", DefaultButton = ContentDialogButton.Close, MinWidth = 800, MaxWidth = 860
        };
        _evidenceDialog = dialog;
        var selected = (EvidencePreviewItem)chooser.SelectedItem;
        _evidenceDialogSummary = $"title={dialog.Title}; files={files.Count}; selected={selected.RelativePath}; preview_chars={currentContent.Length}";
        try { await dialog.ShowAsync(); }
        finally { _evidenceDialog = null; }
    }

    private static (string Content, string Meta) BuildEvidencePreview(EvidencePreviewItem item)
    {
        string sha = item.Sha256.Length > 24 ? item.Sha256[..24] + "…" : item.Sha256;
        string head = $"{item.RelativePath} · {item.Size:N0} 字节 · SHA-256 {sha}\n副本：{item.FullPath}";
        string ext = Path.GetExtension(item.FullPath).ToLowerInvariant();
        bool text = ext is ".txt" or ".log" or ".json" or ".tsv" or ".md" or ".cfg" or ".ini" or ".xml" or ".csv";
        const int textLimit = 131072, hexPreview = 512;
        using var fs = new FileStream(item.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        int take = (int)Math.Min(text ? textLimit : hexPreview, Math.Min(fs.Length, int.MaxValue));
        var buffer = new byte[take]; int read = 0; while (read < take) { int n = fs.Read(buffer, read, take - read); if (n <= 0) break; read += n; }
        if (text)
        {
            string content = Encoding.UTF8.GetString(buffer, 0, read).TrimStart('\uFEFF');
            bool cut = fs.Length > read;
            return (content, head + $"\n文本只读预览{(cut ? $" · 文件较长，仅显示前 {read:N0} 字节" : "")}");
        }
        var hex = new StringBuilder();
        for (int off = 0; off < read; off += 16)
        {
            hex.Append(off.ToString("X8")).Append("  ");
            for (int j = 0; j < 16; j++) hex.Append(j + off < read ? $"{buffer[off + j]:X2} " : "   ");
            hex.Append(" ");
            for (int j = 0; j < 16 && j + off < read; j++) { byte b = buffer[off + j]; hex.Append(b >= 32 && b < 127 ? (char)b : '.'); }
            hex.Append('\n');
        }
        return (hex.ToString(), head + $"\n二进制证据 · 只读显示前 {read} 字节（共 {item.Size:N0} 字节）的十六进制与文本侧栏");
    }

    private static string HistoryHex(string? s)
    {
        string t = (s ?? "").Trim();
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        return ulong.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var n) ? "0x" + n.ToString("x", CultureInfo.InvariantCulture) : "";
    }

    private async void HistoryLocateButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: ModificationChange change }) await LocateHistoryChangeAsync(change);
    }

    private async Task<bool> LocateHistoryChangeAsync(ModificationChange change)
    {
        if (_catalog is null) return false;
        var fs = _catalog.FormSets.FirstOrDefault(x => x.Guid.Equals(change.FormSetGuid, StringComparison.OrdinalIgnoreCase) && x.HiddenByFirmwareTable == change.HiddenFormSet);
        var form = fs?.Forms.FirstOrDefault(x => x.FormId.Equals(change.FormId, StringComparison.OrdinalIgnoreCase));
        var item = form?.Items.FirstOrDefault(i => (i.QuestionId ?? "").Equals(change.QuestionId, StringComparison.OrdinalIgnoreCase)
            && HistoryHex(i.VarOffset) == HistoryHex(change.OffsetHex) && (i.Prompt ?? "").Trim() == change.CatalogPrompt);
        if (fs is null || form is null || item is null)
        {
            HistoryInfoBar.Severity = InfoBarSeverity.Error; HistoryInfoBar.Title = "当前固件目录里找不到对应菜单项";
            HistoryInfoBar.Message = $"日志属于 BIOS {UnlockLogAnalyzer.VersionFromRecord(_selectedRecord!)}，但当前源目录不含该字段的定位信息。"; HistoryInfoBar.IsOpen = true;
            if (ComparisonPanel.Visibility == Visibility.Visible) await ShowMessageAsync(HistoryInfoBar.Title, HistoryInfoBar.Message);
            return false;
        }
        HideHistoryView();
        await NavigateToHitAsync(new SearchHit(fs, form, item, change.MenuPath), change);
        EngineStatusText.Text = $"已定位：{change.Label} · {change.OldDisplay} → {change.NewDisplay}";
        return true;
    }

    private void SetHistoryBusy(bool busy)
    {
        HistoryImportButton.IsEnabled = !busy; HistoryBackButton.IsEnabled = !busy;
        HistoryProgress.IsActive = busy; HistoryProgress.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        HistoryImportButtonText.Text = busy ? "正在分析日志…" : "导入日志文件夹";
    }

    private async void HistoryImportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy || _workspace is null || _selectedRecord is not { IsVirtual: false, IsReady: true }) return;
        string? folder;
        try { folder = await NativeFileDialog.PickFolderAsync(WinRT.Interop.WindowNative.GetWindowHandle(this)); }
        catch (Exception ex) { await ShowMessageAsync("无法选择日志文件夹", ex.Message); return; }
        if (!string.IsNullOrWhiteSpace(folder)) await ImportUnlockLogsFromFolderAsync(folder);
    }

    private async Task<UnlockLogImportResult?> ImportUnlockLogsFromFolderAsync(string folder, bool automatic = false, SourceRecord? preferredRecord = null)
    {
        _lastImportErrorMessage = "";
        var current = preferredRecord ?? _selectedRecord;
        if (_busy || _workspace is null || current is not { IsVirtual: false, IsReady: true }) return null;
        SetBusy(true); SetHistoryBusy(true); HistoryInfoBar.IsOpen = false;
        EngineStatusText.Text = automatic ? "可移动盘发现解锁工具：正在自动导入并对比 BIOS 状态快照…" : "正在读取解锁工具日志并对比 BIOS 状态快照…";
        try
        {
            var result = await _workspace.ImportUnlockLogsAsync(folder, current);
            var target = result.PrimaryRecord ?? current;
            SetBusy(false); SetHistoryBusy(false);
            if (automatic && result.AddedEvents.Count == 0)
            {
                // Automatic rechecks must not keep dragging the user back to the history page.
                string duplicateText = $"已自动识别 {target.DisplayName} 的工具U盘日志，但 {result.SkippedDuplicates} 个批次已经导入过；历史仍为 {result.TotalEvents} 个批次，没有重复追加。";
                if (HeaderPanel.Visibility == Visibility.Visible)
                    ShowHeaderInfo(InfoBarSeverity.Informational, "工具U盘日志已存在，未重复导入", duplicateText);
                ShowTransientToast("已识别工具U盘 · 日志已导入过", "\uE73E");
                EngineStatusText.Text = duplicateText;
                return result;
            }
            _suppressSelection = true; SourceList.SelectedItem = target; _suppressSelection = false;
            if (!ReferenceEquals(target, _selectedRecord) || _catalog is null) await DisplayRecordAsync(target);
            ShowHistoryView();
            HistoryInfoBar.Severity = result.Warnings.Count > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success;
            if (result.AddedEvents.Count > 0)
            {
                int addedChanges = result.AddedEvents.Sum(e => e.Changes.Count);
                HistoryInfoBar.Title = $"已分析并归档 {result.AddedEvents.Count} 个批次，新增 {addedChanges} 项设置修改记录";
                HistoryInfoBar.Message = result.SkippedDuplicates > 0
                    ? $"另有 {result.SkippedDuplicates} 个重复批次已跳过；历史累计 {result.TotalEvents} 个批次、{result.TotalChanges} 项变化。原始日志未被修改。"
                    : $"已自动关联到 {target.DisplayName}；历史累计 {result.TotalEvents} 个批次、{result.TotalChanges} 项变化。证据副本保存在该源受管目录。";
            }
            else
            {
                HistoryInfoBar.Title = $"这些日志已经导入过（跳过 {result.SkippedDuplicates} 个重复批次）";
                HistoryInfoBar.Message = $"当前源保留 {result.TotalEvents} 个历史批次、{result.TotalChanges} 项设置变化，没有重复追加。";
            }
            if (result.Warnings.Count > 0) HistoryInfoBar.Message += " 注意：" + result.Warnings[0];
            HistoryInfoBar.IsOpen = true;
            EngineStatusText.Text = automatic
                ? $"工具U盘日志已自动导入 · {result.TotalEvents} 个批次 · {result.TotalChanges} 项设置变化 · 已关联 {target.DisplayName}"
                : $"日志分析完成 · {result.TotalEvents} 个批次 · {result.TotalChanges} 项设置变化 · 已关联 {target.DisplayName}";
            return result;
        }
        catch (Exception ex)
        {
            SetBusy(false); SetHistoryBusy(false);
            _lastImportErrorMessage = ex.Message;
            if (automatic)
            {
                if (HeaderPanel.Visibility == Visibility.Visible)
                    ShowHeaderInfo(InfoBarSeverity.Warning, "检测到解锁工具U盘，但自动导入未完成", ex.Message + " 原始U盘未被修改。");
                ShowTransientToast("工具U盘日志未能自动导入", "\uE7BA");
                EngineStatusText.Text = "工具U盘日志自动导入未完成 · 原有历史未被修改";
            }
            else
            {
                ShowHistoryView();
                HistoryInfoBar.Severity = InfoBarSeverity.Error; HistoryInfoBar.Title = "解锁日志分析失败"; HistoryInfoBar.Message = ex.Message; HistoryInfoBar.IsOpen = true;
                EngineStatusText.Text = "日志分析失败 · 原有历史未被修改";
            }
            LogUiError(automatic ? "auto-import-unlock-logs" : "import-unlock-logs", ex);
            return null;
        }
    }

    // ---------------------------------------------------------------- Removable tool USB: automatic read-only probe & import
    private SourceRecord? PreferredRealRecordForUsbProbe()
        => _selectedRecord is { IsVirtual: false, IsReady: true } selected
            ? selected
            : _workspace?.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady);

    private async Task AutoProbeRemovableToolsOnStartupAsync()
    {
        _autoUsbWatchReady = true;
        var preferred = PreferredRealRecordForUsbProbe();
        if (preferred is null) return;
        await AutoProbeRemovableToolsAsync(preferred, afterFirmwareAnalysis: false, allowBuildPrompt: false, trigger: "startup");
    }

    private async Task AutoProbeOnWindowActivatedAsync()
    {
        if (!_autoUsbWatchReady || _usbToolProbeRunning || _busy || _workspace is null || _buildToolPromptDialog is not null) return;
        if (DateTimeOffset.UtcNow - _lastAutoUsbProbeUtc < TimeSpan.FromSeconds(3)) return;
        var preferred = PreferredRealRecordForUsbProbe();
        if (preferred is null) return;
        await AutoProbeRemovableToolsAsync(preferred, afterFirmwareAnalysis: false, allowBuildPrompt: false, trigger: "activated");
    }

    /// <summary>
    /// Probe every Windows-removable drive. If real unlock evidence is present, automatically attempt the same
    /// read-only import path as the manual button. Only a completed firmware analysis may prompt to build a kit,
    /// and only when no unlock evidence was found. No drive is written by this method.
    /// </summary>
    private async Task AutoProbeRemovableToolsAsync(SourceRecord preferred, bool afterFirmwareAnalysis, bool allowBuildPrompt, string trigger,
        List<UsbToolProbeResult>? suppliedProbes = null)
    {
        if (_workspace is null || _usbToolProbeRunning || _busy) return;
        _usbToolProbeRunning = true;
        _usbAutoProbeCount++;
        _lastAutoUsbProbeUtc = DateTimeOffset.UtcNow;
        try
        {
            var probes = suppliedProbes ?? await _workspace.ProbeRemovableToolDrivesAsync();
            _lastUsbAutoSummary = $"trigger={trigger} preferred={preferred.DisplayName} drives={probes.Count} [" + string.Join(" ; ",
                probes.Select(p => $"{p.Drive.Letter} {p.Drive.Label} presence={p.Presence} sessions={p.SessionCount} {p.Detail}")) + "]";
            var evidence = probes.Where(p => p.HasToolEvidence).ToList();
            bool skippedAlreadyAttempted = false;
            foreach (var probe in evidence)
            {
                string signature = (probe.Drive.SerialHex ?? "") + "|" + probe.EvidenceSignature;
                if (!afterFirmwareAnalysis && _autoAttemptedToolEvidence.Contains(signature))
                {
                    skippedAlreadyAttempted = true;
                    _lastUsbAutoSummary += $" | already_attempted={probe.Drive.Letter}";
                    continue;
                }
                _autoAttemptedToolEvidence.Add(signature);
                EngineStatusText.Text = $"可移动盘 {probe.Drive.Letter} 发现解锁工具日志，正在自动尝试导入…";
                var result = await ImportUnlockLogsFromFolderAsync(probe.EvidenceFolder, automatic: true, preferredRecord: preferred);
                if (result is not null)
                {
                    _usbAutoImportSuccessCount++;
                    if (result.AddedEvents.Count == 0) _usbAutoImportDuplicateCount++;
                    _lastUsbAutoSummary += $" | automatic_import=ok added={result.AddedEvents.Count} skipped={result.SkippedDuplicates} target={result.PrimaryRecord?.DisplayName}";
                    return;
                }
                _usbAutoImportFailureCount++;
                _lastUsbAutoSummary += $" | automatic_import=failed reason={_lastImportErrorMessage}";
            }
            if (evidence.Count > 0)
            {
                if (skippedAlreadyAttempted) _lastUsbAutoSummary += " | no_new_tool_evidence";
                return; // A tool drive was found, even if its logs did not match/import; do not mislabel it as empty.
            }
            if (!afterFirmwareAnalysis || !allowBuildPrompt)
            {
                _lastUsbAutoSummary += " | no_tool_evidence_no_prompt";
                return;
            }
            if (!preferred.HasBuildableKit || !preferred.Candidates.Any(c => c.Buildable))
            {
                _lastUsbAutoSummary += " | no_buildable_candidate";
                EngineStatusText.Text = "固件分析完成 · 未发现解锁工具U盘 · 此固件没有可用于制作工具U盘的候选";
                return;
            }
            _lastUsbAutoSummary += " | no_tool_evidence_prompt_build_kit";
            await PromptBuildToolUsbAfterAnalysisAsync(preferred, probes);
        }
        catch (Exception ex)
        {
            _lastUsbAutoSummary += $" | probe_error={ex.Message}";
            LogUiError("usb-auto-probe", ex);
            if (afterFirmwareAnalysis && allowBuildPrompt) ShowTransientToast("无法自动检查可移动 U 盘", "\uE7BA");
        }
        finally { _usbToolProbeRunning = false; }
    }

    private async Task<bool> PromptBuildToolUsbAfterAnalysisAsync(SourceRecord record, List<UsbToolProbeResult> probes)
    {
        if (_workspace is null || _buildToolPromptDialog is not null || !record.HasBuildableKit) return false;
        var readable = probes.Where(p => p.Presence is UsbToolPresence.Empty or UsbToolPresence.NoToolEvidence).ToList();
        string body;
        if (readable.Count > 0)
        {
            string drives = string.Join("、", readable.Select(p => $"{p.Drive.Letter} {p.Drive.Label}").Distinct());
            bool hasEmpty = readable.Any(p => p.Presence == UsbToolPresence.Empty);
            body = $"固件分析已完成。可移动盘 {drives} {(hasEmpty ? "是空的" : "可以读取")}，但没有发现可导入的解锁工具日志（SREP.log / TOOLDIAG / TOOLAUTO / BIOSSTATE）。\n\n是否现在前往生成页，为“{record.DisplayName}”构建对应的工具 U 盘？程序不会自动写入U盘，仍需你在生成页选择设备并点击制作。";
        }
        else
        {
            body = $"固件分析已完成，但当前没有检测到可读取的可移动 U 盘。\n\n可以先为“{record.DisplayName}”查看并生成对应的工具套件；插入U盘后，在生成页刷新并选择设备，再点击制作。程序不会自动写入任何磁盘。";
        }
        var panel = new StackPanel { Spacing = 10, MaxWidth = 520 };
        panel.Children.Add(new TextBlock { Text = body, FontSize = 13, TextWrapping = TextWrapping.Wrap, LineHeight = 21 });
        var verified = record.Candidates.FirstOrDefault(c => c.Verified && c.Buildable) ?? record.Candidates.FirstOrDefault(c => c.Buildable);
        panel.Children.Add(new TextBlock
        {
            Text = $"目标固件：{record.DisplayName}\n准备使用的配方：{(verified?.Verified == true ? "已验证" : "未验证")} · {verified?.Guid}",
            FontSize = 11.5, Foreground = ToneFg("gray"), TextWrapping = TextWrapping.Wrap, LineHeight = 18
        });
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = "未发现解锁工具日志，构建对应的工具 U 盘？", Content = panel,
            PrimaryButtonText = "前往构建工具 U 盘", CloseButtonText = "稍后", DefaultButton = ContentDialogButton.Primary
        };
        _buildToolPromptDialog = dialog;
        _buildToolPromptShownCount++;
        _lastBuildToolPromptAction = "showing";
        EngineStatusText.Text = "固件分析完成 · 未发现可导入的工具U盘日志 · 等待确认是否构建对应的工具U盘";
        try
        {
            var answer = await dialog.ShowAsync();
            if (answer == ContentDialogResult.Primary)
            {
                _lastBuildToolPromptAction = "go-generator";
                EngineStatusText.Text = "已接受提示 · 前往生成页构建对应工具套件（不会自动写入U盘）";
                await ShowGeneratorAsync();
                return true;
            }
            _lastBuildToolPromptAction = answer == ContentDialogResult.None ? "hidden-or-cancelled" : "later";
            EngineStatusText.Text = "固件分析完成 · 已暂缓构建工具U盘 · 插入含解锁日志的工具U盘后会自动尝试导入";
            return false;
        }
        catch (Exception ex)
        {
            _lastBuildToolPromptAction = "error=" + ex.Message;
            EngineStatusText.Text = "无法显示工具U盘构建提示：" + ex.Message;
            LogUiError("usb-build-prompt", ex);
            return false;
        }
        finally { _buildToolPromptDialog = null; }
    }

    // ---------------------------------------------------------------- Misc commands
    private async void DeleteSourceMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: SourceRecord record } || _workspace is null || _busy) return;
        int outputs = record.Outputs.Count;
        var panel = new StackPanel { Spacing = 9, Width = 420 };
        panel.Children.Add(new TextBlock { Text = record.DisplayName, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12.5, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = $"将删除此源记录及其受管目录：源快照、菜单分析、{outputs} 个已生成套件与虚拟模拟状态。原始文件不会被删除。此操作不可撤销。", FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = ToneFg("amber"), LineHeight = 19 });
        panel.Children.Add(new TextBlock { Text = record.RecordDirectory, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 10.5, TextWrapping = TextWrapping.Wrap, Foreground = ToneFg("gray") });
        var dialog = new ContentDialog { XamlRoot = RootGrid.XamlRoot, Title = "删除这个源记录？", Content = panel, PrimaryButtonText = "删除记录及受管文件", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        bool wasSelected = ReferenceEquals(record, _selectedRecord);
        SourceRecord? next = wasSelected ? _workspace.Records.FirstOrDefault(r => !ReferenceEquals(r, record)) : null;
        try
        {
            await _workspace.RemoveRecordAsync(record);
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            if (wasSelected)
            {
                InspectorPanel.Visibility = Visibility.Collapsed; GeneratorPanel.Visibility = Visibility.Collapsed; HistoryPanel.Visibility = Visibility.Collapsed; ComparisonPanel.Visibility = Visibility.Collapsed; AboutPanel.Visibility = Visibility.Collapsed; BrowserArea.Visibility = Visibility.Visible;
                if (next is not null)
                {
                    _suppressSelection = true; SourceList.SelectedItem = next; _suppressSelection = false;
                    await DisplayRecordAsync(next);
                }
                else
                {
                    _selectedRecord = null; _catalog = null; SourceList.SelectedItem = null;
                    SourceNameText.Text = "源文件库为空"; EngineStatusText.Text = "已删除最后一个源记录 · 可导入新 BIOS 或添加虚拟演示";
                    ShowGuidePanel();
                }
            }
            EngineStatusText.Text = $"已删除源记录“{record.DisplayName}”及其受管文件；原始文件没有被删除";
        }
        catch (Exception ex) { await ShowMessageAsync("删除源记录失败", ex.Message); }
    }

    private async void OpenSourceMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: SourceRecord record } && await CopyTextAsync(record.SnapshotPath, "源文件快照路径"))
            await FlashCopiedSourceAsync(record);
    }

    private async Task FlashCopiedSourceAsync(SourceRecord record)
    {
        if (_workspace is null) return;
        int generation = ++_highlightGeneration;
        foreach (var r in _workspace.Records) r.IsHighlighted = false;
        ShowTransientToast("已复制源文件路径到剪贴板", "\uE73E");
        // Two obvious cyan pulses on the source card, while the bottom-right notification confirms success.
        for (int pulse = 0; pulse < 2; pulse++)
        {
            if (generation != _highlightGeneration) return;
            record.IsHighlighted = true;
            await Task.Delay(pulse == 0 ? 260 : 360);
            if (generation != _highlightGeneration) return;
            record.IsHighlighted = false;
            if (pulse == 0) await Task.Delay(140);
        }
    }

    private async Task<bool> CopyTextAsync(string? text, string label)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        try
        {
            var p = new DataPackage(); p.SetText(text); Clipboard.SetContent(p); Clipboard.Flush();
            EngineStatusText.Text = $"已复制{label}到剪贴板";
            return true;
        }
        catch (Exception ex) { EngineStatusText.Text = "复制失败：" + ex.Message; await Task.CompletedTask; return false; }
    }

    private async void CopyPathButton_Click(object sender, RoutedEventArgs e) => await CopyTextAsync(InspectorPathText.Text, "菜单路径");
    private async void OpenIfrButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path } && !string.IsNullOrWhiteSpace(path)) await CopyTextAsync(path, "IFR 文本路径");
    }
    private async void OpenSourceLocationButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecord is { } record && await CopyTextAsync(record.SnapshotPath, "源文件快照路径"))
            await FlashCopiedSourceAsync(record);
    }
    private async Task ShowMessageAsync(string title, string message)
    {
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot, Title = title,
                Content = new ScrollViewer { MaxHeight = 360, Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true } },
                CloseButtonText = "知道了", DefaultButton = ContentDialogButton.Close
            };
            await dialog.ShowAsync();
        }
        catch { EngineStatusText.Text = title + "：" + message; }
    }

    private static void LogUiError(string stage, Exception ex)
    {
        try { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "bms-gui-errors.log"), $"[{DateTimeOffset.Now:O}] {stage}: {ex}\r\n"); } catch { }
    }

    // Built-in visual diagnostics: renders the app's own XAML tree with RenderTargetBitmap.
    // Used for release verification on hosts where external desktop capture is unavailable.
    private async Task CaptureUiAsync(string directory, string fileName, List<string> log)
    {
        await Task.Delay(650);
        RootGrid.UpdateLayout();
        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(RootGrid);
        var pixels = await bitmap.GetPixelsAsync();
        var bytes = new byte[pixels.Length];
        using (var reader = DataReader.FromBuffer(pixels)) reader.ReadBytes(bytes);
        using var memory = new InMemoryRandomAccessStream();
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, memory);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, 96, 96, bytes);
        await encoder.FlushAsync();
        memory.Seek(0);
        using var input = memory.GetInputStreamAt(0);
        using var dataReader = new DataReader(input);
        await dataReader.LoadAsync((uint)memory.Size);
        var png = new byte[memory.Size];
        dataReader.ReadBytes(png);
        var target = Path.Combine(directory, fileName);
        await File.WriteAllBytesAsync(target, png);
        log.Add($"CAPTURE {fileName} {bitmap.PixelWidth}x{bitmap.PixelHeight} {png.Length} bytes");
    }

    private string NavigationToastDiagnostics()
    {
        var bounds = NavToast.TransformToVisual(RootGrid).TransformBounds(new Windows.Foundation.Rect(0, 0, NavToast.ActualWidth, NavToast.ActualHeight));
        bool bottomRight = bounds.X + bounds.Width > RootGrid.ActualWidth - 40 && bounds.Y + bounds.Height > RootGrid.ActualHeight - 80;
        return $"toast_bounds_in_window=({bounds.X:F0},{bounds.Y:F0})-({bounds.X + bounds.Width:F0},{bounds.Y + bounds.Height:F0}) window={RootGrid.ActualWidth:F0}x{RootGrid.ActualHeight:F0} bottom_right={bottomRight} alignment={NavToast.HorizontalAlignment}/{NavToast.VerticalAlignment} toast_opacity={NavToast.Opacity:F2} page_opacity={BrowserPanel.Opacity:F2} page_x={PageTransform.TranslateX:F1}";
    }

    // Hidden layout QA: inspect every visible page at several real window sizes with the same XAML tree.
    private async Task<string> ResizeLayoutAuditAsync(int dipWidth, int dipHeight)
    {
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var aw = AppWindow.GetFromWindowId(Win32Interop.GetWindowIdFromWindow(hwnd));
        double scale = RootGrid.XamlRoot?.RasterizationScale ?? 1.0;
        if (aw.Presenter is OverlappedPresenter presenter) presenter.Restore();
        aw.ResizeClient(new Windows.Graphics.SizeInt32((int)Math.Round(dipWidth * scale), (int)Math.Round(dipHeight * scale)));
        await Task.Delay(650);
        RootGrid.UpdateLayout();
        return $"WINDOW_AUDIT target_dip={dipWidth}x{dipHeight} raster_scale={scale:F2} root_actual={RootGrid.ActualWidth:F1}x{RootGrid.ActualHeight:F1} window_client={aw.ClientSize.Width}x{aw.ClientSize.Height}";
    }

    private string AuditLayoutPage(FrameworkElement page, string pageName)
    {
        var nodes = new List<(FrameworkElement Element, FrameworkElement? Parent, Windows.Foundation.Rect Bounds, Windows.Foundation.Rect? ParentBounds, string Text)>();
        void Collect(FrameworkElement element, FrameworkElement? parent, Windows.Foundation.Rect? parentBounds)
        {
            if (element.Visibility != Visibility.Visible) return;
            if (ReferenceEquals(element, VisibleTabsPanel)) return; // horizontally scrollable tab strip is intentionally clipped
            if (element.ActualWidth <= 0 || element.ActualHeight <= 0) return;
            Windows.Foundation.Rect bounds;
            try { bounds = element.TransformToVisual(RootGrid).TransformBounds(new Windows.Foundation.Rect(0, 0, element.ActualWidth, element.ActualHeight)); }
            catch { return; }
            string text = element switch
            {
                TextBlock tb => tb.Text ?? "",
                TextBox box => box.Text ?? "",
                Button button when button.Content is string s => s,
                HyperlinkButton link when link.Content is string s => s,
                RadioButton radio when radio.Content is string s => s,
                CheckBox check when check.Content is string s => s,
                _ => ""
            };
            text = text.Replace('\r', ' ').Replace('\n', ' ');
            if (text.Length > 52) text = text[..52] + "…";
            nodes.Add((element, parent, bounds, parentBounds, text));
            int count = VisualTreeHelper.GetChildrenCount(element);
            for (int i = 0; i < count; i++)
                if (VisualTreeHelper.GetChild(element, i) is FrameworkElement child) Collect(child, element, bounds);
        }
        Collect(page, null, null);
        double rootRight = RootGrid.ActualWidth;
        static string Describe((FrameworkElement Element, FrameworkElement? Parent, Windows.Foundation.Rect Bounds, Windows.Foundation.Rect? ParentBounds, string Text) node)
            => $"{node.Element.GetType().Name}{(string.IsNullOrEmpty(node.Element.Name) ? "" : "#" + node.Element.Name)}:'{node.Text}'[{node.Bounds.Left:F0}..{node.Bounds.Right:F0}]";
        // Recycled ListViewItem containers can sit far offscreen; they are never painted.
        var viewport = nodes.Where(n => !(n.Element is ListViewItem) && n.Bounds.Right > rootRight + 0.75)
            .OrderByDescending(n => n.Bounds.Right).Take(14).Select(Describe).ToList();
        // Ignore WinUI template focus/recycle decorations; report real content laid outside its own parent.
        var outsideParent = nodes.Where(n => n.ParentBounds is { } pb && !(n.Element is ListViewItem) && !n.Element.Name.StartsWith("Highlight") && n.Bounds.Left >= -1.0
            && (n.Bounds.Right > pb.Right + 1.0 || n.Bounds.Left < pb.Left - 1.0))
            .OrderByDescending(n => n.ParentBounds is { } pb ? n.Bounds.Right - pb.Right : 0).Take(14).Select(Describe).ToList();
        double maxRight = nodes.Count == 0 ? 0 : nodes.Max(n => n.Bounds.Right);
        string line = $"LAYOUT page={pageName} root_dip={RootGrid.ActualWidth:F1}x{RootGrid.ActualHeight:F1} nodes={nodes.Count} viewport_overflow={viewport.Count} max_right={maxRight:F1} child_beyond_parent={outsideParent.Count}";
        if (viewport.Count > 0) line += " VIEWPORT_OFFENDERS=" + string.Join(" | ", viewport);
        if (outsideParent.Count > 0) line += " PARENT_OFFENDERS=" + string.Join(" | ", outsideParent);
        return line;
    }

    private async Task RunLayoutAuditAsync(string directory)
    {
        Directory.CreateDirectory(directory);
        var log = new List<string>();
        try
        {
            var real = _workspace?.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady);
            if (real is null || _workspace is null) { log.Add("LAYOUT_AUDIT_NO_REAL_SOURCE"); await File.WriteAllLinesAsync(Path.Combine(directory, "layout_audit.txt"), log); Close(); return; }
            var sizes = new[] { (Width: 1262, Height: 848), (Width: 1100, Height: 760), (Width: 1024, Height: 720), (Width: 960, Height: 700), (Width: 900, Height: 680), (Width: 860, Height: 640) };
            foreach (var size in sizes)
            {
                string tag = $"w{size.Width}";
                log.Add(await ResizeLayoutAuditAsync(size.Width, size.Height));
                ShowGuidePanel();
                await CaptureUiAsync(directory, $"{tag}-01-guide.png", log);
                log.Add(AuditLayoutPage(GuidePanel, $"{tag}/guide"));

                await DisplayRecordAsync(real);
                await Task.Delay(300);
                await CaptureUiAsync(directory, $"{tag}-02-browser-main.png", log);
                log.Add(AuditLayoutPage(RootGrid, $"{tag}/browser-main"));
                var deepHit = _searchHits.FirstOrDefault(h => h.Item.Prompt == "Hyper-Threading" && h.Form.Title == "CPU Configuration");
                if (deepHit is not null)
                {
                    await NavigateToHitAsync(deepHit);
                    TechDetailsToggleButton.IsChecked = true; ApplyTechDetailsVisibility();
                    await Task.Delay(220);
                    await CaptureUiAsync(directory, $"{tag}-03-browser-inspector.png", log);
                    log.Add(AuditLayoutPage(RootGrid, $"{tag}/browser-inspector"));
                }

                await ShowGeneratorAsync();
                GeneratorPanel.ChangeView(null, 0, null, true);
                await Task.Delay(300);
                await CaptureUiAsync(directory, $"{tag}-04-generator-top.png", log);
                log.Add(AuditLayoutPage(GeneratorPanel, $"{tag}/generator-top"));
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(420);
                await CaptureUiAsync(directory, $"{tag}-05-generator-bottom.png", log);
                log.Add(AuditLayoutPage(GeneratorPanel, $"{tag}/generator-bottom"));
                UsbFormatCheck.IsChecked = true; UpdateUsbControls();
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(350);
                GeneratorPanel.UpdateLayout();
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(320);
                await CaptureUiAsync(directory, $"{tag}-06-generator-usb-warning.png", log);
                log.Add(AuditLayoutPage(GeneratorPanel, $"{tag}/generator-usb-warning"));
                UsbFormatCheck.IsChecked = false; UpdateUsbControls();

                ShowHistoryView();
                await Task.Delay(250);
                await CaptureUiAsync(directory, $"{tag}-07-history.png", log);
                log.Add(AuditLayoutPage(HistoryPanel, $"{tag}/history"));
                HistoryShowAllToggle.IsChecked = true; RenderHistory();
                await Task.Delay(180);
                await CaptureUiAsync(directory, $"{tag}-08-history-all.png", log);
                log.Add(AuditLayoutPage(HistoryPanel, $"{tag}/history-all"));
                HistoryShowAllToggle.IsChecked = false;

                ShowComparisonView();
                await Task.Delay(300);
                await CaptureUiAsync(directory, $"{tag}-09-default-comparison.png", log);
                log.Add(AuditLayoutPage(ComparisonPanel, $"{tag}/default-comparison"));
                AboutButton_Click(new Button(), new RoutedEventArgs());
                await Task.Delay(300);
                await CaptureUiAsync(directory, $"{tag}-10-about-tool.png", log);
                log.Add(AuditLayoutPage(AboutPanel, $"{tag}/about-tool"));
                log.Add($"ABOUT_UI visible={AboutPanel.Visibility == Visibility.Visible} footer_same_bar={ReferenceEquals(GuideButton.Parent, AboutButton.Parent)} guide_content={GuideButton.Content} about_content={AboutButton.Content} author={AboutAuthorText.Text} initiator={AboutInitiatorNameText.Text} test_device={AboutTestDeviceText.Text} free_use={AboutFreeUseBadgeText.Text} reserved_tester_count={ProjectCredits.ReservedTesterAcknowledgements.Count} avatar_loaded={AboutAvatarImage.Source is BitmapImage} avatar_render={AboutAvatarImage.ActualWidth:F0}x{AboutAvatarImage.ActualHeight:F0} avatar_credit={AboutAvatarCreditText.Text} badge_loaded={DshBadgeImage.Source is BitmapImage} badge_render={DshBadgeImage.Width}x{DshBadgeImage.Height} third_party_count={ThirdPartyNoticesPanel.Children.Count} third_party_badge={ThirdPartyCountText.Text} license={AboutLicenseNameText.Text} gpl_title={AboutLicenseFullText.Text.Contains("GNU GENERAL PUBLIC LICENSE")} gpl_version3={AboutLicenseFullText.Text.Contains("Version 3, 29 June 2007")} gpl_no_warranty={AboutLicenseFullText.Text.Contains("THERE IS NO WARRANTY FOR THE PROGRAM")} gpl_chars={AboutLicenseFullText.Text.Length} gpl_module_height={AboutLicenseModule.ActualHeight:F0} gpl_viewport={AboutLicenseTextViewer.ViewportHeight:F0} gpl_viewer_scrollable={AboutLicenseTextViewer.ScrollableHeight:F0} margin={AboutPanel.Margin}");
                AboutPanel.ChangeView(null, AboutPanel.ScrollableHeight, null, true);
                await Task.Delay(420);
                await CaptureUiAsync(directory, $"{tag}-10b-about-thirdparty-license.png", log);
                log.Add($"ABOUT_LICENSES_SCROLLED vertical_offset={AboutPanel.VerticalOffset:F0} scrollable_height={AboutPanel.ScrollableHeight:F0} outer_content_height={AboutPanel.ScrollableHeight + AboutPanel.ViewportHeight:F0}");
                AboutLicenseTextViewer.ChangeView(null, AboutLicenseTextViewer.ScrollableHeight, null, true);
                await Task.Delay(340);
                await CaptureUiAsync(directory, $"{tag}-10c-about-gpl-module-end.png", log);
                log.Add($"ABOUT_GPL_MODULE height={AboutLicenseModule.ActualHeight:F0} viewer_height={AboutLicenseTextViewer.ActualHeight:F0} viewport={AboutLicenseTextViewer.ViewportHeight:F0} scrollable_height={AboutLicenseTextViewer.ScrollableHeight:F0} vertical_offset={AboutLicenseTextViewer.VerticalOffset:F0} at_end={AboutLicenseTextViewer.VerticalOffset >= AboutLicenseTextViewer.ScrollableHeight - 1.0} chars={AboutLicenseFullText.Text.Length} outer_scrollable_height={AboutPanel.ScrollableHeight:F0}");
                if (tag == "w1262")
                {
                    int lettersBefore = _initiatorLetterShownCount;
                    for (int click = 1; click < InitiatorLetterRequiredClicks; click++) await HandleInitiatorLetterClickAsync();
                    log.Add($"INITIATOR_LETTER_BELOW_THRESHOLD clicks=6 count={_initiatorLetterClickCount} dialog_open={_initiatorLetterDialog is not null} shown_delta={_initiatorLetterShownCount - lettersBefore}");
                    var letterTask = HandleInitiatorLetterClickAsync();
                    await Task.Delay(400);
                    var letterDialog = _initiatorLetterDialog;
                    string letterTitle = letterDialog?.Title?.ToString() ?? "";
                    var letterViewer = letterDialog?.Content as ScrollViewer;
                    var letterBody = letterViewer?.Content as TextBlock;
                    string body = letterBody?.Text ?? "";
                    log.Add($"INITIATOR_LETTER_DIALOG dialog_open={letterDialog is not null} shown_delta={_initiatorLetterShownCount - lettersBefore} action={_lastInitiatorLetterAction} required_clicks={InitiatorLetterRequiredClicks} window_seconds={InitiatorLetterClickWindow.TotalSeconds:F0} title={letterTitle} close={letterDialog?.CloseButtonText} default={letterDialog?.DefaultButton} primary_empty={string.IsNullOrEmpty(letterDialog?.PrimaryButtonText)} body_chars={body.Length} exact_source_match={body == ProjectCredits.InitiatorLetter} mentions_DeepSeek_V4_1={body.Contains("DeepSeek-V4.1-Flash-1214")} mentions_Acend={body.Contains("华为Acend")} mentions_GPL={body.Contains("GPL协议")} signature={body.Contains("-----------StellNihil于2026年12月26日")}");
                    await CaptureUiAsync(directory, $"{tag}-10d-about-initiator-letter-root-underlay.png", log);
                    letterDialog?.Hide();
                    await letterTask;
                    log.Add($"INITIATOR_LETTER_CLOSED dialog_open={_initiatorLetterDialog is not null} action={_lastInitiatorLetterAction} shown_total={_initiatorLetterShownCount}");
                }
                if (tag == "w1262" || tag == "w900")
                {
                    AboutPanel.ChangeView(null, 0, null, true);
                    await Task.Delay(180);
                    int whalesBefore = _authorWhaleShownCount;
                    for (int click = 1; click < AuthorWhaleRequiredClicks; click++) HandleAuthorWhaleClick();
                    log.Add($"AUTHOR_WHALE_BELOW_THRESHOLD clicks=8 count={_authorWhaleClickCount} overlay_visible={AuthorWhaleOverlay.Visibility == Visibility.Visible} shown_delta={_authorWhaleShownCount - whalesBefore}");
                    HandleAuthorWhaleClick();
                    await Task.Delay(950);
                    string whaleBody = AuthorWhaleLetterText.Text;
                    log.Add($"AUTHOR_WHALE_REVEAL overlay_visible={AuthorWhaleOverlay.Visibility == Visibility.Visible} shown_delta={_authorWhaleShownCount - whalesBefore} action={_lastAuthorWhaleAction} required_clicks={AuthorWhaleRequiredClicks} window_seconds={AuthorWhaleClickWindow.TotalSeconds:F0} title=一只蓝鲸浮上来换气 close=收下这片海 full_body_loaded={AuthorWhaleFullBodyImage.Source is BitmapImage} full_body_render={AuthorWhaleFullBodyImage.ActualWidth:F0}x{AuthorWhaleFullBodyImage.ActualHeight:F0} avatar_badge_loaded={AuthorWhalePortraitImage.Source is BitmapImage} avatar_badge_render={AuthorWhalePortraitImage.ActualWidth:F0}x{AuthorWhalePortraitImage.ActualHeight:F0} artwork_credit={AuthorWhaleArtworkCreditText.Text} ambient_bubbles={AuthorWhaleBubbleCanvas.Children.Count} storyboard_active={_authorWhaleStoryboard is not null} body_chars={whaleBody.Length} exact_source_match={whaleBody == ProjectCredits.AuthorWhaleLetter} mentions_open_source={whaleBody.Contains("开源")} mentions_blue_whale={whaleBody.Contains("蓝鲸")} mentions_GPL={whaleBody.Contains("GPL")}");
                    await CaptureUiAsync(directory, $"{tag}-10e-author-whale-letter.png", log);
                    log.Add(AuditLayoutPage(AuthorWhaleOverlay, $"{tag}/author-whale"));
                    log.Add($"AUTHOR_WHALE_SCROLL viewport={AuthorWhaleScroll.ViewportHeight:F0} scrollable_height={AuthorWhaleScroll.ScrollableHeight:F0} vertical_offset={AuthorWhaleScroll.VerticalOffset:F0}");
                    if (AuthorWhaleScroll.ScrollableHeight > 1.0)
                    {
                        AuthorWhaleScroll.ChangeView(null, AuthorWhaleScroll.ScrollableHeight, null, true);
                        await Task.Delay(380);
                        await CaptureUiAsync(directory, $"{tag}-10f-author-whale-letter-bottom.png", log);
                    }
                    AuthorWhaleCloseButton_Click(new Button(), new RoutedEventArgs());
                    await Task.Delay(140);
                    log.Add($"AUTHOR_WHALE_CLOSED overlay_visible={AuthorWhaleOverlay.Visibility == Visibility.Visible} action={_lastAuthorWhaleAction} shown_total={_authorWhaleShownCount}");
                }
                AboutBackButton_Click(new Button(), new RoutedEventArgs());
                log.Add($"ABOUT_BACK visible_after={AboutPanel.Visibility == Visibility.Visible} browser_visible={BrowserArea.Visibility == Visibility.Visible}");
                log.Add($"LAYOUT_PAGE_DONE {tag}");
            }
            log.Add("LAYOUT_AUDIT_OK");
        }
        catch (Exception ex) { log.Add("LAYOUT_AUDIT_ERROR " + ex); LogUiError("layout-audit", ex); }
        await File.WriteAllLinesAsync(Path.Combine(directory, "layout_audit.txt"), log);
        Close();
    }

    private async Task RunUsbAutoDiagnosticsAsync(string directory)
    {
        Directory.CreateDirectory(directory);
        var log = new List<string>();
        try
        {
            var real = _workspace?.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady);
            if (real is null || _workspace is null) { log.Add("USB_AUTO_DIAGNOSTICS_NO_REAL_SOURCE"); }
            else
            {
                _suppressSelection = true; SourceList.SelectedItem = real; _suppressSelection = false;
                await DisplayRecordAsync(real);
                log.Add($"TITLEBAR_CAPTION_COLORS applied={_titleBarColorsApplied} {_titleBarColorsSummary}");
                log.Add($"USB_TOOL_ENV elevated={MenuWorkspaceService.IsProcessElevated()} engine={Path.GetFileName(_workspace.EnginePath)}");

                var probes = await _workspace.ProbeRemovableToolDrivesAsync();
                log.Add("USB_TOOL_ACTUAL_DRIVES count=" + probes.Count + " | " + string.Join(" ; ", probes.Select(p => $"{p.Drive.Letter} {p.Drive.Label} fs={p.Drive.FileSystem} presence={p.Presence} sessions={p.SessionCount} detail={p.Detail}")));

                int promptBefore = _buildToolPromptShownCount;
                await AutoProbeRemovableToolsAsync(real, afterFirmwareAnalysis: false, allowBuildPrompt: false, trigger: "diagnostic-startup", suppliedProbes: probes);
                log.Add($"USB_AUTO_STARTUP_NO_PROMPT probes_total={_usbAutoProbeCount} prompt_delta={_buildToolPromptShownCount - promptBefore} summary={_lastUsbAutoSummary}");

                promptBefore = _buildToolPromptShownCount;
                var promptTask = AutoProbeRemovableToolsAsync(real, afterFirmwareAnalysis: true, allowBuildPrompt: true, trigger: "diagnostic-analyzed", suppliedProbes: probes);
                await Task.Delay(700);
                var dialog = _buildToolPromptDialog;
                log.Add($"USB_AUTO_AFTER_ANALYSIS_PROMPT dialog_open={dialog is not null} shown_delta={_buildToolPromptShownCount - promptBefore} action={_lastBuildToolPromptAction} title={dialog?.Title} primary={dialog?.PrimaryButtonText} close={dialog?.CloseButtonText} status={EngineStatusText.Text} summary={_lastUsbAutoSummary}");
                if (dialog is not null) await CaptureUiAsync(directory, "25-usb-build-prompt.png", log);
                dialog?.Hide();
                await promptTask;
                log.Add($"USB_AUTO_PROMPT_DISMISSED dialog_open={_buildToolPromptDialog is not null} action={_lastBuildToolPromptAction} status={EngineStatusText.Text}");

                // Same evidence import path as a real removable tool drive, using the known capture folder as test input.
                string evidenceRoot = Environment.GetEnvironmentVariable("HWBOOT_DIAG_EVIDENCE_ROOT")
                    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "HWEvidence", "captures");
                var syntheticProbe = new UsbToolProbeResult
                {
                    Drive = new UsbDriveInfo { Letter = "E:", Root = evidenceRoot, Label = "TEST-TOOL", FileSystem = "FAT32", Removable = true },
                    Presence = UsbToolPresence.ToolEvidence, SessionCount = 9, EvidenceSignature = "diagnostic-existing-captures",
                    Detail = "发现 9 个解锁/状态采集批次。"
                };
                int successBefore = _usbAutoImportSuccessCount, duplicateBefore = _usbAutoImportDuplicateCount;
                _lastUsbAutoSummary = "";
                await AutoProbeRemovableToolsAsync(real, afterFirmwareAnalysis: false, allowBuildPrompt: false, trigger: "diagnostic-tool-evidence", suppliedProbes: new() { syntheticProbe });
                await Task.Delay(120);
                log.Add($"USB_AUTO_TOOL_EVIDENCE_IMPORTED success_delta={_usbAutoImportSuccessCount - successBefore} duplicate_delta={_usbAutoImportDuplicateCount - duplicateBefore} failure_count={_usbAutoImportFailureCount} summary={_lastUsbAutoSummary}");
                log.Add($"USB_AUTO_DUPLICATE_FEEDBACK header_open={HeaderInfoBar.IsOpen} header_title={HeaderInfoBar.Title} header_message={HeaderInfoBar.Message} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} status={EngineStatusText.Text}");
                await CaptureUiAsync(directory, "26-usb-auto-existing-logs.png", log);

                // Simulate only the UI after a successful readback-verified write. No USB is written and the restart
                // request is intercepted by a test delegate: the test machine is never actually shut down.
                await ShowGeneratorAsync();
                await Task.Delay(280);
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(420);
                var readyDrive = probes.FirstOrDefault(p => p.Drive.Removable)?.Drive ?? new UsbDriveInfo { Letter = "E:", Label = "BIOSTOOL", FileSystem = "FAT32", Removable = true };
                var syntheticUsb = new UsbWriteResult
                {
                    DriveLetter = readyDrive.Letter, Label = "BIOSTOOL", FileSystem = "FAT32", Profile = "full", CandidateGuid = "C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC",
                    FilesWritten = 9, Verified = true, Summary = $"USB KIT READY · FULL · {readyDrive.Letter} BIOSTOOL · 9 个文件已写入并回读校验"
                };
                string syntheticMessage = syntheticUsb.Summary + "\n" + UsbReadyBootHint(syntheticUsb);
                UsbInfoBar.Severity = InfoBarSeverity.Success; UsbInfoBar.Title = "工具U盘已制作完成，逐文件回读校验通过"; UsbInfoBar.Message = syntheticMessage; UsbInfoBar.IsOpen = true;
                UsbResultText.Text = syntheticMessage; UsbResultText.Visibility = Visibility.Visible;
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(350);
                int promptShownBefore = _usbReadyPromptShownCount, restartBefore = _restartRequestInvocationCount, overrideCalls = 0;
                _restartRequestOverride = () => { overrideCalls++; return Task.CompletedTask; };
                try
                {
                    var restartPromptTask = ShowUsbReadyRestartPromptAsync(syntheticUsb, readyDrive);
                    await Task.Delay(700);
                    var readyDialog = _usbReadyPromptDialog;
                    log.Add($"USB_READY_RESTART_PROMPT dialog_open={readyDialog is not null} shown_delta={_usbReadyPromptShownCount - promptShownBefore} action={_lastUsbReadyPromptAction} title={readyDialog?.Title} primary={readyDialog?.PrimaryButtonText} close={readyDialog?.CloseButtonText} hint={UsbReadyBootHint(syntheticUsb)}");
                    if (readyDialog is not null) await CaptureUiAsync(directory, "27-usb-ready-restart-prompt.png", log);
                    readyDialog?.Hide();
                    bool hiddenRestarted = await restartPromptTask;
                    log.Add($"USB_READY_LATER_CHOSEN restarted={hiddenRestarted} action={_lastUsbReadyPromptAction} restart_invocations={_restartRequestInvocationCount - restartBefore} override_calls={overrideCalls} result_hint_persisted={UsbResultText.Visibility == Visibility.Visible && UsbResultText.Text.Contains("F12") && UsbResultText.Text.Contains("Boot Manager")} status={EngineStatusText.Text}");
                    if (readyDialog is not null) await CaptureUiAsync(directory, "28-usb-ready-f12-persistent.png", log);
                    bool primaryApplied = await ApplyUsbReadyRestartResultAsync(ContentDialogResult.Primary, syntheticUsb, readyDrive);
                    log.Add($"USB_READY_RESTART_CONFIRMED applied={primaryApplied} action={_lastUsbReadyPromptAction} restart_invocations_delta={_restartRequestInvocationCount - restartBefore} override_calls={overrideCalls} plan={_lastRestartPlan} status={EngineStatusText.Text}");
                }
                finally { _restartRequestOverride = null; }
            }
            log.Add("USB_AUTO_DIAGNOSTICS_OK");
        }
        catch (Exception ex) { log.Add("USB_AUTO_DIAGNOSTICS_ERROR " + ex); LogUiError("usb-auto-diagnostics", ex); }
        await File.WriteAllLinesAsync(Path.Combine(directory, "usb_auto_diagnostics.txt"), log);
        Close();
    }

    private async Task RunDiagnosticsAsync(string directory)
    {
        Directory.CreateDirectory(directory);
        var log = new List<string> { $"source={_selectedRecord?.DisplayName} virtual={_selectedRecord?.IsVirtual} formsets={_catalog?.FormSets.Count}" };
        try
        {
            if (HistoryPanel.Visibility == Visibility.Visible && _workspace is not null && _selectedRecord is { IsVirtual: false } && _unlockHistory is not null)
            {
                var historyEvents = _unlockHistory.Events.OrderByDescending(HistoryTime).ToList();
                log.Add($"HISTORY_VIEW_OPEN source={_selectedRecord.DisplayName} version={UnlockLogAnalyzer.VersionFromRecord(_selectedRecord)} events={historyEvents.Count} snapshots={historyEvents.Count(e => e.HasStateSnapshot)} changes={historyEvents.Sum(e => e.Changes.Count)} unlock_batches={historyEvents.Count(e => e.RuntimeUnlockApplied)} stateful_events_with_changes={historyEvents.Count(e => e.Changes.Count > 0)} key_cards={HistoryEventsPanel.Children.Count} show_all_visible={HistoryShowAllToggle.Visibility == Visibility.Visible} headline={HistoryHeadlineText.Text}");
                foreach (var he in historyEvents)
                    log.Add($"HISTORY_EVENT captured={he.CaptureLabel} srep={he.RuntimeUnlockApplied} srep_version={he.SrepVersion} flow={he.LaunchFlow} launcher={he.LauncherVersion} state={he.HasStateSnapshot} vars={he.VariableCount}/{he.TotalVariableCount} fields={he.DecodedFieldCount} fieldmap={he.FieldMapHitCount} baseline={he.IsBaselineSnapshot} changed_vars={he.RawChangedVariableCount} changes={he.Changes.Count} previous={he.PreviousCaptureLabel} match={he.MatchReason}");
                await CaptureUiAsync(directory, "13-history-overview.png", log);
                HistoryShowAllToggle.IsChecked = true; RenderHistory();
                log.Add($"HISTORY_SHOW_ALL toggled=true cards={HistoryEventsPanel.Children.Count} content={HistoryShowAllToggle.Content}");
                await CaptureUiAsync(directory, "14-history-all-batches.png", log);
                HistoryShowAllToggle.IsChecked = false; RenderHistory();
                var evidenceEvent = historyEvents.FirstOrDefault(e => e.EvidenceFiles.Count > 0);
                if (evidenceEvent is not null)
                {
                    _evidenceDialogSummary = "";
                    HistoryEvidenceButton_Click(new Button { Tag = evidenceEvent }, new RoutedEventArgs());
                    await Task.Delay(650);
                    log.Add($"EVIDENCE_IN_APP_VIEWER_OPENED dialog_open={_evidenceDialog is not null} {_evidenceDialogSummary} external_process_launch_used=False");
                    _evidenceDialog?.Hide();
                    await Task.Delay(300);
                    log.Add($"EVIDENCE_IN_APP_VIEWER_CLOSED dialog_open={_evidenceDialog is not null} history_visible={HistoryPanel.Visibility == Visibility.Visible} info_error_open={HistoryInfoBar.IsOpen && HistoryInfoBar.Severity == InfoBarSeverity.Error}");
                }
                var locateChange = _unlockHistory.Events.SelectMany(e => e.Changes).FirstOrDefault(c => c.Label == "ConfigTDP Level1 Power Limit 1" && c.OldRaw == "60000" && c.NewRaw == "55000")
                    ?? historyEvents.SelectMany(e => e.Changes).FirstOrDefault();
                if (locateChange is not null)
                {
                    bool located = await LocateHistoryChangeAsync(locateChange);
                    log.Add($"HISTORY_LOCATE_FROM_LOG located={located} label={locateChange.Label} change={locateChange.OldDisplay}->{locateChange.NewDisplay} history_visible={HistoryPanel.Visibility == Visibility.Visible} formset={_selectedFormSet?.TabTitle} hidden_formset={_selectedFormSet?.HiddenByFirmwareTable} form={_selectedForm?.DisplayTitle} selected_item={_selectedItem?.Prompt} question={_selectedItem?.QuestionId} var_offset={_selectedItem?.VarOffset} inspector_visible={InspectorPanel.Visibility == Visibility.Visible} inspector_caption={InspectorValueCaption.Text} inspector_value={InspectorValueText.Text} status={EngineStatusText.Text}");
                    if (located) await CaptureUiAsync(directory, "15-history-located-menu.png", log);
                }
                // Complete IFR-default vs latest-capture comparison, including locating one different field.
                ShowHistoryView();
                log.Add($"HISTORY_COMPARE_ENTRY visible={HistoryCompareButton.Visibility == Visibility.Visible} content={HistoryCompareButton.Content} history_panel_margin={HistoryPanel.Margin}");
                ShowComparisonView();
                int sameDefaults = _latestStateSnapshot?.Fields.Count(f => f.MappedToMenu && f.HasDefault && f.MatchesDefault) ?? -1;
                log.Add($"HISTORY_COMPARE_OPEN comparison_visible={ComparisonPanel.Visibility == Visibility.Visible} history_visible={HistoryPanel.Visibility == Visibility.Visible} snapshot={_latestStateEvent?.CaptureLabel} compared={_defaultCompared} same={sameDefaults} different={_defaultDifferent} unavailable={_defaultUnavailable} rows={ComparisonRowsPanel.Children.Count} margin={ComparisonPanel.Margin} headline={ComparisonHeadlineText.Text}");
                await CaptureUiAsync(directory, "19-default-vs-current.png", log);
                // Final V1.0_DS: switch the comparison page to the immediately preceding capture.
                ComparisonModeToggle_Click(ComparisonPreviousToggle, new RoutedEventArgs());
                await Task.Delay(260);
                bool hadPreviousCapture = _latestStateEvent is not null && !_latestStateEvent.IsBaselineSnapshot && !string.IsNullOrWhiteSpace(_latestStateEvent.PreviousSnapshotEventId);
                log.Add($"COMPARISON_PREVIOUS_MODE title={ComparisonTitleText.Text} mode={_comparisonAgainstPrevious} default_checked={ComparisonDefaultsToggle.IsChecked} previous_checked={ComparisonPreviousToggle.IsChecked} latest={_latestStateEvent?.CaptureLabel} previous={_latestStateEvent?.PreviousCaptureLabel} has_previous={hadPreviousCapture} raw_changed_vars={_latestStateEvent?.RawChangedVariableCount} rows={ComparisonRowsPanel.Children.Count} empty_visible={ComparisonEmptyPanel.Visibility == Visibility.Visible} headline={ComparisonHeadlineText.Text} summary={ComparisonSummaryText.Text}");
                await CaptureUiAsync(directory, "21-previous-vs-current.png", log);
                var previousChange = hadPreviousCapture ? _latestStateEvent?.Changes.FirstOrDefault() : null;
                if (previousChange is not null)
                {
                    bool previousLocated = await LocateHistoryChangeAsync(previousChange);
                    log.Add($"PREVIOUS_COMPARISON_LOCATE located={previousLocated} label={previousChange.Label} change={previousChange.OldDisplay}->{previousChange.NewDisplay} previous={previousChange.PreviousObservedAt} observed={previousChange.ObservedAt} comparison_visible={ComparisonPanel.Visibility == Visibility.Visible} inspector_visible={InspectorPanel.Visibility == Visibility.Visible} inspector_caption={InspectorValueCaption.Text} inspector_value={InspectorValueText.Text} status={EngineStatusText.Text}");
                    if (previousLocated) await CaptureUiAsync(directory, "22-previous-comparison-located.png", log);
                }
                ShowHistoryView();
                ShowComparisonView();
                log.Add($"COMPARISON_DEFAULT_MODE_RESTORED title={ComparisonTitleText.Text} mode={_comparisonAgainstPrevious} default_checked={ComparisonDefaultsToggle.IsChecked} previous_checked={ComparisonPreviousToggle.IsChecked} rows={ComparisonRowsPanel.Children.Count}");
                var comparedField = _latestStateSnapshot?.Fields.FirstOrDefault(f => f.Label == "Hyper-Threading" && f.HasDefault && !f.MatchesDefault);
                if (comparedField is not null && _latestStateEvent is not null)
                {
                    var comparedChange = BuildComparisonChange(comparedField, _latestStateEvent);
                    bool comparedLocated = await LocateHistoryChangeAsync(comparedChange);
                    log.Add($"COMPARISON_LOCATE located={comparedLocated} comparison_visible={ComparisonPanel.Visibility == Visibility.Visible} label={comparedChange.Label} change={comparedChange.OldDisplay}->{comparedChange.NewDisplay} inspector_visible={InspectorPanel.Visibility == Visibility.Visible} inspector_caption={InspectorValueCaption.Text} inspector_value={InspectorValueText.Text} inspector_hint={InspectorSimHint.Text} status={EngineStatusText.Text}");
                    if (comparedLocated) await CaptureUiAsync(directory, "20-comparison-located.png", log);
                }
            }
            if (GuidePanel.Visibility == Visibility.Visible && _workspace is not null)
            {
                log.Add($"FIRST_RUN_GUIDE_VISIBLE=true guide_completed_before={_workspace.GuideCompleted}");
                await CaptureUiAsync(directory, "00-guide-first-run.png", log);
                await OpenVirtualDemoFromGuideAsync();
                log.Add($"GUIDE_DISMISSED_VIA_VIRTUAL_DEMO guide_completed_after={_workspace.GuideCompleted} selected_virtual={_selectedRecord?.IsVirtual}");
            }
            if (_selectedRecord?.IsVirtual == true && _catalog is not null)
            {
                await CaptureUiAsync(directory, "01-virtual-main.png", log);
                var adv = _catalog.FormSets.First(fs => fs.Title == "高级" && !fs.HiddenByFirmwareTable);
                await SelectFormSetAsync(adv);
                await CaptureUiAsync(directory, "02-virtual-advanced.png", log);
                log.Add($"ANIMATION_TAB cues={_navigationAnimationCount} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} {NavigationToastDiagnostics()}");
                var power = adv.Forms.First(f => f.Title == "电源与性能");
                await ShowFormAsync(adv, power, true);
                var mode = power.Items.First(i => i.Prompt == "平台性能模式");
                MenuItemsList.SelectedItem = mode; _selectedItem = mode; InspectorPanel.Visibility = Visibility.Visible; UpdateInspectorForItem(mode);
                await ApplySimulationAsync(mode, "Performance");
                log.Add($"virtual_sim_mode={mode.DisplayValue} simulated_count={_selectedRecord.SimulatedSelections.Count} inspector_tech_collapsed={TechDetailsToggleButton.IsChecked != true}");
                await CaptureUiAsync(directory, "03-virtual-power-simulated.png", log);
                var hidden = _catalog.FormSets.FirstOrDefault(fs => fs.HiddenByFirmwareTable);
                if (hidden is not null)
                {
                    await SelectFormSetAsync(hidden);
                    var hiddenButton = _tabButtons[hidden];
                    bool hiddenAmber = hiddenButton.BorderBrush is SolidColorBrush hb && hb.Color == Windows.UI.Color.FromArgb(255, 255, 210, 122);
                    log.Add($"hidden_tab_inline=true same_formset_row_buttons={VisibleTabsPanel.Children.Count} expected_formset_tabs={_catalog.FormSets.Count} hidden_tab_buttons={_tabButtons.Count(kv => kv.Key.HiddenByFirmwareTable)} hidden_tab_selected={ReferenceEquals(_selectedFormSet, hidden)} hidden_tab_amber_highlight={hiddenAmber} inspector_closed_for_navigation={InspectorPanel.Visibility != Visibility.Visible}");
                    await CaptureUiAsync(directory, "04-virtual-hidden-formset.png", log);
                }
                if (_catalog is not null)
                {
                    int fakeReturns = _catalog.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).Count(i => i.Kind == "Ref" && i.Prompt.StartsWith("返回"));
                    int realRefs = _catalog.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).Count(i => i.Kind == "Ref");
                    log.Add($"VIRTUAL_MENU_STRUCTURE refs={realRefs} fake_return_refs={fakeReturns} forms={_catalog.FormSets.Sum(fs => fs.Forms.Count)}");
                    var bootFs = _catalog.FormSets.First(fs => fs.Title == "启动" && !fs.HiddenByFirmwareTable);
                    var efiForm = bootFs.Forms.First(f => f.Title == "EFI 启动顺序");
                    await ShowFormAsync(bootFs, efiForm, true);
                    log.Add($"VIRTUAL_EFI_BOOT_ORDER items={string.Join(" / ", efiForm.Items.Select(i => i.PromptDisplay))} ref_count={efiForm.Items.Count(i => i.Kind == "Ref")}");
                    await CaptureUiAsync(directory, "18-virtual-efi-boot-order-no-back.png", log);
                    var legacyForm = bootFs.Forms.First(f => f.Title == "传统启动顺序");
                    await ShowFormAsync(bootFs, legacyForm, true);
                    log.Add($"VIRTUAL_LEGACY_BOOT_ORDER items={string.Join(" / ", legacyForm.Items.Select(i => i.PromptDisplay))} ref_count={legacyForm.Items.Count(i => i.Kind == "Ref")}");
                    await CaptureUiAsync(directory, "19-virtual-legacy-boot-order-no-back.png", log);
                }
                if (_workspace is not null)
                {
                    var disposable = await _workspace.AddVirtualAsync(_bundledVirtualPath);
                    string disposableDir = disposable.RecordDirectory;
                    await _workspace.RemoveRecordAsync(disposable);
                    log.Add($"DELETE_MANAGED_RECORD removed_from_library={!_workspace.Records.Any(x => ReferenceEquals(x, disposable))} managed_dir_removed={!Directory.Exists(disposableDir)} source_asset_still_exists={File.Exists(_bundledVirtualPath)}");
                }
            }
            var real = _workspace?.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady);
            if (real is not null && _workspace is not null)
            {
                _suppressSelection = true; SourceList.SelectedItem = real; _suppressSelection = false;
                await DisplayRecordAsync(real);
                log.Add($"real={real.DisplayName} formsets={_catalog?.FormSets.Count} visible={_catalog?.FormSets.Count(f => !f.HiddenByFirmwareTable)} hidden={_catalog?.FormSets.Count(f => f.HiddenByFirmwareTable)} questions={_catalog?.FormSets.Sum(f => f.Stats.Questions)} options={_catalog?.FormSets.Sum(f => f.Stats.Options)}");
                log.Add($"real_tabs_inline=true same_formset_row_buttons={VisibleTabsPanel.Children.Count} expected_formset_tabs={_catalog?.FormSets.Count} hidden_tab_buttons={_tabButtons.Count(kv => kv.Key.HiddenByFirmwareTable)}");
                OpenSourceMenuItem_Click(new Button { Tag = real }, new RoutedEventArgs());
                await Task.Delay(75);
                log.Add($"COPY_SOURCE_PATH_FLASH first_pulse={real.IsHighlighted} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} toast_icon={NavToastIcon.Glyph} status={EngineStatusText.Text}");
                await CaptureUiAsync(directory, "18-copy-source-path-flash.png", log);
                await Task.Delay(1000);
                log.Add($"COPY_SOURCE_PATH_FLASH_FINISHED highlighted_after={real.IsHighlighted} toast_visible_after={NavToast.Visibility == Visibility.Visible}");
                OpenSourceLocationButton_Click(new Button(), new RoutedEventArgs());
                await Task.Delay(75);
                log.Add($"COPY_SOURCE_PATH_FLASH_HEADER first_pulse={real.IsHighlighted} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} status={EngineStatusText.Text}");
                await Task.Delay(800);
                log.Add($"COPY_SOURCE_PATH_FLASH_HEADER_FINISHED highlighted_after={real.IsHighlighted}");
                log.Add($"GENERATOR_PANEL_MARGIN={GeneratorPanel.Margin}");
                await CaptureUiAsync(directory, "05-real-main.png", log);
                var boot = _catalog!.FormSets.First(fs => fs.Title == "Boot" && !fs.HiddenByFirmwareTable);
                await SelectFormSetAsync(boot);
                await CaptureUiAsync(directory, "06-real-boot.png", log);
                log.Add($"ANIMATION_TAB cues={_navigationAnimationCount} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} {NavigationToastDiagnostics()}");
                var hit = _searchHits.FirstOrDefault(h => h.Item.Prompt == "Hyper-Threading" && h.Form.Title == "CPU Configuration" && h.FormSet.HiddenByFirmwareTable);
                if (hit is not null)
                {
                    await NavigateToHitAsync(hit);
                    log.Add($"search_hit={hit.PathText} hidden_formset={hit.FormSet.HiddenByFirmwareTable} options={hit.Item.Options.Count} conditions={hit.Item.Conditions.Count} default={hit.Item.DisplayValue} inspector_hint={InspectorSimHint.Text} inspector_options_title={InspectorOptionsTitle.Text}");
                    await CaptureUiAsync(directory, "07-real-search-hyper-threading.png", log);
                    log.Add($"ANIMATION_SEARCH cues={_navigationAnimationCount} toast_visible={NavToast.Visibility == Visibility.Visible} toast_text={NavToastText.Text} {NavigationToastDiagnostics()}");
                }
                else log.Add("SEARCH_HIT_NOT_FOUND");
                var realEdit = hit?.Item;
                if (realEdit is not null)
                {
                    bool allowed = await _workspace.SetSimulationAsync(real, realEdit, "Disabled");
                    log.Add($"real_source_simulation_allowed={allowed}");
                }
                await ShowGeneratorAsync();
                log.Add($"GENERATOR_VISIBLE={GeneratorPanel.Visibility == Visibility.Visible} candidates={string.Join(";", real.Candidates.Select(c => c.Guid + "=" + c.Status))} selected={_selectedCandidate?.Guid} selected_verified={_selectedCandidate?.Verified}");
                await CaptureUiAsync(directory, "08-generator-options.png", log);
                var unverified = real.Candidates.FirstOrDefault(c => c.Buildable && !c.Verified);
                if (unverified is not null)
                {
                    bool rejected = false;
                    try { await _workspace.GenerateKitAsync(real, unverified, "srep", false); }
                    catch (MenuEngineException) { rejected = true; }
                    log.Add($"UNVERIFIED_WITHOUT_CONFIRMATION_REJECTED={rejected} output_count_still={real.Outputs.Count}");
                }
                _selectedCandidate = real.Candidates.FirstOrDefault(c => c.Verified && c.Buildable);
                GeneratorConfirmBox.Text = "";
                GeneratorProfileFullRadio.IsChecked = true;
                UpdateGeneratorSelection();
                await RunGeneratorAsync();
                var fullOut = real.Outputs.FirstOrDefault();
                log.Add($"FULL_GENERATED={fullOut is not null} dir={fullOut?.OutputDirectory} files={fullOut?.Files.Count} efis={(fullOut?.Files.Count(f => f.KindLabel == "EFI"))} cfgs={(fullOut?.Files.Count(f => f.KindLabel == "CFG"))} verified={fullOut?.Verified} config={fullOut?.ConfigPath}");
                if (fullOut is not null)
                {
                    foreach (var f in fullOut.Files) log.Add($"  FILE {f.KindLabel} {f.Size} {f.Sha256} {f.Path}");
                    await CaptureUiAsync(directory, "09-generated-full-efi-config.png", log);
                }
                GeneratorProfileSrepRadio.IsChecked = true;
                await RunGeneratorAsync();
                var srepOut = real.Outputs.FirstOrDefault();
                log.Add($"SREP_GENERATED={srepOut is not null && srepOut.Profile == "srep"} files={srepOut?.Files.Count} efis={(srepOut?.Files.Count(f => f.KindLabel == "EFI"))} cfgs={(srepOut?.Files.Count(f => f.KindLabel == "CFG"))} verified={srepOut?.Verified} outputs_total={real.Outputs.Count}");
                if (srepOut is not null)
                    foreach (var f in srepOut.Files) log.Add($"  SREP_FILE {f.KindLabel} {f.Size} {f.Sha256} {f.Path}");
                await CaptureUiAsync(directory, "10-generated-srep-history.png", log);
                GeneratorPanel.UpdateLayout();
                GeneratorPanel.ChangeView(null, GeneratorPanel.ScrollableHeight, null, true);
                await Task.Delay(250);
                log.Add($"USB_MAKER_UI elevated={MenuWorkspaceService.IsProcessElevated()} drives={_usbDrives.Count} selected={_selectedUsbDrive?.Letter} target={_selectedUsbDrive?.Display} button_enabled={UsbMakeButton.IsEnabled} permission={UsbPermissionText.Text}");
                await CaptureUiAsync(directory, "16-usb-maker.png", log);
                UsbFormatCheck.IsChecked = true; UpdateUsbControls();
                log.Add($"USB_FORMAT_OPTION warning_visible={UsbFormatWarningPanel.Visibility == Visibility.Visible} format_checked={UsbFormatCheck.IsChecked} button_enabled_without_admin={UsbMakeButton.IsEnabled} replace_check_enabled={UsbReplaceManagedCheck.IsEnabled}");
                await CaptureUiAsync(directory, "17-usb-format-option.png", log);
                UsbFormatCheck.IsChecked = false; UsbOption_Click(UsbFormatCheck, new RoutedEventArgs());
            }
            if (_workspace is not null && _selectedRecord is not null)
            {
                // Sidebar "使用引导" always returns to the start page, even when parsed sources exist.
                // The guide's "已有源文件，直接进入源文件库" remains the locate/highlight action.
                var readyForGuide = _workspace.Records.Where(r => r.IsReady && !string.IsNullOrWhiteSpace(r.CatalogPath) && File.Exists(r.CatalogPath)).ToList();
                if (readyForGuide.Count > 0)
                {
                    string displayedBefore = _selectedRecord.DisplayName;
                    bool generatorWasVisible = GeneratorPanel.Visibility == Visibility.Visible;
                    GuideButton_Click(new Button(), new RoutedEventArgs());
                    await Task.Delay(180);
                    log.Add($"SIDEBAR_GUIDE_OPENS_START_PAGE guide_visible={GuidePanel.Visibility == Visibility.Visible} highlighted={_workspace.Records.Count(r => r.IsHighlighted)} ready={readyForGuide.Count} selected={_selectedRecord.DisplayName} stayed_on_source={_selectedRecord.DisplayName == displayedBefore} generator_was_visible={generatorWasVisible} generator_visible={GeneratorPanel.Visibility == Visibility.Visible} guide_completed={_workspace.GuideCompleted} sidebar_footer_uses_guide_button={GuideButton.Content}");
                    await CaptureUiAsync(directory, "11-start-page.png", log);

                    var dismissTask = DismissGuideAsync();
                    await Task.Delay(180);
                    log.Add($"GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=dismiss_button guide_visible={GuidePanel.Visibility == Visibility.Visible} highlighted={_workspace.Records.Count(r => r.IsHighlighted)} ready={readyForGuide.Count} selected={_selectedRecord.DisplayName} selected_highlighted={_selectedRecord.IsHighlighted} guide_completed={_workspace.GuideCompleted}");
                    await CaptureUiAsync(directory, "12-library-highlight.png", log);
                    await dismissTask;
                    log.Add($"GUIDE_DISMISS_HIGHLIGHT_PULSE_FINISHED highlighted_after={_workspace.Records.Count(r => r.IsHighlighted)} guide_visible={GuidePanel.Visibility == Visibility.Visible} status={EngineStatusText.Text}");
                }
            }
            if (_workspace is not null)
            {
                var sidebarTarget = _workspace.Records.FirstOrDefault(r => !r.IsVirtual && r.IsReady && !string.IsNullOrWhiteSpace(r.CatalogPath) && File.Exists(r.CatalogPath));
                if (sidebarTarget is not null)
                {
                    async Task CheckSidebarReturnAsync(string entry)
                    {
                        bool alreadySelected = ReferenceEquals(SourceList.SelectedItem, sidebarTarget);
                        await ActivateSourceFromSidebarAsync(sidebarTarget);
                        await Task.Delay(240);
                        var expectedRoot = _catalog?.FormSets.FirstOrDefault(f => !f.HiddenByFirmwareTable);
                        log.Add($"SIDEBAR_FILE_RETURNS entry={entry} already_selected={alreadySelected} source_same={ReferenceEquals(_selectedRecord, sidebarTarget)} browser_visible={BrowserArea.Visibility == Visibility.Visible} header_visible={HeaderPanel.Visibility == Visibility.Visible} guide_visible={GuidePanel.Visibility == Visibility.Visible} generator_visible={GeneratorPanel.Visibility == Visibility.Visible} history_visible={HistoryPanel.Visibility == Visibility.Visible} comparison_visible={ComparisonPanel.Visibility == Visibility.Visible} about_visible={AboutPanel.Visibility == Visibility.Visible} inspector_visible={InspectorPanel.Visibility == Visibility.Visible} root_formset={_selectedFormSet?.TabTitle} root_form={_selectedForm?.Title} root_ok={ReferenceEquals(_selectedFormSet, expectedRoot) && _history.Count == 0} status={EngineStatusText.Text}");
                    }
                    await ActivateSourceFromSidebarAsync(sidebarTarget);
                    await Task.Delay(220);
                    var sidebarBoot = _catalog?.FormSets.FirstOrDefault(f => f.Title == "Boot" && !f.HiddenByFirmwareTable);
                    if (sidebarBoot is not null) await SelectFormSetAsync(sidebarBoot);
                    await CheckSidebarReturnAsync("browser-subpage");
                    await ShowGeneratorAsync();
                    await CheckSidebarReturnAsync("generator");
                    ShowHistoryView();
                    await CheckSidebarReturnAsync("history");
                    ShowComparisonView();
                    await CheckSidebarReturnAsync("comparison");
                    ShowAboutPanel();
                    await CheckSidebarReturnAsync("about");
                    ShowGuidePanel();
                    await CheckSidebarReturnAsync("guide");
                    var sidebarOther = _workspace.Records.FirstOrDefault(r => r.IsReady && !ReferenceEquals(r, sidebarTarget) && !string.IsNullOrWhiteSpace(r.CatalogPath) && File.Exists(r.CatalogPath));
                    if (sidebarOther is not null)
                    {
                        await ActivateSourceFromSidebarAsync(sidebarOther);
                        log.Add($"SIDEBAR_FILE_SWITCH target={sidebarOther.DisplayName} selected_same={ReferenceEquals(SourceList.SelectedItem, sidebarOther)} source_same={ReferenceEquals(_selectedRecord, sidebarOther)} browser_visible={BrowserArea.Visibility == Visibility.Visible} virtual={sidebarOther.IsVirtual} formsets={_catalog?.FormSets.Count}");
                        await ActivateSourceFromSidebarAsync(sidebarTarget);
                        log.Add($"SIDEBAR_FILE_SWITCH_BACK target={sidebarTarget.DisplayName} selected_same={ReferenceEquals(SourceList.SelectedItem, sidebarTarget)} source_same={ReferenceEquals(_selectedRecord, sidebarTarget)} browser_visible={BrowserArea.Visibility == Visibility.Visible} virtual={sidebarTarget.IsVirtual}");
                    }
                }
            }
            log.Add($"GUIDE_COMPLETED_FINAL={_workspace?.GuideCompleted}");
            log.Add($"NAV_ANIMATION_CUES_TOTAL={_navigationAnimationCount}");
            log.Add("DIAGNOSTICS_OK");
        }
        catch (Exception ex)
        {
            log.Add("DIAGNOSTICS_ERROR " + ex);
            LogUiError("diagnostics", ex);
        }
        await File.WriteAllLinesAsync(Path.Combine(directory, "diagnostics.txt"), log);
        Close();
    }
}

public sealed record SimChoice(MenuItemInfo Item, string Label);

public enum NavigationKind { Initial, Tab, Enter, Back, Search }

public sealed class EvidencePreviewItem
{
    public string Label { get; set; } = "";
    public string RelativePath { get; set; } = "";
    public string FullPath { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public override string ToString() => RelativePath;
}

public sealed class SearchHit(FormSetInfo fs, FormInfo form, MenuItemInfo item, string pathText)
{
    public FormSetInfo FormSet { get; } = fs;
    public FormInfo Form { get; } = form;
    public MenuItemInfo Item { get; } = item;
    public string PathText { get; } = pathText;
    public bool Matches(string query)
    {
        string hay = $"{Item.Prompt} {Item.Help} {Item.Kind} {Item.KindLabel} {Item.VarStoreId} {Item.VarOffset} {Item.QuestionId} {PathText}".ToLowerInvariant();
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(t => hay.Contains(t.ToLowerInvariant()));
    }
    public override string ToString() => $"{Item.PromptDisplay}    —    {PathText}";
}
