using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HWBootMaker.Core;

/// <summary>Locates the frozen, hardware-tested HWBootMaker command-line engine.</summary>
public static class EngineLocator
{
    public static string FindEngine()
    {
        var env = Environment.GetEnvironmentVariable("HWBM_ENGINE");
        if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return Path.GetFullPath(env);

        var searches = new List<string>();
        void AddBase(string dir)
        {
            searches.Add(Path.Combine(dir, "engine", "HWBootMaker.exe"));
            searches.Add(Path.Combine(dir, "HWBootMaker.exe"));
            searches.Add(Path.Combine(dir, "dist", "HWBootMaker.exe"));
            searches.Add(Path.Combine(dir, "HWBootMaker", "dist", "HWBootMaker.exe"));
        }
        AddBase(AppContext.BaseDirectory);
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 16 && current is not null; i++, current = current.Parent) AddBase(current.FullName);
        AddBase(Environment.CurrentDirectory);
        foreach (var candidate in searches.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (File.Exists(candidate)) return Path.GetFullPath(candidate);
        }
        throw new EngineException("找不到 HWBootMaker.exe 分析引擎。请确认发布包的 engine\\HWBootMaker.exe 存在，或设置 HWBM_ENGINE。");
    }
}

public sealed class EngineService
{
    private readonly string _runtimeTempDir;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    public string EnginePath { get; }

    public EngineService(string enginePath, string runtimeTempDir)
    {
        EnginePath = Path.GetFullPath(enginePath);
        _runtimeTempDir = Path.GetFullPath(runtimeTempDir);
        if (!File.Exists(EnginePath)) throw new EngineException($"HWBootMaker 引擎不存在：{EnginePath}");
        Directory.CreateDirectory(_runtimeTempDir);
    }

    public async Task<EngineRunResult> RunAsync(IReadOnlyList<string> args, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_runtimeTempDir);
        var psi = new ProcessStartInfo(EnginePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(EnginePath)!
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["TEMP"] = _runtimeTempDir;
        psi.Environment["TMP"] = _runtimeTempDir;
        psi.Environment["PYTHONIOENCODING"] = "utf-8";
        psi.Environment["PYTHONUTF8"] = "1";

        using var process = new Process { StartInfo = psi };
        try
        {
            if (!process.Start()) throw new EngineException("无法启动 HWBootMaker 引擎进程。");
        }
        catch (Exception ex) when (ex is not EngineException)
        {
            throw new EngineException($"无法启动 HWBootMaker 引擎：{ex.Message}");
        }
        process.StandardInput.Close();
        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();
        using var registration = ct.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        });
        try
        {
            await process.WaitForExitAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        var stdout = await stdoutTask.ConfigureAwait(false);
        var stderr = await stderrTask.ConfigureAwait(false);
        return new EngineRunResult { ExitCode = process.ExitCode, StdOut = stdout, StdErr = stderr };
    }

    public async Task<AnalysisSummary> AnalyzeAsync(SourceRecord record, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(record.SnapshotPath) || !File.Exists(record.SnapshotPath))
            throw new EngineException($"源文件快照不存在：{record.SnapshotPath}");
        Directory.CreateDirectory(record.AnalysisWorkDir);
        var result = await RunAsync(new[]
        {
            "analyze", record.SnapshotPath, "--json", "--work-dir", record.AnalysisWorkDir
        }, ct).ConfigureAwait(false);
        if (result.ExitCode != 0) throw new EngineException(FormatEngineError(result));
        string? reportPath = null;
        try
        {
            var idx = result.StdOut.IndexOf('{');
            if (idx >= 0)
            {
                var payload = JsonNode.Parse(result.StdOut[idx..])!;
                var markdown = payload["report"]?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(markdown))
                    reportPath = Path.Combine(Path.GetDirectoryName(markdown)!, "report.json");
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            // Fall through to the deterministic hash-derived output directory.
        }
        reportPath ??= Path.Combine(record.AnalysisWorkDir, record.Sha256[..Math.Min(12, record.Sha256.Length)].ToLowerInvariant(), "report.json");
        if (!File.Exists(reportPath)) throw new EngineException("引擎报告没有生成：未找到 report.json。");
        var summary = ReportParser.Parse(reportPath, record);
        summary.EngineStdout = result.StdOut;
        summary.EngineStderr = result.StdErr;
        return summary;
    }

    public async Task<BuildOutputInfo> BuildStageAsync(SourceRecord record, CandidateInfo candidate, string profile,
        bool allowUnverified, string stageDirectory, CancellationToken ct = default)
    {
        if (record.IsVirtual) throw new EngineException("虚拟 BIOS 仅用于解析演示，禁止生成启动套件。");
        if (!candidate.Buildable) throw new EngineException("该候选没有唯一模式或启动目标，不能生成套件。");
        if (!candidate.Verified && !allowUnverified) throw new EngineException("未验证候选必须先显式确认风险。");
        if (profile is not ("srep" or "full")) throw new EngineException("未知输出模式。");
        if (Directory.Exists(stageDirectory) && Directory.EnumerateFileSystemEntries(stageDirectory).Any())
            throw new EngineException($"暂存目录已存在且非空：{stageDirectory}");
        Directory.CreateDirectory(record.AnalysisWorkDir);
        var args = new List<string>
        {
            "build", "--input", record.SnapshotPath, "--profile", profile,
            "--candidate", candidate.Guid, "--stage", stageDirectory,
            "--work-dir", record.AnalysisWorkDir
        };
        if (!candidate.Verified) args.Add("--allow-unverified");
        var result = await RunAsync(args, ct).ConfigureAwait(false);
        if (result.ExitCode != 0) throw new EngineException(FormatEngineError(result));
        var manifestPath = Path.Combine(stageDirectory, "HWBOOT_KIT.json");
        if (!File.Exists(manifestPath)) throw new EngineException("引擎返回成功，但暂存目录缺少 HWBOOT_KIT.json。");
        using var doc = JsonDocument.Parse(await File.ReadAllBytesAsync(manifestPath, ct).ConfigureAwait(false));
        var root = doc.RootElement;
        var now = DateTimeOffset.UtcNow;
        var info = new BuildOutputInfo
        {
            Id = $"kit-{now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}",
            CreatedUtc = now.ToString("O"),
            Profile = profile,
            CandidateGuid = candidate.Guid,
            Verified = root.TryGetProperty("verified", out var verified) && verified.GetBoolean(),
            Status = root.GetProperty("candidate").GetProperty("status").GetString() ?? candidate.Status,
            StageDirectory = Path.GetFullPath(stageDirectory),
            ManifestPath = manifestPath,
            SourceRecordId = record.Id,
            EngineLog = result.StdOut.Trim()
        };
        var configPath = Path.Combine(stageDirectory, "SREP_Config.cfg");
        if (File.Exists(configPath)) info.ConfigPath = configPath;
        if (root.TryGetProperty("files", out var files))
        {
            foreach (var f in files.EnumerateArray())
            {
                var rel = f.GetProperty("path").GetString() ?? "";
                var full = Path.Combine(stageDirectory, rel.Replace('/', Path.DirectorySeparatorChar));
                var size = f.GetProperty("size").GetInt64();
                var expected = f.GetProperty("sha256").GetString() ?? "";
                if (!File.Exists(full)) throw new EngineException($"暂存套件缺少声明文件：{rel}");
                var actual = ComputeSha256(full);
                if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase) || new FileInfo(full).Length != size)
                    throw new EngineException($"暂存套件回读校验失败：{rel}");
                info.Files.Add(new BuildFileInfo { Path = rel, Size = size, Sha256 = actual });
            }
        }
        info.Files.Add(new BuildFileInfo
        {
            Path = "HWBOOT_KIT.json", Size = new FileInfo(manifestPath).Length, Sha256 = ComputeSha256(manifestPath)
        });
        return info;
    }

    public async Task<List<DriveInfo>> ListDrivesAsync(CancellationToken ct = default)
    {
        var result = await RunAsync(new[] { "list-drives", "--json" }, ct).ConfigureAwait(false);
        if (result.ExitCode != 0) throw new EngineException(FormatEngineError(result));
        return JsonSerializer.Deserialize<List<DriveInfo>>(result.StdOut, JsonOpts) ?? new();
    }

    public static string ComputeSha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 128, FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string FormatEngineError(EngineRunResult result)
    {
        var detail = result.StdErr.Trim();
        if (string.IsNullOrEmpty(detail)) detail = result.StdOut.Trim();
        if (detail.Length > 1600) detail = detail[^1600..];
        return $"HWBootMaker 引擎退出码 {result.ExitCode}：{detail}";
    }
}
