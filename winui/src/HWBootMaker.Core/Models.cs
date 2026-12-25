using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace HWBootMaker.Core;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class SourceRecord : ObservableObject
{
    private string _id = "";
    private string _displayName = "";
    private string _kind = "imported";
    private string _originalPath = "";
    private string _snapshotPath = "";
    private long _size;
    private string _sha256 = "";
    private string _importedUtc = "";
    private string _lastAnalyzedUtc = "";
    private string _status = "pending";
    private string _error = "";
    private string _recordDirectory = "";
    private string _analysisWorkDir = "";
    private AnalysisSummary? _summary;

    public string Id { get => _id; set => Set(ref _id, value); }
    public string DisplayName { get => _displayName; set { if (Set(ref _displayName, value)) NotifyDerived(); } }
    public string Kind { get => _kind; set { if (Set(ref _kind, value)) NotifyDerived(); } }
    public string OriginalPath { get => _originalPath; set { if (Set(ref _originalPath, value)) NotifyDerived(); } }
    public string SnapshotPath { get => _snapshotPath; set { if (Set(ref _snapshotPath, value)) NotifyDerived(); } }
    public long Size { get => _size; set { if (Set(ref _size, value)) NotifyDerived(); } }
    public string Sha256 { get => _sha256; set { if (Set(ref _sha256, value)) NotifyDerived(); } }
    public string ImportedUtc { get => _importedUtc; set { if (Set(ref _importedUtc, value)) NotifyDerived(); } }
    public string LastAnalyzedUtc { get => _lastAnalyzedUtc; set { if (Set(ref _lastAnalyzedUtc, value)) NotifyDerived(); } }
    public string Status { get => _status; set { if (Set(ref _status, value)) NotifyDerived(); } }
    public string Error { get => _error; set { if (Set(ref _error, value)) NotifyDerived(); } }
    public string RecordDirectory { get => _recordDirectory; set { if (Set(ref _recordDirectory, value)) NotifyDerived(); } }
    public string AnalysisWorkDir { get => _analysisWorkDir; set { if (Set(ref _analysisWorkDir, value)) NotifyDerived(); } }
    public AnalysisSummary? Summary { get => _summary; set { if (Set(ref _summary, value)) NotifyDerived(); } }
    public ObservableCollection<BuildOutputInfo> Builds { get; set; } = new();

    [JsonIgnore] public bool IsVirtual => Kind == "virtual";
    [JsonIgnore] public string KindLabel => IsVirtual ? "内置虚拟 BIOS" : "导入源文件";
    [JsonIgnore] public string KindGlyph => IsVirtual ? "\uE7F8" : "\uE8A5";
    [JsonIgnore] public string SizeText => FormatBytes(Size);
    [JsonIgnore] public string ShaShort => Sha256.Length >= 16 ? Sha256[..16].ToUpperInvariant() + "…" : Sha256.ToUpperInvariant();
    [JsonIgnore] public string ShaMid => Sha256.Length >= 24 ? Sha256[..12].ToUpperInvariant() : Sha256.ToUpperInvariant();
    [JsonIgnore] public string ImportedLocal => FormatLocal(ImportedUtc);
    [JsonIgnore] public string LastAnalyzedLocal => FormatLocal(LastAnalyzedUtc);
    [JsonIgnore] public bool HasVerifiedRecipe => Summary?.Candidates.Any(c => c.Verified && c.Buildable) == true;
    [JsonIgnore] public bool HasBuildableCandidate => Summary?.Candidates.Any(c => c.Buildable) == true;
    [JsonIgnore] public bool IsReady => Status == "ready" && Summary is not null;
    [JsonIgnore] public string StatusLabel
    {
        get
        {
            if (Status == "analyzing") return "正在静态分析…";
            if (Status == "pending") return "等待分析";
            if (Status == "error") return "分析失败";
            if (IsVirtual) return "仅演示 · 禁止制作";
            if (HasVerifiedRecipe) return "已验证配方";
            if (HasBuildableCandidate) return "仅未验证候选";
            return "未发现可制作候选";
        }
    }
    [JsonIgnore] public string StatusTone
    {
        get
        {
            if (Status is "analyzing" or "pending") return "blue";
            if (Status == "error") return "red";
            if (IsVirtual) return "violet";
            if (HasVerifiedRecipe) return "green";
            if (HasBuildableCandidate) return "amber";
            return "gray";
        }
    }
    [JsonIgnore] public string SummaryLine
    {
        get
        {
            if (Status == "error") return string.IsNullOrWhiteSpace(Error) ? "静态分析失败" : Error;
            if (Summary is null) return IsVirtual ? "合成示例 · 无需真实硬件" : "源快照已导入，等待分析";
            var fw = Summary.Firmwares.FirstOrDefault();
            if (fw is null) return "未识别出固件卷";
            var n = $"{fw.Family} · {fw.ModuleCount} 模块 · {Summary.Candidates.Count} 个零标志候选";
            return IsVirtual ? "合成演示：" + n : n;
        }
    }
    [JsonIgnore] public string DisplayIndex => Id.Length > 6 ? Id[..6].ToUpperInvariant() : Id.ToUpperInvariant();

    public void NotifyDerived()
    {
        OnPropertyChanged(nameof(IsVirtual));
        OnPropertyChanged(nameof(KindLabel));
        OnPropertyChanged(nameof(KindGlyph));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(ShaShort));
        OnPropertyChanged(nameof(ShaMid));
        OnPropertyChanged(nameof(ImportedLocal));
        OnPropertyChanged(nameof(LastAnalyzedLocal));
        OnPropertyChanged(nameof(HasVerifiedRecipe));
        OnPropertyChanged(nameof(HasBuildableCandidate));
        OnPropertyChanged(nameof(IsReady));
        OnPropertyChanged(nameof(StatusLabel));
        OnPropertyChanged(nameof(StatusTone));
        OnPropertyChanged(nameof(SummaryLine));
        OnPropertyChanged(nameof(DisplayIndex));
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return $"{bytes / 1024d / 1024d / 1024d:F2} GiB";
        if (bytes >= 1024L * 1024) return $"{bytes / 1024d / 1024d:F2} MiB";
        if (bytes >= 1024) return $"{bytes / 1024d:F1} KiB";
        return $"{bytes} 字节";
    }

    public static string FormatLocal(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "尚未分析";
        return DateTimeOffset.TryParse(iso, out var t) ? t.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : iso;
    }
}

public sealed class AnalysisSummary
{
    public string ToolName { get; set; } = "";
    public string ToolVersion { get; set; } = "";
    public string EngineTimestamp { get; set; } = "";
    public string EngineMode { get; set; } = "";
    public double ElapsedSeconds { get; set; }
    public string InputName { get; set; } = "";
    public long InputSize { get; set; }
    public string InputSha256 { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public string ReportJsonPath { get; set; } = "";
    public string ReportMarkdownPath { get; set; } = "";
    public string ReportMarkdown { get; set; } = "";
    public string PathsManifestPath { get; set; } = "";
    public long ExtractedFiles { get; set; }
    public long ExtractedBytes { get; set; }
    public List<ContainerInfo> Containers { get; set; } = new();
    public List<FirmwareInfo> Firmwares { get; set; } = new();
    public List<CandidateInfo> Candidates { get; set; } = new();
    public List<ArtifactInfo> Artifacts { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public string EngineStdout { get; set; } = "";
    public string EngineStderr { get; set; } = "";

    [JsonIgnore] public CandidateInfo? PreferredCandidate => Candidates.FirstOrDefault(c => c.Verified && c.Buildable)
        ?? Candidates.FirstOrDefault(c => c.Buildable) ?? Candidates.FirstOrDefault();
    [JsonIgnore] public string ElapsedText => $"{ElapsedSeconds:F2} 秒";
}

public sealed class ContainerInfo
{
    public string Id { get; set; } = "";
    public string Parent { get; set; } = "";
    public string Role { get; set; } = "";
    public string Source { get; set; } = "";
    public string Name { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    public string OutputRel { get; set; } = "";
    public string FullPath { get; set; } = "";
    public int Depth { get; set; }
    public string ExtractionMethod { get; set; } = "";
    public long ExtractedFiles { get; set; }
    public long ExtractedBytes { get; set; }
}

public sealed class FirmwareInfo
{
    public string Id { get; set; } = "";
    public string ContainerId { get; set; } = "";
    public string SourceName { get; set; } = "";
    public string SourceFullPath { get; set; } = "";
    public long FileSize { get; set; }
    public string Sha256 { get; set; } = "";
    public string Family { get; set; } = "";
    public string Confidence { get; set; } = "";
    public int FingerprintScore { get; set; }
    public int ModuleCount { get; set; }
    public int FirmwareVolumeCount { get; set; }
    public long DecodedBytes { get; set; }
    public string LaunchTarget { get; set; } = "";
    public string ModulesManifestPath { get; set; } = "";
    public string FvsJsonPath { get; set; } = "";
    public List<string> ModuleNames { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public sealed class CandidateInfo
{
    public string FirmwareId { get; set; } = "";
    public string FirmwareSha256 { get; set; } = "";
    public string Family { get; set; } = "";
    public string ModuleName { get; set; } = "";
    public string ModuleSha256 { get; set; } = "";
    public int ModuleSize { get; set; }
    public string LaunchTarget { get; set; } = "";
    public string Guid { get; set; } = "";
    public string Status { get; set; } = "";
    public string PatternHex { get; set; } = "";
    public string ReplacementHex { get; set; } = "";
    public string ConfigSha256 { get; set; } = "";
    public string ConfidenceReason { get; set; } = "";
    public bool Verified { get; set; }
    public bool Buildable { get; set; }
    public int PatternOccurrences { get; set; }
    public string FileOffset { get; set; } = "";
    public string Rva { get; set; } = "";
    public string TableSection { get; set; } = "";
    public int TableRecords { get; set; }
    public string TableFileOffset { get; set; } = "";
    public string ConfigText { get; set; } = "";
    public string ConfigPath { get; set; } = "";
    public string WarningPath { get; set; } = "";
    public string VerifiedDirectory { get; set; } = "";
    public bool IsDraft { get; set; }

    [JsonIgnore] public string StatusLabel => Verified ? "已验证配方" : Status == "unverified_identical_module" ? "未验证 · 模块相同" : "未验证候选";
    [JsonIgnore] public string StatusTone => Verified ? "green" : "amber";
    [JsonIgnore] public string ShortGuid => Guid.Length >= 8 ? Guid[..8] : Guid;
    [JsonIgnore] public string ConfigShort => ConfigSha256.Length >= 12 ? ConfigSha256[..12] + "…" : ConfigSha256;
    [JsonIgnore] public string Explanation => Status switch
    {
        "verified_recipe" => "固件容器 SHA-256、目标模块 SHA-256 与 GUID 均匹配已在华为 HKFG-XX 官方 BIOS 1.15 上真机验证的配方。只对此精确配方作已验证声明。",
        "unverified_identical_module" => "目标模块字节与已验证模块相同，但整个固件/升级容器哈希并非直接验证过的版本。只能作为需要明确确认的未验证草稿。",
        _ => "在连续的 H2OFormBrowserDxe 风格表里发现零可见性标志。目标含义和安全性未经验证；错误候选可能导致 BIOS Setup 挂起。"
    };
    [JsonIgnore] public string ConfigPathExistsText => string.IsNullOrWhiteSpace(ConfigPath) ? "未生成配置草稿（需要唯一模式及启动目标）" : ConfigPath;
}

public sealed class ArtifactInfo
{
    public string FullPath { get; set; } = "";
    public string RelativePath { get; set; } = "";
    public string Label { get; set; } = "";
    public string Category { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
}

public sealed class BuildFileInfo
{
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
}

public sealed class BuildOutputInfo
{
    public string Id { get; set; } = "";
    public string CreatedUtc { get; set; } = "";
    public string Profile { get; set; } = "srep";
    public string CandidateGuid { get; set; } = "";
    public bool Verified { get; set; }
    public string Status { get; set; } = "";
    public string StageDirectory { get; set; } = "";
    public string ManifestPath { get; set; } = "";
    public string ConfigPath { get; set; } = "";
    public string SourceRecordId { get; set; } = "";
    public string EngineLog { get; set; } = "";
    public List<BuildFileInfo> Files { get; set; } = new();

    [JsonIgnore] public string ProfileLabel => Profile == "full" ? "Full · v3.1 工具链" : "SREP · 直启解锁";
    [JsonIgnore] public string CreatedLocal => SourceRecord.FormatLocal(CreatedUtc);
    [JsonIgnore] public string StateLabel => Verified ? "已验证配方套件" : "未验证草稿套件";
    [JsonIgnore] public string StateTone => Verified ? "green" : "amber";
    [JsonIgnore] public string FileCountText => $"{Files.Count} 个文件已回读";
}

public sealed class LedgerDocument
{
    public int SchemaVersion { get; set; } = 1;
    public bool VirtualDemoSeeded { get; set; }
    public string LastSelectedId { get; set; } = "";
    public string UpdatedUtc { get; set; } = "";
    public List<SourceRecord> Records { get; set; } = new();
}

public sealed class DriveInfo
{
    public string Letter { get; set; } = "";
    public string Root { get; set; } = "";
    public string Label { get; set; } = "";
    public string Filesystem { get; set; } = "";
    public int DriveType { get; set; }
    public string SerialHex { get; set; } = "";
    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public bool Removable { get; set; }
    public double TotalGib { get; set; }
    public double FreeGib { get; set; }
    [JsonIgnore] public string DisplayName => $"{Letter} · {Label} · {Filesystem} · 剩余 {FreeGib:F1} GiB";
}

public sealed class EngineRunResult
{
    public int ExitCode { get; set; }
    public string StdOut { get; set; } = "";
    public string StdErr { get; set; } = "";
}

public sealed class EngineException : Exception
{
    public EngineException(string message) : base(message) { }
}
