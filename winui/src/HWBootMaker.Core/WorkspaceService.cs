using System.Collections.ObjectModel;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace HWBootMaker.Core;

/// <summary>
/// Owns the per-user source ledger. Every record has an isolated source snapshot,
/// analysis directory and staged-output directory, keyed by its own record id.
/// </summary>
public sealed class WorkspaceService
{
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    private LedgerDocument _ledger = new();

    public string Root { get; }
    public string RecordsDirectory { get; }
    public string RuntimeTempDirectory { get; }
    public string LedgerPath { get; }
    public string EnginePath { get; }
    public EngineService Engine { get; }
    public ObservableCollection<SourceRecord> Records { get; } = new();

    public static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public WorkspaceService(string root, string? explicitEnginePath = null)
    {
        Root = Path.GetFullPath(root);
        RecordsDirectory = Path.Combine(Root, "sources");
        RuntimeTempDirectory = Path.Combine(Root, "runtime-temp");
        LedgerPath = Path.Combine(Root, "library.json");
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(RecordsDirectory);
        Directory.CreateDirectory(RuntimeTempDirectory);
        EnginePath = explicitEnginePath ?? EngineLocator.FindEngine();
        Engine = new EngineService(EnginePath, RuntimeTempDirectory);
    }

    public async Task InitializeAsync(string bundledVirtualBiosPath, CancellationToken ct = default)
    {
        if (File.Exists(LedgerPath))
        {
            try
            {
                _ledger = JsonSerializer.Deserialize<LedgerDocument>(await File.ReadAllTextAsync(LedgerPath, ct), JsonOpts) ?? new();
                if (_ledger.SchemaVersion != 1) throw new JsonException("不支持的台账版本。");
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                var backup = LedgerPath + ".unreadable-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                try { File.Move(LedgerPath, backup, overwrite: false); } catch { }
                _ledger = new LedgerDocument();
            }
        }
        Records.Clear();
        foreach (var r in _ledger.Records) Records.Add(r);
        if (!_ledger.VirtualDemoSeeded)
        {
            if (!File.Exists(bundledVirtualBiosPath))
                throw new EngineException($"应用附带的虚拟 BIOS 样本不存在：{bundledVirtualBiosPath}");
            await AddVirtualDemoAsync(bundledVirtualBiosPath, seedFlagAlreadyCovered: true, ct);
            _ledger.VirtualDemoSeeded = true;
            await SaveAsync(ct);
        }
    }

    public async Task<SourceRecord> AddVirtualDemoAsync(string bundledVirtualBiosPath, bool seedFlagAlreadyCovered = false, CancellationToken ct = default)
    {
        bundledVirtualBiosPath = Path.GetFullPath(bundledVirtualBiosPath);
        if (!File.Exists(bundledVirtualBiosPath)) throw new FileNotFoundException("虚拟 BIOS 演示文件不存在。", bundledVirtualBiosPath);
        var record = NewRecord("virtual", bundledVirtualBiosPath, Path.GetFileName(bundledVirtualBiosPath));
        Directory.CreateDirectory(Path.Combine(record.RecordDirectory, "source"));
        record.SnapshotPath = Path.Combine(record.RecordDirectory, "source", Path.GetFileName(bundledVirtualBiosPath));
        await CopyFileAsync(bundledVirtualBiosPath, record.SnapshotPath, ct);
        record.Size = new FileInfo(record.SnapshotPath).Length;
        record.Sha256 = EngineService.ComputeSha256(record.SnapshotPath);
        Records.Insert(0, record);
        if (!seedFlagAlreadyCovered) _ledger.VirtualDemoSeeded = true;
        await SaveAsync(ct);
        return record;
    }

    public async Task<SourceRecord> ImportAsync(string originalPath, CancellationToken ct = default)
    {
        originalPath = Path.GetFullPath(originalPath);
        if (!File.Exists(originalPath)) throw new FileNotFoundException("选择的源文件不存在。", originalPath);
        var record = NewRecord("imported", originalPath, Path.GetFileName(originalPath));
        var safeName = SanitizeFileName(Path.GetFileName(originalPath));
        Directory.CreateDirectory(Path.Combine(record.RecordDirectory, "source"));
        record.SnapshotPath = Path.Combine(record.RecordDirectory, "source", safeName);
        try
        {
            await CopyFileAsync(originalPath, record.SnapshotPath, ct);
            record.Size = new FileInfo(record.SnapshotPath).Length;
            record.Sha256 = EngineService.ComputeSha256(record.SnapshotPath);
        }
        catch
        {
            try { Directory.Delete(record.RecordDirectory, recursive: true); } catch { }
            throw;
        }
        Records.Insert(0, record);
        await SaveAsync(ct);
        return record;
    }

    private SourceRecord NewRecord(string kind, string originalPath, string displayName)
    {
        var id = "r" + Guid.NewGuid().ToString("N")[..11];
        var dir = Path.Combine(RecordsDirectory, id);
        Directory.CreateDirectory(dir);
        return new SourceRecord
        {
            Id = id, Kind = kind, DisplayName = displayName,
            OriginalPath = Path.GetFullPath(originalPath), RecordDirectory = dir,
            AnalysisWorkDir = Path.Combine(dir, "analysis"),
            ImportedUtc = DateTimeOffset.UtcNow.ToString("O"), Status = "pending"
        };
    }

    public async Task<bool> AnalyzeAsync(SourceRecord record, CancellationToken ct = default)
    {
        record.Status = "analyzing";
        record.Error = "";
        await SaveAsync(ct);
        try
        {
            var summary = await Engine.AnalyzeAsync(record, ct);
            record.Summary = summary;
            record.Sha256 = summary.InputSha256;
            record.LastAnalyzedUtc = DateTimeOffset.UtcNow.ToString("O");
            record.Status = "ready";
            WritePathsManifest(record);
            record.NotifyDerived();
            await SaveAsync(ct);
            return true;
        }
        catch (OperationCanceledException)
        {
            record.Status = record.Summary is null ? "pending" : "ready";
            await SaveAsync(CancellationToken.None);
            throw;
        }
        catch (Exception ex)
        {
            record.Status = "error";
            record.Error = ex.Message;
            await SaveAsync(CancellationToken.None);
            return false;
        }
    }

    public async Task<BuildOutputInfo> StageAsync(SourceRecord record, CandidateInfo candidate, string profile,
        bool allowUnverified, CancellationToken ct = default)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var guid = candidate.Guid.Length >= 8 ? candidate.Guid[..8] : candidate.Guid;
        var folder = $"{stamp}_{profile}_{guid}_{Guid.NewGuid().ToString("N")[..4]}";
        var stage = Path.Combine(record.RecordDirectory, "kits", folder);
        var output = await Engine.BuildStageAsync(record, candidate, profile, allowUnverified, stage, ct);
        record.Builds.Insert(0, output);
        await SaveAsync(ct);
        return output;
    }

    public async Task RemoveRecordAsync(SourceRecord record, bool deleteManagedFiles = true, CancellationToken ct = default)
    {
        Records.Remove(record);
        await SaveAsync(ct);
        if (!deleteManagedFiles) return;
        var managedRoot = Path.GetFullPath(RecordsDirectory) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(record.RecordDirectory);
        if (target.StartsWith(managedRoot, StringComparison.OrdinalIgnoreCase) && Directory.Exists(target))
            await Task.Run(() => Directory.Delete(target, recursive: true), ct);
    }

    public async Task SaveAsync(CancellationToken ct = default)
    {
        await _saveGate.WaitAsync(ct);
        try
        {
            string tmp = LedgerPath + ".tmp";
            string json;
            _ledger.SchemaVersion = 1;
            _ledger.Records = Records.ToList();
            _ledger.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
            json = JsonSerializer.Serialize(_ledger, JsonOpts);
            await File.WriteAllTextAsync(tmp, json, new UTF8Encoding(false), ct);
            File.Move(tmp, LedgerPath, overwrite: true);
        }
        finally
        {
            _saveGate.Release();
        }
    }

    public void WritePathsManifest(SourceRecord record)
    {
        var s = record.Summary;
        if (s is null) return;
        var sb = new StringBuilder();
        sb.AppendLine("HWBootMaker WinUI 3 · 源文件路径台账");
        sb.AppendLine("========================================");
        sb.AppendLine($"记录 ID    : {record.Id}");
        sb.AppendLine($"类型       : {(record.IsVirtual ? "虚拟 BIOS（合成演示，不可启动/刷写/写入U盘）" : "导入源文件")}");
        sb.AppendLine($"显示名称   : {record.DisplayName}");
        sb.AppendLine($"源 SHA-256 : {record.Sha256}");
        sb.AppendLine($"源大小     : {record.Size} 字节");
        sb.AppendLine($"导入时间   : {record.ImportedLocal}");
        sb.AppendLine($"分析时间   : {record.LastAnalyzedLocal}");
        sb.AppendLine($"台账目录   : {record.RecordDirectory}");
        sb.AppendLine($"分析目录   : {record.AnalysisWorkDir}");
        sb.AppendLine();
        void Row(string kind, string label, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            sb.AppendLine($"[{kind}] {label}");
            sb.AppendLine("  " + path);
        }
        Row("原始来源 · 只读引用", record.IsVirtual ? "随应用附带的虚拟 BIOS 样本" : "用户选择的源文件", record.OriginalPath);
        Row("源快照 · 本记录独立副本", record.DisplayName, record.SnapshotPath);
        foreach (var fw in s.Firmwares)
        {
            Row("固件镜像", $"{fw.Id} · {fw.Family} · {fw.Sha256}", fw.SourceFullPath);
            Row("固件分析 · 模块清单", "名称 / 类型 / GUID / 大小 / SHA / FV偏移 / 文件偏移", fw.ModulesManifestPath);
            Row("固件分析 · 固件卷树", "Firmware Volume / FFS 结构", fw.FvsJsonPath);
        }
        foreach (var a in s.Artifacts)
            Row(a.Category, a.Label + " · " + a.RelativePath, a.FullPath);
        foreach (var c in s.Candidates)
        {
            Row("候选配置", $"{c.Guid} · {c.StatusLabel} · {(c.Verified ? "实际生成" : "未验证草稿，不是启动套件")}", c.ConfigPath);
            Row("候选警告", c.Guid, c.WarningPath);
        }
        foreach (var c in s.Containers.Where(c => !string.IsNullOrWhiteSpace(c.OutputRel)))
            Row("容器解包", $"{c.Id} · {c.Source} · {c.OutputRel}", c.FullPath);
        sb.AppendLine();
        sb.AppendLine("说明：同一源的所有相对路径都来自本记录的独立分析目录；不同导入记录互不覆盖。");
        if (record.IsVirtual)
            sb.AppendLine("警告：虚拟 BIOS 是合成的解析演示样本，不是真实固件镜像，也不是已验证的解锁配方。");
        var path = Path.Combine(record.RecordDirectory, "PATHS.txt");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        s.PathsManifestPath = path;
    }

    private static async Task CopyFileAsync(string source, string destination, CancellationToken ct)
    {
        await using var src = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 128, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var dst = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 128, FileOptions.Asynchronous);
        await src.CopyToAsync(dst, ct);
        await dst.FlushAsync(ct);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "source.bin" : cleaned;
    }
}
