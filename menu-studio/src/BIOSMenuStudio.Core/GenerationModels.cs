using System.Text.Json;

namespace BIOSMenuStudio.Core;

public sealed class KitCandidateInfo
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

    [System.Text.Json.Serialization.JsonIgnore] public string StatusLabel => Verified ? "已验证配方 · 可直接生成" : Status == "unverified_identical_module" ? "未验证版本 · 模块相同" : "未验证候选 · 需明确确认";
    [System.Text.Json.Serialization.JsonIgnore] public string StatusTone => Verified ? "green" : "amber";
    [System.Text.Json.Serialization.JsonIgnore] public string ShortGuid => Guid.Length >= 8 ? Guid[..8] : Guid;
    [System.Text.Json.Serialization.JsonIgnore] public string Explanation => Verified
        ? "精确匹配本机已验证的 1.15 配方，可生成正式启动套件。"
        : "未验证版本，仅生成带警告的草稿套件。";
}

public sealed class GeneratedKitFile
{
    public string Path { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore] public string KindLabel => Path.EndsWith(".EFI", StringComparison.OrdinalIgnoreCase) ? "EFI" : Path.EndsWith(".cfg", StringComparison.OrdinalIgnoreCase) ? "CFG" : Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? "清单" : "说明";
    [System.Text.Json.Serialization.JsonIgnore] public string KindTone => KindLabel == "EFI" ? "blue" : KindLabel == "CFG" ? "green" : "gray";
    [System.Text.Json.Serialization.JsonIgnore] public string SizeText => SourceRecord.FormatBytes(Size);
}

public sealed class GeneratedKitInfo
{
    public string Id { get; set; } = "";
    public string CreatedUtc { get; set; } = "";
    public string Profile { get; set; } = "full";
    public string CandidateGuid { get; set; } = "";
    public bool Verified { get; set; }
    public string Status { get; set; } = "";
    public string OutputDirectory { get; set; } = "";
    public string ManifestPath { get; set; } = "";
    public string ConfigPath { get; set; } = "";
    public List<GeneratedKitFile> Files { get; set; } = new();
    [System.Text.Json.Serialization.JsonIgnore] public string ProfileLabel => Profile == "full" ? "Full · v3.1 启动套件" : "SREP · 直启套件";
    [System.Text.Json.Serialization.JsonIgnore] public string StateLabel => Verified ? "已验证配方套件" : "未验证草稿套件";
    [System.Text.Json.Serialization.JsonIgnore] public string StateTone => Verified ? "green" : "amber";
    [System.Text.Json.Serialization.JsonIgnore] public string CreatedLocal => SourceRecord.FormatLocal(CreatedUtc);
    [System.Text.Json.Serialization.JsonIgnore] public string SummaryLine => $"{Files.Count} 个文件 · {Files.Count(f => f.KindLabel == "EFI")} 个 EFI · {Files.Count(f => f.KindLabel == "CFG")} 个配置";
}

public static class KitReportParser
{
    public static List<KitCandidateInfo> ParseCandidates(string reportPath)
    {
        var list = new List<KitCandidateInfo>();
        if (!File.Exists(reportPath)) return list;
        using var doc = JsonDocument.Parse(File.ReadAllBytes(reportPath));
        if (!doc.RootElement.TryGetProperty("firmware_candidates", out var fws) || fws.ValueKind != JsonValueKind.Array) return list;
        foreach (var fw in fws.EnumerateArray())
        {
            string fwid = Str(fw, "id"), fwsha = Str(fw, "sha256").ToUpperInvariant(), family = "";
            if (fw.TryGetProperty("fingerprint", out var fp)) family = Str(fp, "family");
            if (!fw.TryGetProperty("runtime", out var rt) || !rt.TryGetProperty("plans", out var plans) || plans.ValueKind != JsonValueKind.Array) continue;
            foreach (var plan in plans.EnumerateArray())
            {
                string module = Str(plan, "module_name"), moduleSha = Str(plan, "module_sha256").ToUpperInvariant();
                int moduleSize = (int)Long(plan, "module_size"); string launch = Str(plan, "launch_target_guess");
                if (!plan.TryGetProperty("candidates", out var cs) || cs.ValueKind != JsonValueKind.Array) continue;
                foreach (var c in cs.EnumerateArray())
                {
                    string status = Str(c, "status"), cfg = Str(c, "config_sha256").ToUpperInvariant();
                    int occurrences = (int)Long(c, "pattern_occurrences_in_module");
                    bool buildable = !string.IsNullOrWhiteSpace(cfg) && occurrences == 1 && !string.IsNullOrWhiteSpace(launch);
                    list.Add(new KitCandidateInfo
                    {
                        FirmwareId = fwid, FirmwareSha256 = fwsha, Family = family, ModuleName = module, ModuleSha256 = moduleSha,
                        ModuleSize = moduleSize, LaunchTarget = launch, Guid = Str(c, "guid"), Status = status,
                        PatternHex = Str(c, "pattern_hex").ToUpperInvariant(), ReplacementHex = Str(c, "replacement_hex").ToUpperInvariant(),
                        ConfigSha256 = cfg, ConfidenceReason = Str(c, "confidence_reason"),
                        Verified = status == "verified_recipe" && buildable, Buildable = buildable, PatternOccurrences = occurrences,
                        FileOffset = Str(c, "file_offset"), Rva = Str(c, "rva")
                    });
                }
            }
        }
        return list;
    }
    private static string Str(JsonElement e, string n) => e.TryGetProperty(n, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";
    private static long Long(JsonElement e, string n) => e.TryGetProperty(n, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var v) ? v : 0;
}
