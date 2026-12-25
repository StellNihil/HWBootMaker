using System.Collections.ObjectModel;
using System.ComponentModel;
using HWBootMaker.Core;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

namespace HWBootMaker.Gui;

public sealed partial class MainWindow : Window
{
    private WorkspaceService? _workspace;
    private SourceRecord? _selectedRecord;
    private CandidateInfo? _selectedCandidate;
    private readonly List<PathRow> _allPaths = new();
    private readonly ObservableCollection<PathRow> _visiblePaths = new();
    private string _bundledVirtualPath = "";
    private bool _loaded;
    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        Title = "HWBootMaker 源件工作台";
        PathsList.ItemsSource = _visiblePaths;
        RootGrid.Loaded += RootGrid_Loaded;
        ConfigureWindow();
    }

    private void ConfigureWindow()
    {
        try
        {
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var id = Win32Interop.GetWindowIdFromWindow(hwnd);
            var aw = AppWindow.GetFromWindowId(id);
            var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            if (File.Exists(icon)) aw.SetIcon(icon);
            if (aw.Presenter is OverlappedPresenter presenter) presenter.Maximize();
        }
        catch
        {
            // Title bar customization is cosmetic; the app remains fully usable.
        }
    }

    private IEnumerable<string> ResolveWorkspaceCandidates()
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i].Equals("--workspace", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(args[i + 1]))
            {
                yield return Path.GetFullPath(args[i + 1]);
                yield break;
            }
        var env = Environment.GetEnvironmentVariable("HWBM_WORKSPACE");
        if (!string.IsNullOrWhiteSpace(env))
        {
            yield return Path.GetFullPath(env);
            yield break;
        }
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrWhiteSpace(local))
            yield return Path.Combine(local, "HWBootMaker", "WinUI3");
        // Portable fallback for locked-down / redirected profiles where LocalAppData
        // is not writable. The first writable location is shown in the sidebar.
        yield return Path.Combine(AppContext.BaseDirectory, "Workspace");
    }

    private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            _bundledVirtualPath = Path.Combine(AppContext.BaseDirectory, "Assets", "VirtualBIOS", "VirtualDemo_H2O_A117.fd");
            Exception? lastError = null;
            foreach (var candidate in ResolveWorkspaceCandidates())
            {
                try { _workspace = new WorkspaceService(candidate); break; }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
                {
                    lastError = ex;
                }
            }
            if (_workspace is null) throw lastError ?? new IOException("没有可写的工作区目录。");
            _workspace.Records.CollectionChanged += (_, _) => SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SourceList.ItemsSource = _workspace.Records;
            WorkspacePathText.Text = _workspace.Root;
            EngineStatusText.Text = $"引擎就绪 · HWBootMaker.exe · v1.1 GUI";
            await _workspace.InitializeAsync(_bundledVirtualPath);
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            var initial = _workspace.Records.FirstOrDefault(r => r.IsVirtual) ?? _workspace.Records.FirstOrDefault();
            if (initial is not null)
            {
                SourceList.SelectedItem = initial;
                DisplayRecord(initial);
                if (initial.Status == "pending") await RunAnalysisAsync(initial);
            }
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("--import", StringComparison.OrdinalIgnoreCase) && File.Exists(args[i + 1]))
                {
                    await ImportAndAnalyzeAsync(args[i + 1]);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            _busy = false;
            EngineStatusText.Text = "初始化失败";
            LogUiError("startup", ex);
            await ShowMessageAsync("无法初始化源件工作台", ex.Message);
        }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        try
        {
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var path = await NativeFileDialog.PickSourceFileAsync(hwnd);
            if (string.IsNullOrWhiteSpace(path)) return;
            await ImportAndAnalyzeAsync(path);
        }
        catch (Exception ex)
        {
            await ShowMessageAsync("无法打开源文件", ex.Message);
        }
    }

    private async Task ImportAndAnalyzeAsync(string path)
    {
        if (_workspace is null) return;
        if (_busy) { await ShowMessageAsync("请稍候", "当前有分析或制作操作正在进行，请等待完成后再导入。"); return; }
        SourceRecord? record = null;
        try
        {
            SetBusy(true, "正在建立独立源快照…");
            EngineStatusText.Text = "导入中：复制源快照并计算 SHA-256…";
            record = await _workspace.ImportAsync(path);
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SetBusy(false);
            SourceList.SelectedItem = record;
            DisplayRecord(record);
            await RunAnalysisAsync(record);
        }
        catch (Exception ex)
        {
            SetBusy(false);
            EngineStatusText.Text = "导入失败";
            await ShowMessageAsync("导入源文件失败", ex.Message);
        }
    }

    private async void AddDemoButton_Click(object sender, RoutedEventArgs e)
    {
        if (_workspace is null || _busy) return;
        SourceRecord? record = null;
        try
        {
            SetBusy(true, "正在复制内置虚拟 BIOS…");
            record = await _workspace.AddVirtualDemoAsync(_bundledVirtualPath);
            SourceCountText.Text = $"{_workspace.Records.Count} 个源";
            SetBusy(false);
            SourceList.SelectedItem = record;
            DisplayRecord(record);
            await RunAnalysisAsync(record);
        }
        catch (Exception ex)
        {
            SetBusy(false);
            await ShowMessageAsync("无法添加虚拟 BIOS", ex.Message);
        }
    }

    private async void ReanalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecord is not null) await RunAnalysisAsync(_selectedRecord);
    }

    private async Task RunAnalysisAsync(SourceRecord record)
    {
        if (_workspace is null || _busy) return;
        SetBusy(true, $"正在分析 {record.DisplayName}…");
        EngineStatusText.Text = "正在静态分析：不运行厂商EXE，不刷写固件…";
        if (ReferenceEquals(_selectedRecord, record)) DisplayRecord(record);
        bool ok;
        try
        {
            ok = await _workspace.AnalyzeAsync(record);
        }
        catch (OperationCanceledException)
        {
            SetBusy(false);
            return;
        }
        SetBusy(false);
        EngineStatusText.Text = ok ? $"分析完成 · {record.DisplayName} · {record.LastAnalyzedLocal}" : "分析失败：请查看源详情与报告";
        if (ReferenceEquals(_selectedRecord, record)) DisplayRecord(record);
    }

    private void SetBusy(bool busy, string? workingText = null)
    {
        _busy = busy;
        ImportButton.IsEnabled = !busy;
        AddDemoButton.IsEnabled = !busy;
        SourceList.IsEnabled = !busy;
        if (_selectedRecord is not null)
        {
            ReanalyzeButton.IsEnabled = !busy && _selectedRecord.Status != "analyzing";
            var canBuild = !busy && !_selectedRecord.IsVirtual && _selectedRecord.IsReady &&
                           (_selectedCandidate ?? _selectedRecord.Summary?.PreferredCandidate)?.Buildable == true;
            StageButton.IsEnabled = canBuild;
            SrepProfileRadio.IsEnabled = canBuild;
            FullProfileRadio.IsEnabled = canBuild;
        }
        if (workingText is not null) StageWorkingText.Text = workingText;
        if (busy && _selectedRecord?.IsVirtual != true)
        {
            StageProgress.IsActive = true;
            StageProgress.Visibility = Visibility.Visible;
        }
    }

    private void SourceList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SourceList.SelectedItem is SourceRecord record) DisplayRecord(record);
    }

    private static SolidColorBrush Brush(Windows.UI.Color color) => new(color);
    private static SolidColorBrush ToneFg(string tone) => new(TonePalette.Foreground(tone));
    private static SolidColorBrush ToneBg(string tone) => new(TonePalette.Background(tone));

    private void DisplayRecord(SourceRecord r)
    {
        _selectedRecord = r;
        _selectedCandidate = null;
        BreadcrumbText.Text = r.IsVirtual ? "源文件台账 / 内嵌虚拟 BIOS 演示样本" : "源文件台账 / 导入的源文件";
        SourceNameText.Text = r.DisplayName;
        var kindTone = r.IsVirtual ? "violet" : "blue";
        KindBadge.Background = ToneBg(kindTone);
        KindBadgeText.Foreground = ToneFg(kindTone);
        KindBadgeText.Text = r.KindLabel;
        StatusBadge.Background = ToneBg(r.StatusTone);
        StatusBadgeText.Foreground = ToneFg(r.StatusTone);
        StatusBadgeText.Text = r.StatusLabel;
        RecordIdText.Text = $"记录 {r.Id.ToUpperInvariant()}";
        SourcePathText.Text = r.IsVirtual ? $"合成演示样本（随应用附带）  ·  {r.SnapshotPath}" : $"原始来源：{r.OriginalPath}";
        SourceShaText.Text = string.IsNullOrWhiteSpace(r.Sha256) ? "—" : r.Sha256.ToUpperInvariant();
        SourceSizeText.Text = r.SizeText;
        SourceElapsedText.Text = r.Summary is null ? "—" : r.Summary.ElapsedText;
        SourceAnalyzedText.Text = r.LastAnalyzedLocal;
        OpenSourceFolderButton.IsEnabled = File.Exists(r.SnapshotPath);
        ReanalyzeButton.IsEnabled = !_busy && r.Status != "analyzing";

        if (r.Status == "analyzing")
        {
            ShowHeaderInfo(InfoBarSeverity.Informational, "正在静态分析…", "只把源文件作为数据读取。厂商升级EXE不会被执行，也不会写入固件。");
        }
        else if (r.Status == "error")
        {
            ShowHeaderInfo(InfoBarSeverity.Error, "静态分析失败", string.IsNullOrWhiteSpace(r.Error) ? "引擎没有返回更多原因。" : r.Error);
        }
        else if (r.IsVirtual && r.IsReady)
        {
            ShowHeaderInfo(InfoBarSeverity.Warning, "虚拟 BIOS 演示样本 · 不是真实固件", "这是合成的 UEFI 卷，只用于在 Windows 上练习查找提取路径和候选配置。不能启动、刷写或写入U盘；所有候选均为未验证草稿。");
        }
        else if (r.HasVerifiedRecipe)
        {
            ShowHeaderInfo(InfoBarSeverity.Success, "发现精确匹配的已验证配方", "仅在固件容器、H2OFormBrowserDxe 模块哈希和 GUID 三者均匹配已验证的 HKFG-XX 1.15 配方时给出此标记。其他机型/版本不会继承该声明。");
        }
        else if (r.Status == "ready" && r.HasBuildableCandidate)
        {
            ShowHeaderInfo(InfoBarSeverity.Warning, "未发现已验证配方 · 只有未验证候选", "工具列出的零标志 GUID 只是静态启发式证据，不代表目标隐藏菜单已确认。生成草稿前必须显式输入风险确认。");
        }
        else if (r.Status == "ready")
        {
            ShowHeaderInfo(InfoBarSeverity.Warning, "未发现可制作的候选", "没有可唯一生成配置的零标志记录；可继续查看已经解包/分析的路径与报告。");
        }
        else
        {
            HeaderInfoBar.IsOpen = false;
        }

        UpdatePathView(r);
        UpdateCandidateView(r);
        RefreshOutputPanel(r, resetStageMessages: true);
        UpdateReportView(r);
    }

    private void ShowHeaderInfo(InfoBarSeverity severity, string title, string message)
    {
        HeaderInfoBar.Severity = severity;
        HeaderInfoBar.Title = title;
        HeaderInfoBar.Message = message;
        HeaderInfoBar.IsOpen = true;
    }

    private void UpdatePathView(SourceRecord r)
    {
        var s = r.Summary;
        _allPaths.Clear();
        if (s is null)
        {
            FwFamilyText.Text = "—";
            FwFamilySubText.Text = r.Status == "error" ? "分析失败" : "等待分析";
            ModulesCountText.Text = "—";
            VolumesSubText.Text = "PE32 / TE 模块";
            CandidatesSubText.Text = "零标志候选 —";
            LaunchTargetText.Text = "—";
            ExtractionChainTitle.Text = r.Status == "error" ? "没有可展示的分析路径" : "正在准备路径台账…";
            ExtractionChainDetail.Text = r.Status == "error" ? r.Error : "分析完成后会列出每个真实提取文件、配置草稿和报告。";
            OpenPathsManifestButton.IsEnabled = false;
            OpenPathsManifestButton.Tag = "";
            RefreshPathFilter();
            return;
        }
        var fw = s.Firmwares.FirstOrDefault();
        FwFamilyText.Text = fw is null ? "未识别固件" : fw.Family;
        FwFamilySubText.Text = fw is null ? "0 个固件镜像" : $"{fw.Confidence} 置信度 · 指纹分数 {fw.FingerprintScore}";
        ModulesCountText.Text = fw is null ? "0" : $"{fw.ModuleCount} / {fw.FirmwareVolumeCount}";
        VolumesSubText.Text = fw is null ? "模块 / 固件卷" : $"{SourceRecord.FormatBytes(fw.FileSize)} 固件" + (fw.DecodedBytes > 0 ? $" · 已解码 {SourceRecord.FormatBytes(fw.DecodedBytes)}" : " · 未压缩演示卷");
        CandidatesSubText.Text = $"零标志候选 {s.Candidates.Count} · 已验证 {s.Candidates.Count(c => c.Verified)}";
        LaunchTargetText.Text = string.IsNullOrWhiteSpace(fw?.LaunchTarget) ? "未确定" : fw.LaunchTarget;
        var target = s.Candidates.FirstOrDefault();
        if (fw is not null && target is not null)
        {
            ExtractionChainTitle.Text = r.IsVirtual ? "合成固件：源快照 → UEFI FV → H2OFormBrowserDxe → 演示草稿" : "原始升级包 → 解包固件 → H2OFormBrowserDxe → 候选配置";
            ExtractionChainDetail.Text = $"模块 {target.ModuleName} 在 .data 中的偏移 {target.TableFileOffset} 处有 {target.TableRecords} 条连续 GUID+标志记录；共发现 {s.Candidates.Count} 个零标志候选，每个模式在模块中出现 {target.PatternOccurrences} 次，已生成 {s.Candidates.Count(c => !string.IsNullOrWhiteSpace(c.ConfigPath))} 份{(r.IsVirtual ? "演示草稿" : s.Candidates.Any(c => c.Verified) ? "配置/草稿" : "未验证草稿")}。下方每一条都是本记录工作目录内可打开的真实路径。";
        }
        else
        {
            ExtractionChainTitle.Text = "已生成静态分析产物，但没有 FormBrowser 零标志候选";
            ExtractionChainDetail.Text = $"已解析 {s.Firmwares.Count} 个固件镜像、{s.Containers.Count} 个容器节点；可查看模块清单、报告和所有已解包实体文件。";
        }
        OpenPathsManifestButton.IsEnabled = File.Exists(s.PathsManifestPath);
        OpenPathsManifestButton.Tag = s.PathsManifestPath;

        void Add(string category, string tone, string label, string fullPath, string subtitle)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return;
            _allPaths.Add(new PathRow { Category = category, Tone = tone, Label = label, FullPath = fullPath, Subtitle = subtitle });
        }
        Add("原始来源", r.IsVirtual ? "violet" : "blue",
            r.IsVirtual ? "随应用附带的虚拟 BIOS 样本（仅只读）" : "用户选择的原始源文件（只读引用，不被修改）",
            r.OriginalPath, r.IsVirtual ? "合成 UEFI 演示卷 · 非真实固件、不可刷写" : $"导入时保存的独立副本来源 · {r.SizeText}");
        Add("源快照", "blue", "本记录独立的源快照", r.SnapshotPath, $"记录 {r.Id} · {r.SizeText} · SHA-256 {Short(r.Sha256)}");
        Add("记录目录", "gray", "此源文件的独立台账目录（source / analysis / kits）", r.RecordDirectory, "源快照、分析结果、路径台账和制作输出都按此记录隔离");
        foreach (var f in s.Firmwares)
            Add("固件镜像", "blue", $"{f.Id} · {f.Family} · {f.Confidence} 置信度", f.SourceFullPath, $"{f.ModuleCount} 个模块 · {f.FirmwareVolumeCount} 个固件卷 · SHA-256 {Short(f.Sha256)}");
        if (File.Exists(s.PathsManifestPath))
            Add("路径台账", "blue", "PATHS.txt · 本记录全部真实路径的可读清单", s.PathsManifestPath, "可直接用记事本打开，或从右侧复制/定位");
        foreach (var a in s.Artifacts)
        {
            var tone = a.Category switch { "未验证草稿" => "amber", "已验证配方产物" => "green", "固件分析" => "blue", _ => "gray" };
            Add(a.Category, tone, $"{a.Label} · {a.RelativePath}", a.FullPath, $"{SourceRecord.FormatBytes(a.Size)} · SHA-256 {Short(a.Sha256)}");
        }
        foreach (var c in s.Containers.Where(c => !string.IsNullOrWhiteSpace(c.OutputRel)))
        {
            var category = c.Role == "resource" ? "PE资源" : "容器解包";
            Add(category, "gray", $"{c.Id} · {c.Source} · {c.Name}", c.FullPath, $"{SourceRecord.FormatBytes(c.Size)} · SHA-256 {Short(c.Sha256)}");
        }
        // The same physical file can appear as a firmware candidate and a container.
        // Keep the first (richer) label while preserving a stable order.
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _allPaths.RemoveAll(p => !unique.Add(p.FullPath));
        RefreshPathFilter();
    }

    private static string Short(string? sha) => string.IsNullOrWhiteSpace(sha) ? "—" : (sha.Length > 16 ? sha[..16].ToUpperInvariant() + "…" : sha.ToUpperInvariant());

    private void RefreshPathFilter()
    {
        var query = PathFilterBox?.Text?.Trim() ?? "";
        _visiblePaths.Clear();
        foreach (var p in _allPaths)
        {
            if (query.Length == 0 || p.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.FullPath.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                p.Subtitle.Contains(query, StringComparison.OrdinalIgnoreCase))
                _visiblePaths.Add(p);
        }
        PathCountText.Text = query.Length == 0 ? $"{_allPaths.Count} 条可定位路径 · 全部对应本记录" : $"显示 {_visiblePaths.Count} / {_allPaths.Count} 条路径（筛选：{query}）";
    }

    private void PathFilterBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshPathFilter();

    private void UpdateCandidateView(SourceRecord r)
    {
        var candidates = r.Summary?.Candidates;
        CandidatesList.ItemsSource = candidates;
        if (candidates is null || candidates.Count == 0)
        {
            _selectedCandidate = null;
            CandidateDetailScroller.Visibility = Visibility.Collapsed;
            CandidateEmptyPanel.Visibility = Visibility.Visible;
            CandidateEmptyText.Text = r.IsReady ? "此源文件没有发现可用的零标志候选" : "等待静态分析完成后显示候选";
            return;
        }
        CandidateEmptyPanel.Visibility = Visibility.Collapsed;
        CandidateDetailScroller.Visibility = Visibility.Visible;
        var preferred = r.Summary!.PreferredCandidate!;
        _selectedCandidate = preferred;
        CandidatesList.SelectedItem = preferred;
        UpdateCandidateDetail(preferred);
    }

    private void CandidatesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CandidatesList.SelectedItem is not CandidateInfo candidate) return;
        _selectedCandidate = candidate;
        UpdateCandidateDetail(candidate);
        if (_selectedRecord is not null) RefreshOutputPanel(_selectedRecord, resetStageMessages: true);
    }

    private void UpdateCandidateDetail(CandidateInfo c)
    {
        CandidateGuidText.Text = c.Guid;
        CandidateModuleText.Text = $"{c.ModuleName} · {c.ModuleSize} 字节 · 家族 {c.Family}";
        CandidateLaunchText.Text = string.IsNullOrWhiteSpace(c.LaunchTarget) ? "未确定（无法生成草稿）" : c.LaunchTarget;
        CandidateModuleShaText.Text = c.ModuleSha256;
        CandidateStatusText.Text = $"{c.Status} · 匹配模式 {c.PatternOccurrences} 次 · {c.TableRecords} 条表记录";
        CandidateLocationText.Text = $".data {c.FileOffset} · RVA {c.Rva} · 表起始 {c.TableFileOffset} ({c.TableSection})";
        CandidateConfigShaText.Text = string.IsNullOrWhiteSpace(c.ConfigSha256) ? "未生成" : c.ConfigSha256;
        CandidateFindText.Text = "查找  " + c.PatternHex;
        CandidateReplaceText.Text = "替换  " + c.ReplacementHex;
        ConfigPreviewBox.Text = string.IsNullOrWhiteSpace(c.ConfigText) ? "（此候选没有生成配置草稿：模式不唯一或未识别启动目标。）" : c.ConfigText;
        ConfigPathText.Text = c.ConfigPathExistsText;
        CopyGuidButton.Tag = c.Guid;
        OpenCandidateConfigButton.Tag = c.ConfigPath;
        OpenCandidateConfigButton.IsEnabled = !string.IsNullOrWhiteSpace(c.ConfigPath) && File.Exists(c.ConfigPath);
        var isVirtual = _selectedRecord?.IsVirtual == true;
        if (c.Verified)
        {
            CandidateNoticeBorder.Background = Brush(Windows.UI.Color.FromArgb(255, 20, 58, 49));
            CandidateNoticeBorder.BorderBrush = Brush(Windows.UI.Color.FromArgb(255, 38, 105, 86));
            CandidateNoticeTitle.Text = "已验证配方 · 仅对精确匹配的固件/模块/GUID";
            CandidateNoticeTitle.Foreground = Brush(Windows.UI.Color.FromArgb(255, 112, 235, 185));
            CandidateNoticeText.Foreground = Brush(Windows.UI.Color.FromArgb(255, 177, 218, 205));
            ConfigDispositionText.Text = "已验证实际生成配置";
            ConfigDispositionText.Foreground = Brush(Windows.UI.Color.FromArgb(255, 112, 235, 185));
        }
        else
        {
            CandidateNoticeBorder.Background = Brush(Windows.UI.Color.FromArgb(255, 61, 50, 28));
            CandidateNoticeBorder.BorderBrush = Brush(Windows.UI.Color.FromArgb(255, 106, 85, 43));
            CandidateNoticeTitle.Text = isVirtual ? "虚拟演示候选 · 未验证草稿 · 永不可制作" : (c.Status == "unverified_identical_module" ? "未验证版本 · 模块相同，固件容器不同" : "未验证候选 · 只是启发式草稿");
            CandidateNoticeTitle.Foreground = Brush(Windows.UI.Color.FromArgb(255, 255, 210, 122));
            CandidateNoticeText.Foreground = Brush(Windows.UI.Color.FromArgb(255, 215, 195, 157));
            ConfigDispositionText.Text = isVirtual ? "合成演示草稿 · 不是启动套件" : "未验证草稿 · 不是启动套件";
            ConfigDispositionText.Foreground = Brush(Windows.UI.Color.FromArgb(255, 255, 210, 122));
        }
        CandidateNoticeText.Text = c.Explanation + (isVirtual ? " 此 GUID、模块与固件均为合成的演示数据。" : "") + (string.IsNullOrWhiteSpace(c.ConfidenceReason) ? "" : "\n引擎依据：" + c.ConfidenceReason);
    }

    private void UpdateReportView(SourceRecord r)
    {
        var s = r.Summary;
        if (s is null)
        {
            ReportMetaText.Text = r.Status == "error" ? "分析失败：" + r.Error : "等待静态分析完成";
            ReportTextBox.Text = "";
            OpenReportLocationButton.IsEnabled = false;
            OpenReportLocationButton.Tag = "";
            return;
        }
        ReportMetaText.Text = $"{s.ToolName} {s.ToolVersion} · {s.EngineTimestamp} · 模式 {s.EngineMode} · 耗时 {s.ElapsedSeconds:F2}s · 输入 {s.InputName}";
        ReportTextBox.Text = s.ReportMarkdown;
        OpenReportLocationButton.IsEnabled = File.Exists(s.ReportMarkdownPath);
        OpenReportLocationButton.Tag = s.ReportMarkdownPath;
    }

    private void RefreshOutputPanel(SourceRecord r, bool resetStageMessages)
    {
        if (resetStageMessages)
        {
            StageInfoBar.IsOpen = false;
            StageLogBox.Visibility = Visibility.Collapsed;
            if (!_busy) { StageProgress.IsActive = false; StageProgress.Visibility = Visibility.Collapsed; StageWorkingText.Text = ""; }
        }
        var s = r.Summary;
        var c = _selectedCandidate ?? s?.PreferredCandidate;
        if (r.IsVirtual)
        {
            OutputInfoBar.Severity = InfoBarSeverity.Warning;
            OutputInfoBar.Title = "演示样本：不会生成可启动套件，也不会写入任何磁盘";
            OutputInfoBar.Message = "虚拟 BIOS 只用于展示路径发现、候选字节模式和草稿配置。下方的草稿由冻结引擎真实生成至本记录分析目录。";
            OutputInfoBar.IsOpen = true;
            VirtualOutputPanel.Visibility = Visibility.Visible;
            RealOutputPanel.Visibility = Visibility.Collapsed;
            StageButton.IsEnabled = false;
            VirtualDraftsPanel.Children.Clear();
            if (s is not null)
            {
                foreach (var item in s.Candidates)
                {
                    var panel = new StackPanel { Spacing = 3 };
                    var header = new TextBlock { Text = $"{item.Guid} · {item.StatusLabel}", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = ToneFg("amber") };
                    var path = new TextBlock { Text = item.ConfigPath, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 11, Foreground = Brush(Windows.UI.Color.FromArgb(255, 184, 204, 224)), TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
                    panel.Children.Add(header);
                    panel.Children.Add(path);
                    var border = new Border
                    {
                        Background = Brush(Windows.UI.Color.FromArgb(255, 13, 25, 38)),
                        BorderBrush = Brush(Windows.UI.Color.FromArgb(255, 52, 42, 84)),
                        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 9, 12, 9), Child = panel
                    };
                    VirtualDraftsPanel.Children.Add(border);
                }
                var draftsDir = Path.Combine(s.OutputDirectory, "runtime_drafts");
                OpenVirtualDraftsButton.IsEnabled = Directory.Exists(draftsDir);
                OpenVirtualDraftsButton.Tag = draftsDir;
            }
            else
            {
                VirtualDraftsPanel.Children.Add(new TextBlock { Text = r.Status == "analyzing" ? "正在分析，完成后会列出演示草稿路径…" : "尚无草稿。", Foreground = ToneFg("gray"), FontSize = 12 });
                OpenVirtualDraftsButton.IsEnabled = false;
            }
            return;
        }
        VirtualOutputPanel.Visibility = Visibility.Collapsed;
        RealOutputPanel.Visibility = Visibility.Visible;
        OutputInfoBar.IsOpen = false;
        OutputCandidateText.Text = c is null ? "未发现可用候选" : $"{c.Guid} · {c.StatusLabel}";
        OutputCandidateStatusText.Text = c is null ? "请先分析一个带 FormBrowser 候选的已导入源文件。" : $"状态 {c.Status} · 配置 SHA-256 {(string.IsNullOrWhiteSpace(c.ConfigSha256) ? "未生成" : c.ConfigSha256)}";
        UnverifiedBuildNotice.Visibility = c is not null && c.Buildable && !c.Verified ? Visibility.Visible : Visibility.Collapsed;
        var ready = r.IsReady && c?.Buildable == true;
        SrepProfileRadio.IsEnabled = !_busy && ready;
        FullProfileRadio.IsEnabled = !_busy && ready;
        StageButton.IsEnabled = !_busy && ready;
        UpdateProfileHint();
        BuildsList.ItemsSource = r.Builds;
        BuildCountText.Text = $"{r.Builds.Count} 个套件";
        EmptyBuildText.Visibility = r.Builds.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateProfileHint()
    {
        if (ProfileHintText is null) return;
        ProfileHintText.Text = FullProfileRadio?.IsChecked == true
            ? "Full：v3.1 高分辨率启动器 + SREP + 手动/自动采集器；采集与自动重启仅对当前 HKFG 平台真机验证，其他机型优先 SREP 直启。"
            : "SREP 直启：根目录配置 + EFI\\BOOT\\BOOTX64.EFI=SREP，适合作为其他华为/Insyde 机型的第一步。";
    }

    private void ProfileRadio_Checked(object sender, RoutedEventArgs e) => UpdateProfileHint();

    private async void StageButton_Click(object sender, RoutedEventArgs e)
    {
        if (_workspace is null || _selectedRecord is not { } record || _selectedCandidate is not { } candidate || _busy) return;
        if (record.IsVirtual) return;
        if (!candidate.Buildable)
        {
            await ShowMessageAsync("不能制作", "此候选没有唯一模式或启动目标，不能生成套件。");
            return;
        }
        bool allowUnverified = false;
        if (!candidate.Verified)
        {
            allowUnverified = await ConfirmUnverifiedAsync(candidate);
            if (!allowUnverified) return;
        }
        string profile = FullProfileRadio.IsChecked == true ? "full" : "srep";
        SetBusy(true, "正在静态提取并生成暂存套件…");
        EngineStatusText.Text = "正在生成暂存套件：引擎重新分析源快照并逐文件回读 SHA-256…";
        StageInfoBar.IsOpen = false;
        StageLogBox.Visibility = Visibility.Collapsed;
        try
        {
            var output = await _workspace.StageAsync(record, candidate, profile, allowUnverified);
            StageInfoBar.Severity = InfoBarSeverity.Success;
            StageInfoBar.Title = "暂存套件已生成并逐文件回读";
            StageInfoBar.Message = $"{output.ProfileLabel} · {output.Files.Count} 个文件 · {output.StateLabel} · 位置：{output.StageDirectory}";
            StageInfoBar.IsOpen = true;
            StageLogBox.Text = output.EngineLog;
            StageLogBox.Visibility = Visibility.Visible;
            EngineStatusText.Text = $"暂存完成 · {output.ProfileLabel} · {output.Files.Count} 个文件已验证";
        }
        catch (Exception ex)
        {
            StageInfoBar.Severity = InfoBarSeverity.Error;
            StageInfoBar.Title = "暂存套件生成失败";
            StageInfoBar.Message = ex.Message;
            StageInfoBar.IsOpen = true;
            StageLogBox.Text = ex.Message;
            StageLogBox.Visibility = Visibility.Visible;
            EngineStatusText.Text = "暂存失败：未写入任何U盘，请查看错误详情";
        }
        finally
        {
            SetBusy(false);
            StageProgress.IsActive = false;
            StageProgress.Visibility = Visibility.Collapsed;
            StageWorkingText.Text = "";
            RefreshOutputPanel(record, resetStageMessages: false);
            BuildCountText.Text = $"{record.Builds.Count} 个套件";
            EmptyBuildText.Visibility = record.Builds.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private async Task<bool> ConfirmUnverifiedAsync(CandidateInfo c)
    {
        var input = new TextBox { PlaceholderText = "在此输入 UNDERSTAND", FontFamily = new FontFamily("Cascadia Mono, Consolas"), Margin = new Thickness(0, 10, 0, 0) };
        var panel = new StackPanel { Spacing = 9, Width = 430 };
        panel.Children.Add(new TextBlock { Text = c.Guid, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = c.Explanation, TextWrapping = TextWrapping.Wrap, Foreground = ToneFg("amber"), FontSize = 12.5 });
        panel.Children.Add(new TextBlock { Text = "确认后只会在本记录的 kits 目录生成带 UNVERIFIED 警告的草稿套件，不会写入U盘。请不要把它当作已验证的正式套件。", TextWrapping = TextWrapping.Wrap, Foreground = ToneFg("gray"), FontSize = 12 });
        panel.Children.Add(input);
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot, Title = "生成未验证草稿套件？", Content = panel,
            PrimaryButtonText = "确认生成草稿", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Close,
            IsPrimaryButtonEnabled = false
        };
        input.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = input.Text.Trim() == "UNDERSTAND";
        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary && input.Text.Trim() == "UNDERSTAND";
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
        catch
        {
            EngineStatusText.Text = title + "：" + message;
        }
    }

    private static void LogUiError(string stage, Exception ex)
    {
        try
        {
            File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "hwbm-gui-errors.log"),
                $"[{DateTimeOffset.Now:O}] {stage}: {ex}\r\n");
        }
        catch { }
    }

    private async Task CopyTextAsync(string? text, string label)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
            Clipboard.Flush();
            EngineStatusText.Text = $"已复制{label}到剪贴板";
        }
        catch (Exception ex)
        {
            EngineStatusText.Text = "复制失败：" + ex.Message;
            await Task.CompletedTask;
        }
    }

    private async void CopyPath_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path }) await CopyTextAsync(path, "路径");
    }

    private void OpenPath_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: string path } || string.IsNullOrWhiteSpace(path)) return;
        EngineStatusText.Text = ShellService.OpenLocation(path) ? "已在资源管理器中定位：" + path : "路径当前不可访问：" + path;
    }

    private async void CopyGuid_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCandidate is not null) await CopyTextAsync(_selectedCandidate.Guid, "候选 GUID");
    }

    private void OpenCandidateConfig_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedCandidate is not null && ShellService.OpenLocation(_selectedCandidate.ConfigPath))
            EngineStatusText.Text = "已定位配置：" + _selectedCandidate.ConfigPath;
    }

    private async void CopyReport_Click(object sender, RoutedEventArgs e) => await CopyTextAsync(ReportTextBox.Text, "分析报告");

    private void OpenReportLocation_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path } && ShellService.OpenLocation(path))
            EngineStatusText.Text = "已定位报告：" + path;
    }

    private void OpenBuildFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string path } && ShellService.OpenLocation(path))
            EngineStatusText.Text = "已打开套件目录：" + path;
    }

    private void OpenVirtualDraftsButton_Click(object sender, RoutedEventArgs e)
    {
        if (OpenVirtualDraftsButton.Tag is string path && ShellService.OpenLocation(path))
            EngineStatusText.Text = "已打开演示草稿目录：" + path;
    }

    private void SwitchToCandidates_Click(object sender, RoutedEventArgs e) => DetailTabs.SelectedIndex = 1;

    private void OpenWorkspaceButton_Click(object sender, RoutedEventArgs e)
    {
        if (_workspace is not null) ShellService.OpenLocation(_workspace.Root);
    }

    private void OpenSourceFolderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedRecord is not null) ShellService.OpenLocation(_selectedRecord.SnapshotPath);
    }
}
