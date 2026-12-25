using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BIOSMenuStudio.Core;

public sealed class SourceRecord : ObservableObject
{
    private string _id = "", _displayName = "", _kind = "imported", _originalPath = "", _snapshotPath = "", _sha256 = "";
    private string _importedUtc = "", _lastAnalyzedUtc = "", _status = "pending", _error = "", _recordDirectory = "";
    private string _catalogPath = "", _pathIndexPath = "", _lastEngineLog = "";
    private bool _isHighlighted;
    private long _size;
    private CatalogSummary? _summary;
    public string Id { get => _id; set => Set(ref _id, value); }
    public string DisplayName { get => _displayName; set { if (Set(ref _displayName, value)) NotifyDerived(); } }
    public string Kind { get => _kind; set { if (Set(ref _kind, value)) NotifyDerived(); } }
    public string OriginalPath { get => _originalPath; set { if (Set(ref _originalPath, value)) NotifyDerived(); } }
    public string SnapshotPath { get => _snapshotPath; set { if (Set(ref _snapshotPath, value)) NotifyDerived(); } }
    public long Size { get => _size; set { if (Set(ref _size, value)) NotifyDerived(); } }
    public string Sha256 { get => _sha256; set { if (Set(ref _sha256, value)) NotifyDerived(); } }
    public string ImportedUtc { get => _importedUtc; set => Set(ref _importedUtc, value); }
    public string LastAnalyzedUtc { get => _lastAnalyzedUtc; set { if (Set(ref _lastAnalyzedUtc, value)) NotifyDerived(); } }
    public string Status { get => _status; set { if (Set(ref _status, value)) NotifyDerived(); } }
    public string Error { get => _error; set { if (Set(ref _error, value)) NotifyDerived(); } }
    public string RecordDirectory { get => _recordDirectory; set => Set(ref _recordDirectory, value); }
    public string CatalogPath { get => _catalogPath; set => Set(ref _catalogPath, value); }
    public string PathIndexPath { get => _pathIndexPath; set => Set(ref _pathIndexPath, value); }
    public string LastEngineLog { get => _lastEngineLog; set => Set(ref _lastEngineLog, value); }
    public CatalogSummary? Summary { get => _summary; set { if (Set(ref _summary, value)) NotifyDerived(); } }
    public Dictionary<string, string> SimulatedSelections { get; set; } = new();
    [JsonIgnore] public bool IsHighlighted { get => _isHighlighted; set => Set(ref _isHighlighted, value); }
    public List<KitCandidateInfo> Candidates { get; set; } = new();
    public List<GeneratedKitInfo> Outputs { get; set; } = new();

    [JsonIgnore] public bool IsVirtual => Kind == "virtual";
    [JsonIgnore] public bool IsReady => Status == "ready";
    [JsonIgnore] public bool HasBuildableKit => !IsVirtual && Candidates.Any(c => c.Buildable);
    [JsonIgnore] public bool HasVerifiedKit => !IsVirtual && Candidates.Any(c => c.Verified && c.Buildable);
    [JsonIgnore] public string KitAvailability => IsVirtual ? "虚拟演示源不生成真实启动套件" : Candidates.Count == 0 ? "未发现可生成的 SREP 候选" : HasVerifiedKit ? "可生成已验证 EFI / 配置配方" : "仅有未验证候选草稿";
    [JsonIgnore] public string KindLabel => IsVirtual ? "虚拟 BIOS" : "导入固件";
    [JsonIgnore] public string KindGlyph => IsVirtual ? "\uE7F8" : "\uE8A5";
    [JsonIgnore] public string SizeText => FormatBytes(Size);
    [JsonIgnore] public string ShaMid => Sha256.Length >= 12 ? Sha256[..12].ToUpperInvariant() : Sha256.ToUpperInvariant();
    [JsonIgnore] public string LastAnalyzedLocal => FormatLocal(LastAnalyzedUtc);
    [JsonIgnore] public string DisplayIndex => Id.Length > 6 ? Id[..6].ToUpperInvariant() : Id.ToUpperInvariant();
    [JsonIgnore] public string StatusLabel => Status switch
    {
        "analyzing" => "正在重建 BIOS 菜单…", "pending" => "等待重建菜单",
        "error" => "菜单重建失败", _ => IsVirtual ? "虚拟演示 · 可交互" : "真实固件 · 菜单已还原"
    };
    [JsonIgnore] public string StatusTone => Status switch
    {
        "analyzing" or "pending" => "blue", "error" => "red", _ => IsVirtual ? "violet" : "green"
    };
    [JsonIgnore] public string SummaryLine
    {
        get
        {
            if (Status == "error") return string.IsNullOrWhiteSpace(Error) ? "没有生成可用菜单目录" : Error;
            if (Status == "analyzing") return "静态解包、扫描 HII 并解析 IFR…";
            if (Status == "pending") return "源快照已保存，等待解析";
            if (Summary is null) return IsVirtual ? "内置合成菜单" : "尚未读取菜单目录";
            if (IsVirtual) return $"合成演示 · {Summary.FormSetCount} 个菜单集 · {Summary.FormCount} 个页面 · {Summary.QuestionCount} 项设置";
            return $"{Summary.Family} · {Summary.FormSetCount} 个菜单集（{Summary.VisibleFormSetCount} 可见 / {Summary.HiddenFormSetCount} 隐藏）· {Summary.QuestionCount} 项设置";
        }
    }
    [JsonIgnore] public string SelectorDetail => Summary is null ? "" : IsVirtual ? $"交互演示 · {Summary.OptionCount} 个选项" : $"{Summary.VisibleFormSetCount} 页签 · {Summary.FormCount} 个页面 · {(HasVerifiedKit ? "可生成已验证 EFI/配置" : HasBuildableKit ? "仅有未验证候选" : "无可生成候选")}";
    public void NotifyDerived()
    {
        foreach (var n in new[] { nameof(IsVirtual), nameof(IsReady), nameof(HasBuildableKit), nameof(HasVerifiedKit), nameof(KitAvailability), nameof(KindLabel), nameof(KindGlyph), nameof(SizeText), nameof(ShaMid),
                     nameof(LastAnalyzedLocal), nameof(DisplayIndex), nameof(StatusLabel), nameof(StatusTone), nameof(SummaryLine), nameof(SelectorDetail) })
            OnPropertyChanged(n);
    }
    public static string FormatBytes(long b) => b >= 1048576 ? $"{b / 1048576d:F2} MiB" : b >= 1024 ? $"{b / 1024d:F1} KiB" : $"{b} 字节";
    public static string FormatLocal(string? iso) => string.IsNullOrWhiteSpace(iso) ? "尚未完成" : DateTimeOffset.TryParse(iso, out var t) ? t.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : iso;
}

public sealed class LedgerDocument
{
    public int SchemaVersion { get; set; } = 1;
    public bool VirtualDemoSeeded { get; set; }
    public string VirtualDemoRevision { get; set; } = "";
    public bool GuideCompleted { get; set; }
    public string LastSelectedId { get; set; } = "";
    public string UpdatedUtc { get; set; } = "";
    public List<SourceRecord> Records { get; set; } = new();
}

public sealed class BackendRunResult { public int ExitCode { get; set; } public string StdOut { get; set; } = ""; public string StdErr { get; set; } = ""; }
public sealed class MenuEngineException : Exception { public MenuEngineException(string message) : base(message) { } }

public static class MenuEngineLocator
{
    public static string Find()
    {
        var env = Environment.GetEnvironmentVariable("BIOSMENU_ENGINE");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return Path.GetFullPath(env);
        var candidates = new List<string>();
        void AddBase(string dir)
        {
            candidates.Add(Path.Combine(dir, "engine", "BIOSMenuCore.exe"));
            candidates.Add(Path.Combine(dir, "BIOSMenuCore.exe"));
            candidates.Add(Path.Combine(dir, "dist", "BIOSMenuCore.exe"));
            candidates.Add(Path.Combine(dir, "menu-studio", "dist", "BIOSMenuCore.exe"));
        }
        AddBase(AppContext.BaseDirectory);
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 16 && current is not null; i++, current = current.Parent) AddBase(current.FullName);
        AddBase(Environment.CurrentDirectory);
        candidates.Add(Path.Combine(Environment.CurrentDirectory, "HWBootMaker", "menu-studio", "dist", "BIOSMenuCore.exe"));
        foreach (var c in candidates.Distinct(StringComparer.OrdinalIgnoreCase)) if (File.Exists(c)) return Path.GetFullPath(c);
        throw new MenuEngineException("找不到 BIOSMenuCore.exe 菜单重建引擎。请保留发布包内 engine\\BIOSMenuCore.exe，或设置 BIOSMENU_ENGINE。");
    }

    public static string FindKitCli()
    {
        foreach (var envName in new[] { "HWBM_ENGINE", "HWBootMaker_CLI" })
        {
            var env = Environment.GetEnvironmentVariable(envName);
            if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return Path.GetFullPath(env);
        }
        var candidates = new List<string>();
        void AddBase(string dir)
        {
            candidates.Add(Path.Combine(dir, "engine", "HWBootMaker.exe"));
            candidates.Add(Path.Combine(dir, "HWBootMaker.exe"));
            candidates.Add(Path.Combine(dir, "dist", "HWBootMaker.exe"));
            candidates.Add(Path.Combine(dir, "HWBootMaker", "dist", "HWBootMaker.exe"));
        }
        AddBase(AppContext.BaseDirectory);
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 16 && current is not null; i++, current = current.Parent) AddBase(current.FullName);
        AddBase(Environment.CurrentDirectory);
        foreach (var c in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            if (File.Exists(c) && !Path.GetFileName(c).Contains("Studio", StringComparison.OrdinalIgnoreCase) && !Path.GetFileName(c).Contains("BIOSMenuCore", StringComparison.OrdinalIgnoreCase))
                return Path.GetFullPath(c);
        throw new MenuEngineException("找不到 HWBootMaker.exe EFI/配置生成引擎。请保留发布包内 engine\\HWBootMaker.exe，或设置 HWBM_ENGINE。");
    }
}

public sealed class MenuEngineService
{
    private readonly string _tempDir;
    public string EnginePath { get; }
    public string KitEnginePath { get; }
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };

    public MenuEngineService(string enginePath, string tempDir)
    {
        EnginePath = Path.GetFullPath(enginePath); _tempDir = Path.GetFullPath(tempDir);
        if (!File.Exists(EnginePath)) throw new MenuEngineException($"菜单引擎不存在：{EnginePath}");
        KitEnginePath = MenuEngineLocator.FindKitCli();
        Directory.CreateDirectory(_tempDir);
    }

    public Task<BackendRunResult> RunAsync(IReadOnlyList<string> args, CancellationToken ct = default) => RunExecutableAsync(EnginePath, args, ct);
    public Task<BackendRunResult> RunKitAsync(IReadOnlyList<string> args, CancellationToken ct = default) => RunExecutableAsync(KitEnginePath, args, ct);

    private async Task<BackendRunResult> RunExecutableAsync(string executable, IReadOnlyList<string> args, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_tempDir);
        var psi = new ProcessStartInfo(executable)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            RedirectStandardInput = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(executable)!
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["TEMP"] = _tempDir; psi.Environment["TMP"] = _tempDir;
        psi.Environment["PYTHONIOENCODING"] = "utf-8"; psi.Environment["PYTHONUTF8"] = "1";
        using var p = new Process { StartInfo = psi };
        try { if (!p.Start()) throw new MenuEngineException("无法启动菜单重建引擎。"); }
        catch (Exception ex) when (ex is not MenuEngineException) { throw new MenuEngineException("无法启动菜单重建引擎：" + ex.Message); }
        p.StandardInput.Close();
        var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
        using var reg = ct.Register(() => { try { if (!p.HasExited) p.Kill(true); } catch { } });
        await p.WaitForExitAsync(ct);
        return new BackendRunResult { ExitCode = p.ExitCode, StdOut = await o, StdErr = await e };
    }

    public async Task<BackendRunResult> ExtractAsync(SourceRecord record, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(record.SnapshotPath) || !File.Exists(record.SnapshotPath)) throw new MenuEngineException("源快照不存在：" + record.SnapshotPath);
        var artifacts = Path.Combine(record.RecordDirectory, "artifacts");
        Directory.CreateDirectory(artifacts);
        return await RunAsync(new[] { "extract", "--input", record.SnapshotPath, "--out", artifacts }, ct);
    }

    public static async Task<MenuCatalog> ReadCatalogAsync(string path, CancellationToken ct = default)
    {
        await using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 128, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var cat = await JsonSerializer.DeserializeAsync<MenuCatalog>(fs, JsonOpts, ct) ?? throw new MenuEngineException("菜单目录 JSON 为空或无法解析。");
        if (cat.FormSets.Count == 0) throw new MenuEngineException("菜单目录不含任何 FormSet。");
        return cat;
    }

    public static void PrepareRuntimeKeys(MenuCatalog cat)
    {
        foreach (var fs in cat.FormSets)
            foreach (var form in fs.Forms)
                for (int i = 0; i < form.Items.Count; i++)
                {
                    var it = form.Items[i];
                    it.RuntimeIndex = i;
                    it.RuntimeKey = $"{fs.Guid}|{form.FormId}|{i}";
                }
    }

    public static CatalogSummary Summarize(MenuCatalog c)
    {
        var s = new CatalogSummary
        {
            Family = c.Firmware.Family, FirmwareId = c.Firmware.Id, FirmwareVolumes = c.Firmware.FirmwareVolumes,
            PeModules = c.Firmware.PeModules, ModulesScanned = c.ModulesScanned, HiiModuleCount = c.HiiModules.Count,
            FormSetCount = c.FormSets.Count, VisibleFormSetCount = c.FormSets.Count(f => !f.HiddenByFirmwareTable),
            HiddenFormSetCount = c.FormSets.Count(f => f.HiddenByFirmwareTable),
            FormCount = c.FormSets.Sum(f => f.Forms.Count), ReachableFormCount = c.FormSets.Sum(f => f.Forms.Count(x => x.Reachable)),
            QuestionCount = c.FormSets.Sum(f => f.Stats.Questions), OptionCount = c.FormSets.Sum(f => f.Stats.Options),
            SubmenuCount = c.FormSets.Sum(f => f.Stats.Submenus), ConditionalCount = c.FormSets.Sum(f => f.Stats.ConditionalItems),
            WarningCount = c.Warnings.Count, OtherFormSetCount = c.OtherFormSets.Count, ElapsedSeconds = c.ElapsedSeconds
        };
        return s;
    }
}

public sealed partial class MenuWorkspaceService
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private LedgerDocument _ledger = new();
    public string Root { get; }
    public string RecordsDirectory { get; }
    public string RuntimeTempDirectory { get; }
    public string LedgerPath { get; }
    public string EnginePath { get; }
    public MenuEngineService Engine { get; }
    public bool GuideCompleted => _ledger.GuideCompleted;
    public ObservableCollection<SourceRecord> Records { get; } = new();
    private static readonly JsonSerializerOptions Opts = new()
    {
        PropertyNameCaseInsensitive = true, WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public MenuWorkspaceService(string root)
    {
        Root = Path.GetFullPath(root); RecordsDirectory = Path.Combine(Root, "sources"); RuntimeTempDirectory = Path.Combine(Root, "runtime-temp");
        LedgerPath = Path.Combine(Root, "library.json");
        Directory.CreateDirectory(Root); Directory.CreateDirectory(RecordsDirectory); Directory.CreateDirectory(RuntimeTempDirectory);
        EnginePath = MenuEngineLocator.Find();
        Engine = new MenuEngineService(EnginePath, RuntimeTempDirectory);
    }

    public async Task InitializeAsync(string bundledVirtualBios, CancellationToken ct = default)
    {
        if (File.Exists(LedgerPath))
        {
            try
            {
                _ledger = JsonSerializer.Deserialize<LedgerDocument>(await File.ReadAllTextAsync(LedgerPath, ct), Opts) ?? new();
                if (_ledger.SchemaVersion != 1) throw new JsonException("不支持的台账版本");
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                try { File.Move(LedgerPath, LedgerPath + ".unreadable-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")); } catch { }
                _ledger = new LedgerDocument();
            }
        }
        Records.Clear();
        foreach (var r in _ledger.Records) { r.SimulatedSelections ??= new(); r.Candidates ??= new(); r.Outputs ??= new(); Records.Add(r); }
        if (!_ledger.VirtualDemoSeeded)
        {
            await AddVirtualAsync(bundledVirtualBios, true, ct);
            _ledger.VirtualDemoSeeded = true;
            await SaveAsync(ct);
        }
        // Existing workspaces keep their old managed virtual snapshot. Refresh the built-in demo
        // in place when the bundled sample changes, preserving the record, ID and valid simulations.
        await RefreshBundledVirtualDemoAsync(bundledVirtualBios, ct);
    }

    /// <summary>Revision of the bundled synthetic BIOS menu sample.</summary>
    public const string BundledVirtualSampleRevision = "1.0.1";

    /// <summary>
    /// Upgrade an older managed copy of the bundled virtual demo to the current sample in place.
    /// Only snapshots managed under this workspace with the bundled sample filename are touched.
    /// </summary>
    public async Task<int> RefreshBundledVirtualDemoAsync(string bundledVirtualBios, CancellationToken ct = default)
    {
        if (!File.Exists(bundledVirtualBios)) return 0;
        string bundledSha = ComputeSha256(bundledVirtualBios);
        string bundledName = Path.GetFileName(bundledVirtualBios);
        int updated = 0;
        foreach (var record in Records.Where(r => r.IsVirtual && string.Equals(Path.GetFileName(r.SnapshotPath), bundledName, StringComparison.OrdinalIgnoreCase)
                     && !string.Equals(r.Sha256, bundledSha, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                string managedRoot = Path.GetFullPath(record.RecordDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string snapshot = Path.GetFullPath(record.SnapshotPath);
                if (!snapshot.StartsWith(managedRoot, StringComparison.OrdinalIgnoreCase)) continue;
                string staged = snapshot + ".refresh-" + Guid.NewGuid().ToString("N")[..8];
                try
                {
                    await CopyFileAsync(bundledVirtualBios, staged, ct);
                    File.Move(staged, snapshot, true);
                }
                finally { if (File.Exists(staged)) try { File.Delete(staged); } catch { } }
                string catalogPath = Path.Combine(record.RecordDirectory, "catalog", "menu_catalog.json");
                if (File.Exists(catalogPath)) File.Delete(catalogPath);
                record.Size = new FileInfo(snapshot).Length;
                record.Sha256 = bundledSha;
                await FinishVirtualAsync(record, ct);
                updated++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or MenuEngineException)
            {
                // A locked or damaged managed demo must not prevent the rest of the real library loading.
            }
        }
        bool revisionChanged = !string.Equals(_ledger.VirtualDemoRevision, BundledVirtualSampleRevision, StringComparison.Ordinal);
        _ledger.VirtualDemoRevision = BundledVirtualSampleRevision;
        if (updated > 0 || revisionChanged) await SaveAsync(ct);
        return updated;
    }

    public Task<SourceRecord> AddVirtualAsync(string bundledFile, bool seeded = false, CancellationToken ct = default)
        => AddVirtualCoreAsync(Path.GetFullPath(bundledFile), seeded, ct);

    private async Task<SourceRecord> AddVirtualCoreAsync(string path, bool seeded, CancellationToken ct)
    {
        if (!File.Exists(path)) throw new FileNotFoundException("虚拟 BIOS 菜单样本不存在。", path);
        var record = NewRecord("virtual", path, Path.GetFileName(path));
        Directory.CreateDirectory(Path.Combine(record.RecordDirectory, "source"));
        record.SnapshotPath = Path.Combine(record.RecordDirectory, "source", Path.GetFileName(path));
        await CopyFileAsync(path, record.SnapshotPath, ct);
        record.Size = new FileInfo(record.SnapshotPath).Length; record.Sha256 = ComputeSha256(record.SnapshotPath);
        await FinishVirtualAsync(record, ct);
        Records.Insert(0, record);
        if (!seeded) { _ledger.VirtualDemoSeeded = true; await SaveAsync(ct); }
        return record;
    }

    private async Task FinishVirtualAsync(SourceRecord record, CancellationToken ct)
    {
        var catalogDir = Path.Combine(record.RecordDirectory, "catalog");
        Directory.CreateDirectory(catalogDir);
        var catalogPath = Path.Combine(catalogDir, "menu_catalog.json");
        await CopyFileAsync(record.SnapshotPath, catalogPath, ct);
        var cat = await MenuEngineService.ReadCatalogAsync(catalogPath, ct);
        MenuEngineService.PrepareRuntimeKeys(cat);
        foreach (var fs in cat.FormSets) foreach (var form in fs.Forms) foreach (var it in form.Items)
            if (record.SimulatedSelections.TryGetValue(it.RuntimeKey, out var sim)) it.SimulatedLabel = sim;
        record.CatalogPath = catalogPath; record.PathIndexPath = ""; record.Summary = MenuEngineService.Summarize(cat);
        record.LastAnalyzedUtc = DateTimeOffset.UtcNow.ToString("O"); record.LastEngineLog = "Virtual menu sample loaded directly (no firmware execution).";
        record.Status = "ready"; record.Error = ""; record.NotifyDerived();
    }

    public async Task<SourceRecord> ImportAsync(string originalPath, CancellationToken ct = default)
    {
        originalPath = Path.GetFullPath(originalPath);
        if (!File.Exists(originalPath)) throw new FileNotFoundException("源文件不存在。", originalPath);
        bool virtualFile = originalPath.EndsWith(".vbios.json", StringComparison.OrdinalIgnoreCase);
        var record = NewRecord(virtualFile ? "virtual" : "imported", originalPath, Path.GetFileName(originalPath));
        Directory.CreateDirectory(Path.Combine(record.RecordDirectory, "source"));
        record.SnapshotPath = Path.Combine(record.RecordDirectory, "source", SafeName(Path.GetFileName(originalPath)));
        try { await CopyFileAsync(originalPath, record.SnapshotPath, ct); record.Size = new FileInfo(record.SnapshotPath).Length; record.Sha256 = ComputeSha256(record.SnapshotPath); }
        catch { try { Directory.Delete(record.RecordDirectory, true); } catch { } throw; }
        if (virtualFile) await FinishVirtualAsync(record, ct);
        Records.Insert(0, record); await SaveAsync(ct);
        return record;
    }

    public async Task<bool> AnalyzeAsync(SourceRecord record, CancellationToken ct = default)
    {
        if (record.IsVirtual) return true;
        record.Status = "analyzing"; record.Error = ""; record.LastEngineLog = ""; await SaveAsync(ct);
        try
        {
            var result = await Engine.ExtractAsync(record, ct);
            record.LastEngineLog = result.StdOut;
            if (result.ExitCode != 0)
            {
                record.Status = "error";
                record.Error = string.IsNullOrWhiteSpace(result.StdErr) ? $"BIOSMenuCore 退出码 {result.ExitCode}" : result.StdErr.Trim();
                if (record.Error.Length > 1500) record.Error = record.Error[^1500..];
                await SaveAsync(CancellationToken.None); return false;
            }
            var catalogPath = Path.Combine(record.RecordDirectory, "artifacts", "menu_catalog.json");
            if (!File.Exists(catalogPath)) throw new MenuEngineException("后台没有生成 menu_catalog.json。");
            var cat = await MenuEngineService.ReadCatalogAsync(catalogPath, ct);
            MenuEngineService.PrepareRuntimeKeys(cat);
            record.CatalogPath = catalogPath; record.PathIndexPath = Path.Combine(record.RecordDirectory, "artifacts", "MENU_PATHS.txt");
            var fwReport = Path.Combine(record.RecordDirectory, "artifacts", "fwatlas", "report.json");
            record.Candidates = KitReportParser.ParseCandidates(fwReport);
            record.Summary = MenuEngineService.Summarize(cat); record.LastAnalyzedUtc = DateTimeOffset.UtcNow.ToString("O");
            record.Status = "ready"; record.Error = ""; record.NotifyDerived(); await SaveAsync(CancellationToken.None); return true;
        }
        catch (OperationCanceledException) { record.Status = record.Summary is null ? "pending" : "ready"; await SaveAsync(CancellationToken.None); throw; }
        catch (Exception ex)
        {
            record.Status = "error"; record.Error = ex.Message; record.NotifyDerived(); await SaveAsync(CancellationToken.None); return false;
        }
    }

    public async Task<bool> SetSimulationAsync(SourceRecord record, MenuItemInfo item, string label, CancellationToken ct = default)
    {
        if (!record.IsVirtual) return false;
        if (label == item.DefaultDisplay) { record.SimulatedSelections.Remove(item.RuntimeKey); item.SimulatedLabel = ""; }
        else { record.SimulatedSelections[item.RuntimeKey] = label; item.SimulatedLabel = label; }
        await SaveAsync(ct); return true;
    }

    public async Task ClearSimulationAsync(SourceRecord record, MenuCatalog? catalog = null, CancellationToken ct = default)
    {
        record.SimulatedSelections.Clear();
        if (catalog is not null) foreach (var fs in catalog.FormSets) foreach (var f in fs.Forms) foreach (var i in f.Items) i.SimulatedLabel = "";
        await SaveAsync(ct);
    }

    public async Task MarkGuideCompletedAsync(CancellationToken ct = default)
    {
        if (_ledger.GuideCompleted) return;
        _ledger.GuideCompleted = true; await SaveAsync(ct);
    }

    public async Task<GeneratedKitInfo> GenerateKitAsync(SourceRecord record, KitCandidateInfo candidate, string profile,
        bool allowUnverified, CancellationToken ct = default)
    {
        if (record.IsVirtual) throw new MenuEngineException("虚拟 BIOS 是合成菜单演示，不能生成真实启动 EFI 或 SREP 配置。");
        if (!candidate.Buildable) throw new MenuEngineException("此候选没有唯一的模式与启动目标，不能生成套件。");
        if (!candidate.Verified && !allowUnverified) throw new MenuEngineException("未验证候选必须明确确认后，才能生成带警告的草稿套件。");
        if (profile is not ("srep" or "full")) throw new MenuEngineException("未知输出模式。");
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var guid = candidate.Guid.Length >= 8 ? candidate.Guid[..8] : candidate.Guid;
        var outputDir = Path.Combine(record.RecordDirectory, "outputs", $"{stamp}_{profile}_{guid}_{Guid.NewGuid().ToString("N")[..4]}");
        if (Directory.Exists(outputDir)) throw new MenuEngineException("输出目录已经存在，请稍后重试。");
        var args = new List<string> { "build", "--input", record.SnapshotPath, "--profile", profile, "--candidate", candidate.Guid,
            "--stage", outputDir, "--work-dir", Path.Combine(record.RecordDirectory, "kitwork") };
        if (!candidate.Verified) args.Add("--allow-unverified");
        var result = await Engine.RunKitAsync(args, ct);
        if (result.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(result.StdErr) ? result.StdOut : result.StdErr;
            if (detail.Length > 1800) detail = detail[^1800..];
            throw new MenuEngineException($"HWBootMaker 生成失败（退出码 {result.ExitCode}）：{detail.Trim()}");
        }
        var manifestPath = Path.Combine(outputDir, "HWBOOT_KIT.json");
        if (!File.Exists(manifestPath)) throw new MenuEngineException("引擎返回成功，但输出目录没有 HWBOOT_KIT.json。");
        using var doc = JsonDocument.Parse(await File.ReadAllBytesAsync(manifestPath, ct));
        var root = doc.RootElement;
        var now = DateTimeOffset.UtcNow;
        var info = new GeneratedKitInfo
        {
            Id = $"kit-{now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}", CreatedUtc = now.ToString("O"),
            Profile = profile, CandidateGuid = candidate.Guid,
            Verified = root.TryGetProperty("verified", out var verifiedEl) && verifiedEl.GetBoolean(),
            Status = root.GetProperty("candidate").GetProperty("status").GetString() ?? candidate.Status,
            OutputDirectory = Path.GetFullPath(outputDir), ManifestPath = manifestPath
        };
        var configPath = Path.Combine(outputDir, "SREP_Config.cfg"); if (File.Exists(configPath)) info.ConfigPath = configPath;
        if (root.TryGetProperty("files", out var files))
            foreach (var f in files.EnumerateArray())
            {
                var rel = f.GetProperty("path").GetString() ?? ""; var full = Path.Combine(outputDir, rel.Replace('/', Path.DirectorySeparatorChar));
                long size = f.GetProperty("size").GetInt64(); var expected = f.GetProperty("sha256").GetString() ?? "";
                if (!File.Exists(full)) throw new MenuEngineException("生成套件缺少声明文件：" + rel);
                var actual = ComputeSha256(full);
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase) || new FileInfo(full).Length != size)
                    throw new MenuEngineException("生成套件回读校验失败：" + rel);
                info.Files.Add(new GeneratedKitFile { Path = rel, Size = size, Sha256 = actual });
            }
        info.Files.Add(new GeneratedKitFile { Path = "HWBOOT_KIT.json", Size = new FileInfo(manifestPath).Length, Sha256 = ComputeSha256(manifestPath) });
        info.Files = info.Files.OrderBy(f => f.KindLabel == "EFI" ? 0 : f.KindLabel == "CFG" ? 1 : f.KindLabel == "清单" ? 2 : 3).ThenBy(f => f.Path).ToList();
        record.Outputs.Insert(0, info); record.NotifyDerived(); await SaveAsync(ct); return info;
    }

    public async Task RemoveRecordAsync(SourceRecord record, CancellationToken ct = default)
    {
        Records.Remove(record); await SaveAsync(ct);
        var managedRoot = Path.GetFullPath(RecordsDirectory) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(record.RecordDirectory);
        if (target.StartsWith(managedRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(target))
            await Task.Run(() => Directory.Delete(target, recursive: true), ct);
    }

    private SourceRecord NewRecord(string kind, string originalPath, string displayName)
    {
        var id = "r" + Guid.NewGuid().ToString("N")[..11]; var dir = Path.Combine(RecordsDirectory, id); Directory.CreateDirectory(dir);
        return new SourceRecord { Id = id, Kind = kind, OriginalPath = originalPath, DisplayName = displayName, RecordDirectory = dir,
            ImportedUtc = DateTimeOffset.UtcNow.ToString("O"), Status = kind == "virtual" ? "ready" : "pending" };
    }
    public async Task SaveAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            _ledger.Records = Records.ToList(); _ledger.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
            var tmp = LedgerPath + ".tmp";
            await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(_ledger, Opts), new UTF8Encoding(false), ct);
            File.Move(tmp, LedgerPath, true);
        }
        finally { _gate.Release(); }
    }
    public static string ComputeSha256(string path) { using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, FileOptions.SequentialScan); return Convert.ToHexString(SHA256.HashData(s)); }
    private static async Task CopyFileAsync(string source, string dest, CancellationToken ct)
    {
        await using var s = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var d = new FileStream(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, FileOptions.Asynchronous);
        await s.CopyToAsync(d, ct); await d.FlushAsync(ct);
    }
    private static string SafeName(string name) { var invalid = Path.GetInvalidFileNameChars(); var x = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim(); return string.IsNullOrWhiteSpace(x) ? "source.bin" : x; }
}
