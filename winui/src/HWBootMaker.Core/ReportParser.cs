using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HWBootMaker.Core;

/// <summary>Maps FWAtlas report.json into a persisted, per-source view of real extraction paths.</summary>
public static class ReportParser
{
    public static AnalysisSummary Parse(string reportJsonPath, SourceRecord record)
    {
        reportJsonPath = Path.GetFullPath(reportJsonPath);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(reportJsonPath));
        var root = doc.RootElement;
        var outDir = GetString(root, "output_dir");
        if (string.IsNullOrWhiteSpace(outDir)) outDir = Path.GetDirectoryName(reportJsonPath)!;
        var s = new AnalysisSummary
        {
            OutputDirectory = Path.GetFullPath(outDir),
            ReportJsonPath = reportJsonPath,
            ReportMarkdownPath = Path.Combine(Path.GetDirectoryName(reportJsonPath)!, "REPORT.md")
        };
        if (root.TryGetProperty("tool", out var tool))
        {
            s.ToolName = GetString(tool, "name");
            s.ToolVersion = GetString(tool, "version");
            s.EngineTimestamp = GetString(tool, "timestamp");
            s.EngineMode = GetString(tool, "mode");
            s.ElapsedSeconds = GetDouble(tool, "elapsed_seconds");
        }
        if (root.TryGetProperty("input", out var input))
        {
            s.InputName = GetString(input, "name");
            s.InputSize = GetLong(input, "size");
            s.InputSha256 = GetString(input, "sha256").ToUpperInvariant();
        }
        if (root.TryGetProperty("extraction_budget", out var budget))
        {
            s.ExtractedFiles = GetLong(budget, "extracted_files");
            s.ExtractedBytes = GetLong(budget, "extracted_bytes");
        }
        if (File.Exists(s.ReportMarkdownPath)) s.ReportMarkdown = File.ReadAllText(s.ReportMarkdownPath);
        ReadStrings(root, "warnings", s.Warnings);
        ReadStrings(root, "errors", s.Errors);

        if (root.TryGetProperty("containers", out var containers) && containers.ValueKind == JsonValueKind.Array)
        {
            foreach (var c in containers.EnumerateArray())
            {
                var role = GetString(c, "role");
                var rel = GetString(c, "output_rel");
                string full;
                if (c.TryGetProperty("parent", out var parent) && parent.ValueKind == JsonValueKind.Null)
                    full = record.SnapshotPath;
                else if (!string.IsNullOrWhiteSpace(rel))
                    full = Path.Combine(s.OutputDirectory, rel.Replace('/', Path.DirectorySeparatorChar));
                else
                    full = record.SnapshotPath;
                var info = new ContainerInfo
                {
                    Id = GetString(c, "id"), Parent = GetString(c, "parent"), Role = role,
                    Source = GetString(c, "source"), Name = GetString(c, "name"),
                    Size = GetLong(c, "size"), Sha256 = GetString(c, "sha256").ToUpperInvariant(),
                    OutputRel = rel, FullPath = Path.GetFullPath(full), Depth = (int)GetLong(c, "depth")
                };
                if (c.TryGetProperty("extraction", out var ext) && ext.ValueKind == JsonValueKind.Object)
                {
                    info.ExtractionMethod = GetString(ext, "extractor");
                    info.ExtractedFiles = GetLong(ext, "extracted_files");
                    info.ExtractedBytes = GetLong(ext, "extracted_bytes");
                }
                s.Containers.Add(info);
            }
        }

        if (root.TryGetProperty("firmware_candidates", out var firmwares) && firmwares.ValueKind == JsonValueKind.Array)
        {
            foreach (var fw in firmwares.EnumerateArray())
            {
                var srcName = GetString(fw, "source_name");
                var fwFull = Path.IsPathRooted(srcName)
                    ? srcName
                    : Path.Combine(s.OutputDirectory, srcName.Replace('/', Path.DirectorySeparatorChar));
                var f = new FirmwareInfo
                {
                    Id = GetString(fw, "id"),
                    ContainerId = GetString(fw, "container_id"),
                    SourceName = srcName,
                    SourceFullPath = Path.GetFullPath(fwFull),
                    FileSize = GetLong(fw, "file_size"),
                    Sha256 = GetString(fw, "sha256").ToUpperInvariant()
                };
                if (fw.TryGetProperty("fingerprint", out var fp))
                {
                    f.Family = GetString(fp, "family");
                    f.Confidence = GetString(fp, "confidence");
                    f.FingerprintScore = (int)GetLong(fp, "score");
                }
                if (fw.TryGetProperty("parser", out var parser))
                {
                    f.ModuleCount = (int)GetLong(parser, "pe_modules");
                    f.FirmwareVolumeCount = (int)GetLong(parser, "all_firmware_volumes_including_nested");
                    f.DecodedBytes = GetLong(parser, "decoded_bytes");
                    ReadStrings(parser, "warnings_sample", f.Warnings);
                }
                var modRel = GetString(fw, "modules_manifest");
                if (!string.IsNullOrWhiteSpace(modRel))
                    f.ModulesManifestPath = Path.Combine(s.OutputDirectory, modRel.Replace('/', Path.DirectorySeparatorChar));
                var fvsRel = GetString(fw, "fvs_json");
                if (!string.IsNullOrWhiteSpace(fvsRel))
                    f.FvsJsonPath = Path.Combine(s.OutputDirectory, fvsRel.Replace('/', Path.DirectorySeparatorChar));
                if (fw.TryGetProperty("key_modules", out var keyMods) && keyMods.ValueKind == JsonValueKind.Array)
                {
                    foreach (var km in keyMods.EnumerateArray())
                    {
                        var n = GetString(km, "name");
                        if (!string.IsNullOrWhiteSpace(n) && !f.ModuleNames.Contains(n)) f.ModuleNames.Add(n);
                    }
                }
                if (fw.TryGetProperty("runtime", out var runtime))
                {
                    f.LaunchTarget = GetString(runtime, "launch_target_guess");
                    if (runtime.TryGetProperty("plans", out var plans) && plans.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var plan in plans.EnumerateArray())
                        {
                            var moduleName = GetString(plan, "module_name");
                            var moduleSha = GetString(plan, "module_sha256").ToUpperInvariant();
                            var launch = GetString(plan, "launch_target_guess");
                            var tableSection = "";
                            var tableRecords = 0;
                            var tableOff = "";
                            if (plan.TryGetProperty("table", out var table))
                            {
                                tableSection = GetString(table, "section");
                                tableRecords = (int)GetLong(table, "record_count");
                                tableOff = GetString(table, "file_offset");
                            }
                            if (!plan.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array) continue;
                            foreach (var c in candidates.EnumerateArray())
                            {
                                var status = GetString(c, "status");
                                var configSha = GetString(c, "config_sha256").ToUpperInvariant();
                                int occurrences = (int)GetLong(c, "pattern_occurrences_in_module");
                                bool buildable = !string.IsNullOrWhiteSpace(configSha) && occurrences == 1 && !string.IsNullOrWhiteSpace(launch);
                                var info = new CandidateInfo
                                {
                                    FirmwareId = f.Id, FirmwareSha256 = f.Sha256, Family = f.Family,
                                    ModuleName = moduleName, ModuleSha256 = moduleSha,
                                    ModuleSize = (int)GetLong(plan, "module_size"),
                                    LaunchTarget = launch, Guid = GetString(c, "guid"), Status = status,
                                    PatternHex = GetString(c, "pattern_hex").ToUpperInvariant(),
                                    ReplacementHex = GetString(c, "replacement_hex").ToUpperInvariant(),
                                    ConfigSha256 = configSha, ConfidenceReason = GetString(c, "confidence_reason"),
                                    Verified = status == "verified_recipe" && buildable, Buildable = buildable,
                                    PatternOccurrences = occurrences, FileOffset = GetString(c, "file_offset"),
                                    Rva = GetString(c, "rva"), TableSection = tableSection,
                                    TableRecords = tableRecords, TableFileOffset = tableOff
                                };
                                var outputDir = GetString(c, "output_dir");
                                if (!string.IsNullOrWhiteSpace(outputDir))
                                {
                                    info.VerifiedDirectory = Path.Combine(s.OutputDirectory, outputDir.Replace('/', Path.DirectorySeparatorChar));
                                    var verifiedCfg = Path.Combine(info.VerifiedDirectory, "SREP_Config.cfg");
                                    if (File.Exists(verifiedCfg)) { info.ConfigPath = verifiedCfg; info.IsDraft = false; }
                                }
                                if (string.IsNullOrWhiteSpace(info.ConfigPath))
                                {
                                    var draft = GetString(c, "draft_file");
                                    if (!string.IsNullOrWhiteSpace(draft))
                                    {
                                        info.ConfigPath = Path.Combine(s.OutputDirectory, draft.Replace('/', Path.DirectorySeparatorChar));
                                        info.IsDraft = !info.Verified;
                                    }
                                }
                                var warning = GetString(c, "warning_file");
                                if (!string.IsNullOrWhiteSpace(warning))
                                    info.WarningPath = Path.Combine(s.OutputDirectory, warning.Replace('/', Path.DirectorySeparatorChar));
                                if (!string.IsNullOrWhiteSpace(info.ConfigPath) && File.Exists(info.ConfigPath))
                                {
                                    var len = new FileInfo(info.ConfigPath).Length;
                                    if (len <= 1024 * 1024) info.ConfigText = File.ReadAllText(info.ConfigPath).Replace("\r\n", "\n");
                                }
                                s.Candidates.Add(info);
                            }
                        }
                    }
                }
                s.Firmwares.Add(f);
            }
        }

        if (Directory.Exists(s.OutputDirectory))
        {
            foreach (var file in Directory.EnumerateFiles(s.OutputDirectory, "*", SearchOption.AllDirectories)
                         .OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
            {
                var rel = Path.GetRelativePath(s.OutputDirectory, file).Replace('\\', '/');
                if (rel.StartsWith("extracted/", StringComparison.OrdinalIgnoreCase) ||
                    rel.StartsWith("pe_resources/", StringComparison.OrdinalIgnoreCase)) continue;
                var category = rel.StartsWith("runtime_drafts/", StringComparison.OrdinalIgnoreCase) ? "未验证草稿"
                    : rel.StartsWith("runtime_verified/", StringComparison.OrdinalIgnoreCase) ? "已验证配方产物"
                    : rel.StartsWith("firmware/", StringComparison.OrdinalIgnoreCase) ? "固件分析" : "分析报告";
                var name = Path.GetFileName(file);
                var label = name.ToLowerInvariant() switch
                {
                    "report.json" => "结构化分析报告",
                    "report.md" => "可读分析报告",
                    "recipe.json" => "已验证配方清单",
                    "srep_config.cfg" => "SREP 配置（实际生成）",
                    "draft_warning.txt" => "未验证草稿警告",
                    "bootx64.efi" => "SREP 引导器（已验证配方附带）",
                    _ when name.EndsWith(".draft", StringComparison.OrdinalIgnoreCase) => "未验证 SREP 配置草稿",
                    _ when name.EndsWith("_modules.tsv", StringComparison.OrdinalIgnoreCase) => "固件模块清单（名称/偏移/哈希）",
                    _ when name.EndsWith("_fvs.json", StringComparison.OrdinalIgnoreCase) => "固件卷结构树",
                    _ => name
                };
                var fi = new FileInfo(file);
                s.Artifacts.Add(new ArtifactInfo
                {
                    FullPath = Path.GetFullPath(file), RelativePath = rel, Label = label, Category = category,
                    Size = fi.Length, Sha256 = EngineService.ComputeSha256(file)
                });
            }
        }
        return s;
    }

    private static string GetString(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var p)) return "";
        return p.ValueKind switch
        {
            JsonValueKind.String => p.GetString() ?? "",
            JsonValueKind.Number => p.GetRawText(),
            _ => ""
        };
    }

    private static long GetLong(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var p)) return 0;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var n)) return n;
        return 0;
    }

    private static double GetDouble(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var p)) return 0;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out var n)) return n;
        return 0;
    }

    private static void ReadStrings(JsonElement parent, string name, List<string> target)
    {
        if (!parent.TryGetProperty(name, out var arr) || arr.ValueKind != JsonValueKind.Array) return;
        foreach (var item in arr.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text) target.Add(text);
    }
}
