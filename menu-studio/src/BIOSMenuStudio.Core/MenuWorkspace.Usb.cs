using System.Globalization;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BIOSMenuStudio.Core;

public sealed partial class MenuWorkspaceService
{
    /// <summary>True only for an elevated Windows token. The release EXE also requests UAC elevation in its manifest.</summary>
    public static bool IsProcessElevated()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    public static string NormalizeUsbDriveLetter(string? value)
    {
        string s = (value ?? "").Trim().ToUpperInvariant();
        if (s.Length == 1 && s[0] is >= 'A' and <= 'Z') s += ":";
        if (s.Length != 2 || s[1] != ':' || s[0] is < 'A' or > 'Z') throw new MenuEngineException("U盘盘符无效，应类似 E:。");
        return s;
    }

    /// <summary>Enumerate only drives Windows reports as removable (GetDriveType == DRIVE_REMOVABLE).</summary>
    public async Task<List<UsbDriveInfo>> ListUsbDrivesAsync(CancellationToken ct = default)
    {
        var r = await Engine.RunKitAsync(new[] { "list-drives", "--json" }, ct);
        if (r.ExitCode != 0) throw new MenuEngineException("HWBootMaker 无法枚举可移动磁盘：" + ShortEngineDetail(r));
        try
        {
            using var doc = JsonDocument.Parse(r.StdOut);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new JsonException("not an array");
            var list = new List<UsbDriveInfo>();
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                string S(string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
                long L(string n) => e.TryGetProperty(n, out var v) && v.TryGetInt64(out var x) ? x : 0;
                double D(string n) => e.TryGetProperty(n, out var v) && v.TryGetDouble(out var x) ? x : 0;
                var d = new UsbDriveInfo
                {
                    Letter = NormalizeUsbDriveLetter(S("letter")), Root = S("root"), Label = S("label"), FileSystem = S("filesystem"),
                    DriveType = e.TryGetProperty("drive_type", out var dt) && dt.TryGetInt32(out var ix) ? ix : 0,
                    SerialHex = S("serial_hex"), TotalBytes = L("total_bytes"), FreeBytes = L("free_bytes"),
                    Removable = e.TryGetProperty("removable", out var rem) && rem.ValueKind == JsonValueKind.True,
                    TotalGib = D("total_gib"), FreeGib = D("free_gib")
                };
                if (d.Removable) list.Add(d);
            }
            return list.OrderBy(d => d.Letter, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (JsonException ex) { throw new MenuEngineException("无法解析 HWBootMaker 的可移动盘列表：" + ex.Message); }
    }

    /// <summary>Pure argument builder shared with unit tests. Paths/letters are passed via ArgumentList, never a shell string.</summary>
    public static List<string> BuildUsbWriteArguments(SourceRecord record, KitCandidateInfo candidate, string profile, string drive, bool format, string eraseConfirm, bool replaceManaged)
    {
        string letter = NormalizeUsbDriveLetter(drive);
        if (profile is not ("full" or "srep")) throw new MenuEngineException("未知的工具U盘模式。");
        if (!candidate.Buildable) throw new MenuEngineException("此候选不能生成工具U盘。");
        if (format && NormalizeUsbDriveLetter(eraseConfirm) != letter) throw new MenuEngineException($"格式化确认必须与目标盘符一致（{letter}）；未执行任何操作。");
        if (format && replaceManaged) { /* --format starts from an empty FAT32 volume; no managed replacement flag is needed. */ }
        var args = new List<string>
        {
            "build", "--input", Path.GetFullPath(record.SnapshotPath), "--profile", profile,
            "--candidate", candidate.Guid, "--drive", letter, "--work-dir", Path.Combine(Path.GetFullPath(record.RecordDirectory), "kitwork")
        };
        if (!candidate.Verified) args.Add("--allow-unverified");
        if (format) { args.Add("--format"); args.Add("--erase-yes"); args.Add(letter); }
        else if (replaceManaged) args.Add("--replace-managed");
        return args;
    }

    /// <summary>
    /// One-click tool USB: the frozen HWBootMaker engine stages the selected candidate/profile,
    /// validates a removable drive, optionally formats FAT32, writes files and verifies readback.
    /// Destructive format requires an exact drive-letter confirmation in addition to elevation.
    /// </summary>
    public async Task<UsbWriteResult> WriteKitToUsbAsync(SourceRecord record, KitCandidateInfo candidate, string profile, string drive,
        bool format, string eraseConfirm, bool replaceManaged, bool allowUnverified, CancellationToken ct = default)
    {
        if (record.IsVirtual || !record.IsReady || !File.Exists(record.SnapshotPath)) throw new MenuEngineException("请选择已解析完成的真实固件，再制作工具U盘。");
        if (!candidate.Buildable) throw new MenuEngineException("此候选不能生成工具U盘。");
        if (!candidate.Verified && !allowUnverified) throw new MenuEngineException("未验证候选必须输入 UNDERSTAND 明确确认后，才能写入草稿工具U盘。");
        string letter = NormalizeUsbDriveLetter(drive);
        string system = NormalizeUsbDriveLetter(Environment.GetEnvironmentVariable("SystemDrive") ?? "C:");
        if (letter == system) throw new MenuEngineException("拒绝写入系统盘 " + system + "。");
        if (!IsProcessElevated()) throw new MenuEngineException("制作工具U盘需要管理员权限。请关闭本程序，重新运行 BIOSMenuStudio.exe，并在 Windows UAC 提示中选择“是”。");

        var drives = await ListUsbDrivesAsync(ct);
        var target = drives.FirstOrDefault(d => d.Letter.Equals(letter, StringComparison.OrdinalIgnoreCase))
            ?? throw new MenuEngineException($"目标 {letter} 当前不在可移动U盘列表中。请确认U盘已插入且已格式化为可读卷，然后刷新。");
        if (!target.Removable) throw new MenuEngineException($"HWBootMaker 拒绝写入 {letter}：Windows 未将该盘报告为可移动U盘。");
        if (format)
        {
            if (NormalizeUsbDriveLetter(eraseConfirm) != letter) throw new MenuEngineException($"格式化会清空 {letter} 全部数据；确认盘符不一致，未执行任何操作。");
            if (target.TotalGib > 32.0) throw new MenuEngineException($"{letter} 容量 {target.TotalGib:F2} GiB；Windows Format-Volume 无法可靠创建超过32GiB的FAT32，请使用≤32GB U盘。未执行格式化。");
        }
        else if (!target.IsFat32) throw new MenuEngineException($"{letter} 当前文件系统是 {target.FileSystem}，不是 FAT32。请先备份数据，再勾选“格式化为 FAT32（清空U盘）”；或使用其他工具预格式化为FAT32。未写入任何文件。");

        var args = BuildUsbWriteArguments(record, candidate, profile, letter, format, eraseConfirm, replaceManaged);
        var result = await Engine.RunKitAsync(args, ct);
        if (result.ExitCode != 0) throw new MenuEngineException("工具U盘制作失败：" + ShortEngineDetail(result));
        string text = result.StdOut;
        if (!text.Contains("USB KIT READY", StringComparison.OrdinalIgnoreCase))
            throw new MenuEngineException("HWBootMaker 未报告 USB KIT READY；写入结果未确认，请检查U盘并重试。");
        int written = 0;
        var wm = Regex.Match(text, @"files written \+ readback-verified:\s*(\d+)", RegexOptions.IgnoreCase);
        if (wm.Success) int.TryParse(wm.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out written);
        if (written <= 0) throw new MenuEngineException("HWBootMaker 报告完成，但未找到写入并回读验证的文件数；未确认U盘可用。");
        string label = target.Label;
        var tm = Regex.Match(text, @"target:\s*(?<letter>[A-Za-z]:)\s+(?<fs>\S+)\s+label=(?<label>.+)$", RegexOptions.Multiline);
        if (tm.Success) label = tm.Groups["label"].Value.Trim().Trim('\'', '"');
        return new UsbWriteResult
        {
            DriveLetter = letter, Label = label, FileSystem = target.FileSystem, Profile = profile, CandidateGuid = candidate.Guid,
            FilesWritten = written, Formatted = format, ReplacedManaged = !format && replaceManaged, Verified = candidate.Verified,
            Summary = $"USB KIT READY · {profile.ToUpperInvariant()} · {letter} {label} · {written} 个文件已写入并回读校验",
            ToolOutputTail = text.Length > 3000 ? text[^3000..] : text
        };
    }

    private static string ShortEngineDetail(BackendRunResult r)
    {
        string detail = string.IsNullOrWhiteSpace(r.StdErr) ? r.StdOut : r.StdErr;
        detail = detail.Trim();
        if (detail.Length > 1600) detail = detail[^1600..];
        return detail.Length == 0 ? $"退出码 {r.ExitCode}" : detail;
    }
}
