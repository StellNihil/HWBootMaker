using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BIOSMenuStudio.Core;

internal sealed class BiosStateDecodeResult
{
    public BiosSnapshotData Snapshot { get; set; } = new();
    public string Status { get; set; } = "";
    public string SourceKind { get; set; } = "";
    public string SourceName { get; set; } = "";
    public string Mode { get; set; } = "";
    public string ReaderVersion { get; set; } = "";
    public string ReaderSummary { get; set; } = "";
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Local, read-only analysis of logs written by the original unlock/status tools.
/// No firmware/hardware operation is performed here: we only parse archived files.
/// </summary>
public static class UnlockLogAnalyzer
{
    private const int PakHeaderSize = 64;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private static readonly Regex CaptureNameRx = new(@"^(?<date>\d{8})-(?<time>\d{6})", RegexOptions.Compiled);
    private static readonly Regex FirmwareRevisionRx = new(@"firmware_revision\s*=\s*(0x[0-9A-Fa-f]+|[0-9A-Fa-f]{4,16})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex VersionInNameRx = new(@"(?<!\d)(\d{1,2}\.\d{1,2})(?!\d)", RegexOptions.Compiled);
    private static readonly Lazy<Dictionary<string, List<StateFieldMapEntry>>> FieldMap = new(LoadFieldMap, LazyThreadSafetyMode.ExecutionAndPublication);

    public static string VersionFromRecord(SourceRecord record)
    {
        foreach (var text in new[] { record.DisplayName, Path.GetFileName(record.OriginalPath), record.SnapshotPath })
            { string v = VersionFromText(text); if (v.Length > 0) return v; }
        return "";
    }

    public static string VersionFromText(string? text)
    {
        var m = VersionInNameRx.Match(text ?? "");
        return m.Success ? m.Groups[1].Value : "";
    }

    public static string FirmwareVersionFromRevision(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        try
        {
            string h = raw.Trim();
            if (h.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) h = h[2..];
            ulong value = ulong.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            // Intel firmware_revision as reported by BIOSStateReader: 0x00010015 on the validated 1.15 firmware.
            // Major is the next byte above the minor field; minor is BCD when both nibbles are decimal.
            ulong major = (value >> 16) & 0xFF;
            ulong minorByte = value & 0xFF;
            int hi = (int)((minorByte >> 4) & 0xF), lo = (int)(minorByte & 0xF);
            string minor = hi <= 9 && lo <= 9 ? $"{hi}{lo}" : minorByte.ToString(CultureInfo.InvariantCulture);
            return major == 0 ? "" : $"{major}.{minor}";
        }
        catch { return ""; }
    }

    // ------------------------------------------------------------------------------------------------
    // Evidence discovery
    // ------------------------------------------------------------------------------------------------

    internal static List<UnlockSessionEvidence> DiscoverSessions(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) throw new ArgumentException("未提供日志文件夹。");
        string root = Path.GetFullPath(folder);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("日志文件夹不存在：" + root);
        var result = new List<UnlockSessionEvidence>();
        ScanForSessions(root, 0, result);
        if (result.Count == 0)
            throw new InvalidDataException("这个文件夹中没有找到解锁工具日志。请选择包含 SREP.log、TOOLDIAG.TXT、TOOLAUTO.TXT、BIOSSTATE.PAK 或 BIOSSTATE 变量目录的文件夹。");
        return result.OrderBy(e => e.CapturedAt).ThenBy(e => e.DirectoryPath, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Non-throwing discovery used by read-only removable-drive probing.</summary>
    internal static bool TryDiscoverSessions(string folder, out List<UnlockSessionEvidence> sessions, out string error)
    {
        sessions = new List<UnlockSessionEvidence>();
        error = "";
        try
        {
            if (string.IsNullOrWhiteSpace(folder)) { error = "未提供文件夹"; return false; }
            string root = Path.GetFullPath(folder);
            if (!Directory.Exists(root)) { error = "文件夹不存在"; return false; }
            ScanForSessions(root, 0, sessions);
            if (sessions.Count == 0) { error = "未找到解锁/状态采集证据"; return false; }
            sessions = sessions.OrderBy(e => e.CapturedAt).ThenBy(e => e.DirectoryPath, StringComparer.OrdinalIgnoreCase).ToList();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException)
        {
            error = ex.Message; sessions.Clear(); return false;
        }
    }

    private static void ScanForSessions(string dir, int depth, List<UnlockSessionEvidence> found)
    {
        if (TryBuildSession(dir, out var session))
        {
            found.Add(session);
            return;
        }
        if (depth >= 4) return;
        foreach (var child in Directory.EnumerateDirectories(dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            string name = Path.GetFileName(child);
            if (name.StartsWith('.') || name.Equals("decoded", StringComparison.OrdinalIgnoreCase) || name.StartsWith("decoded_", StringComparison.OrdinalIgnoreCase)
                || name.Equals("BIOSSTATE", StringComparison.OrdinalIgnoreCase) || name is "bin" or "obj" or "__pycache__") continue;
            try
            {
                if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) continue;
                ScanForSessions(child, depth + 1, found);
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
    }

    private static bool TryBuildSession(string dir, out UnlockSessionEvidence session)
    {
        session = new UnlockSessionEvidence();
        var sessionLocal = session;
        List<string> direct;
        try { direct = Directory.EnumerateFiles(dir).ToList(); }
        catch { return false; }
        string? srep = direct.FirstOrDefault(f => Path.GetFileName(f).Equals("SREP.log", StringComparison.OrdinalIgnoreCase));
        var launcher = direct.Where(f => IsLauncherLogName(Path.GetFileName(f))).OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        string? pak = direct.FirstOrDefault(f => Path.GetFileName(f).Equals("BIOSSTATE.PAK", StringComparison.OrdinalIgnoreCase));
        string? kit = direct.FirstOrDefault(f => Path.GetFileName(f).Equals("HWBOOT_KIT.json", StringComparison.OrdinalIgnoreCase));
        string subState = Path.Combine(dir, "BIOSSTATE");
        string? raw = File.Exists(Path.Combine(subState, "MANIFEST.TSV")) ? subState
            : File.Exists(Path.Combine(dir, "MANIFEST.TSV")) && direct.Any(f => Path.GetFileName(f).Equals("READER.TXT", StringComparison.OrdinalIgnoreCase)) ? dir : null;
        if (srep is null && launcher.Count == 0 && pak is null && raw is null) return false;

        session.DirectoryPath = Path.GetFullPath(dir);
        session.DirectoryName = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)));
        session.SrepLogPath = srep;
        session.LauncherLogPaths = launcher;
        session.PakPath = pak;
        session.RawStateDir = pak is null ? raw : null; // PAK is canonical when both an archive and extracted copies exist.
        session.KitPath = kit;

        void AddFile(string full, string rel)
        {
            if (sessionLocal.Files.Any(f => string.Equals(f.FullPath, full, StringComparison.OrdinalIgnoreCase))) return;
            sessionLocal.Files.Add((Path.GetFullPath(full), rel.Replace('\\', '/')));
        }
        if (srep is not null) AddFile(srep, Path.GetFileName(srep));
        foreach (var log in launcher) AddFile(log, Path.GetFileName(log));
        if (pak is not null) AddFile(pak, Path.GetFileName(pak));
        if (kit is not null) AddFile(kit, Path.GetFileName(kit));
        if (session.RawStateDir is not null)
        {
            bool nested = !string.Equals(Path.GetFullPath(session.RawStateDir), session.DirectoryPath, StringComparison.OrdinalIgnoreCase);
            foreach (var file in Directory.EnumerateFiles(session.RawStateDir).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                string n = Path.GetFileName(file);
                if (!n.Equals("READER.TXT", StringComparison.OrdinalIgnoreCase) && !n.Equals("MANIFEST.TSV", StringComparison.OrdinalIgnoreCase)
                    && !n.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)) continue;
                AddFile(file, nested ? "BIOSSTATE/" + n : n);
            }
        }

        session.CapturedAt = InferCaptureTime(dir, session.Files.Select(f => f.FullPath));
        session.CaptureLabel = session.CapturedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        session.FirmwareRevisionRaw = ReadFirmwareRevision(session);
        session.FirmwareVersion = FirmwareVersionFromRevision(session.FirmwareRevisionRaw);
        session.Fingerprint = ComputeFingerprint(session.Files);
        return true;
    }

    private static bool IsLauncherLogName(string name)
    {
        if (name.Equals("TOOLAUTO.TXT", StringComparison.OrdinalIgnoreCase)) return true;
        return name.StartsWith("TOOLDIAG", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase);
    }

    private static DateTimeOffset InferCaptureTime(string dir, IEnumerable<string> files)
    {
        foreach (var candidate in new[] { Path.GetFileName(Path.TrimEndingDirectorySeparator(dir)), Path.GetFileName(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(dir)) ?? "") })
        {
            var m = CaptureNameRx.Match(candidate ?? "");
            if (!m.Success) continue;
            if (DateTime.TryParseExact(m.Groups["date"].Value + m.Groups["time"].Value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var local))
                return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }
        DateTime latest = files.Select(f => new FileInfo(f).LastWriteTimeUtc).DefaultIfEmpty(DateTime.UtcNow).Max();
        return new DateTimeOffset(DateTime.SpecifyKind(latest, DateTimeKind.Utc));
    }

    private static string ReadFirmwareRevision(UnlockSessionEvidence session)
    {
        string reader = "";
        try
        {
            if (session.PakPath is not null)
            {
                var pak = ParsePak(session.PakPath);
                if (pak.Files.TryGetValue("READER.TXT", out var bytes)) reader = Encoding.UTF8.GetString(bytes);
            }
            else if (session.RawStateDir is not null)
            {
                string p = Path.Combine(session.RawStateDir, "READER.TXT");
                if (File.Exists(p)) reader = File.ReadAllText(p);
            }
        }
        catch { }
        return ExtractFirmwareRevision(reader);
    }

    internal static string ExtractFirmwareRevision(string readerText)
    {
        var m = FirmwareRevisionRx.Match(readerText ?? "");
        return m.Success ? m.Groups[1].Value : "";
    }

    internal static string ExtractReaderVersion(string readerText)
    {
        var m = Regex.Match(readerText ?? "", @"(BIOSStateReader\s+v[^\s]+)", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : "";
    }

    private static string ComputeFingerprint(List<(string FullPath, string RelativePath)> files)
    {
        var sb = new StringBuilder();
        foreach (var f in files.OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase))
            sb.Append(f.RelativePath.Replace('\\', '/')).Append('|').Append(new FileInfo(f.FullPath).Length).Append('|').Append(Sha256File(f.FullPath)).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()))).ToLowerInvariant();
    }

    // ------------------------------------------------------------------------------------------------
    // SREP runtime patch + launcher flow
    // ------------------------------------------------------------------------------------------------

    public static void ApplySrepLog(UnlockHistoryEvent ev, string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return;
        ev.HasSrepLog = true;
        string[] lines;
        try { lines = File.ReadAllLines(path); } catch (Exception ex) { ev.Warnings.Add("SREP.log 读取失败：" + ex.Message); return; }
        var first = lines.FirstOrDefault(l => l.Contains("Welcome to SREP", StringComparison.OrdinalIgnoreCase)) ?? "";
        var vm = Regex.Match(first, @"SREP.*?\)\s+([^\s]+)", RegexOptions.IgnoreCase);
        if (vm.Success) ev.SrepVersion = vm.Groups[1].Value;
        int patched = 0;
        string? image = null;
        foreach (string raw in lines)
        {
            string line = raw.Trim().Trim('\0');
            if (line.StartsWith("Current Parsing ", StringComparison.OrdinalIgnoreCase))
            {
                string rest = line["Current Parsing ".Length..].Trim();
                if (!rest.StartsWith("Op ", StringComparison.OrdinalIgnoreCase) && !rest.StartsWith("Pattern", StringComparison.OrdinalIgnoreCase)
                    && !Regex.IsMatch(rest, @"^[0-9A-Fa-f]{16,}$"))
                    image = rest;
            }
            if (line.Equals("Patched", StringComparison.OrdinalIgnoreCase)) patched++;
            var fm = Regex.Match(line, @"^Found at\s+([0-9A-Fa-f]+)$");
            if (fm.Success)
            {
                string offset = fm.Groups[1].Value.ToUpperInvariant();
                ev.RuntimePatches.Add($"{image ?? "运行时映像"} @ 0x{offset}");
            }
        }
        ev.RuntimePatches = ev.RuntimePatches.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (patched > 0)
        {
            ev.RuntimeUnlockApplied = true;
            var offsets = ev.RuntimePatches.Select(p => p[(p.LastIndexOf("@ ", StringComparison.Ordinal) + 2)..]).Distinct().ToList();
            string offText = offsets.Count > 0 ? " @ " + string.Join("、", offsets) : "";
            ev.UnlockSummary = $"{(string.IsNullOrWhiteSpace(ev.SrepVersion) ? "SREP" : "SREP " + ev.SrepVersion)} 内存补丁已应用 · Patched ×{patched}{offText} · 仅当次启动有效";
        }
        else
        {
            ev.UnlockSummary = "发现 SREP.log，但未找到完成的 Patched 标记";
            ev.Warnings.Add("SREP 日志未见完成的补丁标记。");
        }
    }

    public static void ApplyLauncherLogs(UnlockHistoryEvent ev, IReadOnlyList<string> paths)
    {
        if (paths.Count == 0) return;
        var allLines = new List<string>();
        foreach (string path in paths.OrderBy(p => Path.GetFileName(p) is var n && n.Equals("TOOLDIAG.TXT", StringComparison.OrdinalIgnoreCase) ? 0 : 1))
        {
            try { allLines.AddRange(File.ReadAllLines(path)); }
            catch (Exception ex) { ev.Warnings.Add(Path.GetFileName(path) + " 读取失败：" + ex.Message); }
        }
        if (allLines.Count == 0) return;
        ev.HasLauncherLog = true;
        var vm = Regex.Match(allLines[0], @"BioToolLauncher\s+(v[^\s]+)", RegexOptions.IgnoreCase);
        if (vm.Success) ev.LauncherVersion = "BioToolLauncher " + vm.Groups[1].Value;
        bool arming = allLines.Any(l => l.Contains("[auto] arming automatic post-save capture", StringComparison.OrdinalIgnoreCase));
        bool armed = allLines.Any(l => l.Contains("One-shot BootNext successfully armed", StringComparison.OrdinalIgnoreCase));
        bool pending = allLines.Any(l => l.Contains("PENDING MARKER FOUND", StringComparison.OrdinalIgnoreCase));
        bool autoCollector = allLines.Any(l => l.Contains("launching read-only collector automatically", StringComparison.OrdinalIgnoreCase));
        bool manualFallback = allLines.Any(l => l.Contains("manual USB boot fallback", StringComparison.OrdinalIgnoreCase) || l.Contains("manual same-USB boot fallback", StringComparison.OrdinalIgnoreCase));
        bool collectorChild = allLines.Any(l => Regex.IsMatch(l, @"\[child\].*target=\\EFI\\BOOT\\(BIOSAUTO|BIOSSTATE)\.EFI", RegexOptions.IgnoreCase));
        bool srepChild = allLines.Any(l => Regex.IsMatch(l, @"\[child\].*target=\\EFI\\BOOT\\SREP\.EFI", RegexOptions.IgnoreCase));
        bool loadFailed = allLines.Any(l => l.Contains("LoadImage failed", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(l, @"(LoadImage|marker write|SetVariable|Verify)\s+status=0x(?!0+\b)[0-9A-Fa-f]+", RegexOptions.IgnoreCase)
            || Regex.IsMatch(l, @"^\[auto\].*\bfailed\b", RegexOptions.IgnoreCase));

        foreach (var line in allLines)
        {
            string t = line.Trim();
            if (t.Length == 0) continue;
            if (t.Contains("arming automatic post-save capture", StringComparison.OrdinalIgnoreCase)
                || t.Contains("One-shot BootNext successfully armed", StringComparison.OrdinalIgnoreCase)
                || t.Contains("PENDING MARKER FOUND", StringComparison.OrdinalIgnoreCase)
                || t.Contains("launching read-only collector automatically", StringComparison.OrdinalIgnoreCase)
                || t.Contains("BootNext not armed", StringComparison.OrdinalIgnoreCase)
                || t.StartsWith("[child]", StringComparison.OrdinalIgnoreCase)
                || Regex.IsMatch(t, @"^\[ok\].*LoadImage status=", RegexOptions.IgnoreCase))
                ev.LogHighlights.Add(t);
        }
        if (loadFailed)
        {
            ev.LaunchFlow = "failed";
            ev.LaunchSummary = "启动器日志包含失败状态：" + (allLines.FirstOrDefault(l => l.Contains("failed", StringComparison.OrdinalIgnoreCase))?.Trim() ?? "LoadImage/变量操作失败");
            ev.Warnings.Add("启动器日志存在失败步骤，解锁或自动采集链路未完整成功。");
        }
        else if ((autoCollector || pending) && collectorChild)
        {
            ev.LaunchFlow = "collector_launched";
            ev.LaunchSummary = "自动回采已触发 · 只读采集器 BIOSAUTO/BIOSSTATE.EFI 加载成功";
        }
        else if (autoCollector)
        {
            ev.LaunchFlow = "collector_requested";
            ev.LaunchSummary = "启动器请求启动只读采集器";
        }
        else if (armed)
        {
            ev.LaunchFlow = "armed_after_save";
            ev.LaunchSummary = "一次性 BootNext 已武装 · 等待 F10 保存后自动回采";
        }
        else if (manualFallback || allLines.Any(l => l.Contains("BootNext not armed", StringComparison.OrdinalIgnoreCase)))
        {
            ev.LaunchFlow = "manual_fallback";
            ev.LaunchSummary = "BootNext 未武装 · 采用手动同U盘启动回采";
        }
        else if (arming || srepChild)
        {
            ev.LaunchFlow = "diagnostic";
            ev.LaunchSummary = "已记录启动器诊断 · 未确认完整自动回采";
        }
        else
        {
            ev.LaunchFlow = "diagnostic";
            ev.LaunchSummary = "已记录启动器诊断";
        }
    }

    // ------------------------------------------------------------------------------------------------
    // BIOSSTATE.PAK container (format written by BIOSStateReader v3.x)
    // ------------------------------------------------------------------------------------------------

    internal static BiosStatePakData ParsePak(string path) => ParsePak(File.ReadAllBytes(path));

    internal static BiosStatePakData ParsePak(byte[] data)
    {
        if (data.Length < PakHeaderSize) throw new InvalidDataException("BIOSSTATE.PAK 长度不足。");
        if (!data.AsSpan(0, 8).SequenceEqual("BSTATE30"u8)) throw new InvalidDataException("BIOSSTATE.PAK 魔数不匹配。");
        uint U32(int off) => BitConverter.ToUInt32(data, off);
        uint version = U32(8), headerSize = U32(12), count = U32(16), tableSize = U32(20), payloadOff = U32(24),
             payloadSize = U32(28), payloadCrc = U32(32), totalSize = U32(36), flags = U32(40);
        if (version != 1 || headerSize != PakHeaderSize) throw new InvalidDataException($"不支持的 PAK 版本/头大小：v{version}/{headerSize}。");
        if (flags > 1) throw new InvalidDataException("不支持的 PAK flags。");
        if (totalSize != data.Length) throw new InvalidDataException($"PAK 总长度不符：声明 {totalSize}，实际 {data.Length}。");
        if (count < 1 || count > 32) throw new InvalidDataException("PAK 条目数无效。");
        if (payloadOff != PakHeaderSize + tableSize || payloadOff % 4 != 0 || payloadOff + payloadSize != totalSize || payloadSize == 0)
            throw new InvalidDataException("PAK 表/载荷边界无效。");
        uint actualPayloadCrc = Crc32(data.AsSpan((int)payloadOff, (int)payloadSize));
        if (actualPayloadCrc != payloadCrc) throw new InvalidDataException($"PAK 整体 CRC32 不匹配：存储 0x{payloadCrc:X8}，实际 0x{actualPayloadCrc:X8}。");

        var result = new BiosStatePakData { EntryCount = (int)count, PayloadCrc32 = payloadCrc, CrcVerified = true, Mode = flags == 1 ? "auto-cold-restart" : "manual-wait-shutdown" };
        int pos = PakHeaderSize;
        var ranges = new List<(int Off, int End, string Name)>();
        for (int i = 0; i < count; i++)
        {
            if (pos + 16 > payloadOff) throw new InvalidDataException("PAK 条目头越过条目表。");
            int nameLen = BitConverter.ToUInt16(data, pos);
            ushort eflags = BitConverter.ToUInt16(data, pos + 2);
            uint off = U32(pos + 4), size = U32(pos + 8), crc = U32(pos + 12);
            if (nameLen < 1 || nameLen >= 96 || eflags != 0 || pos + 16 + nameLen > payloadOff) throw new InvalidDataException("PAK 条目名称/标记无效。");
            string name;
            try { name = Encoding.ASCII.GetString(data, pos + 16, nameLen); } catch { throw new InvalidDataException("PAK 条目名称不是 ASCII。"); }
            if (!Regex.IsMatch(name, @"^[A-Za-z0-9][A-Za-z0-9_.-]*$") || result.Files.ContainsKey(name)) throw new InvalidDataException("PAK 条目名称非法或重复：" + name);
            if (size == 0 || off + size > payloadSize) throw new InvalidDataException("PAK 条目载荷越界：" + name);
            foreach (var r in ranges)
                if (!(off + size <= r.Off || r.End <= off)) throw new InvalidDataException("PAK 条目载荷重叠：" + name);
            ranges.Add(((int)off, (int)(off + size), name));
            byte[] blob = data.AsSpan((int)(payloadOff + off), (int)size).ToArray();
            if (Crc32(blob) != crc) throw new InvalidDataException($"PAK 条目 CRC32 不匹配：{name}。");
            result.Files[name] = blob;
            pos += 16 + nameLen;
        }
        for (int p = pos; p < payloadOff; p++) if (data[p] != 0) throw new InvalidDataException("PAK 条目表填充非零。");
        var ordered = ranges.OrderBy(r => r.Off).ToList();
        if (ordered[0].Off != 0 || ordered.Zip(ordered.Skip(1), (a, b) => a.End == b.Off).Any(ok => !ok) || ordered[^1].End != payloadSize)
            throw new InvalidDataException("PAK 载荷未从偏移0连续覆盖。");
        return result;
    }

    private static uint[]? _crcTable;
    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var table = _crcTable ??= BuildCrcTable();
        uint crc = 0xFFFFFFFF;
        foreach (byte b in data) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }
    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }
        return table;
    }

    // ------------------------------------------------------------------------------------------------
    // Snapshot decoding + mapping to the current firmware's menu catalog
    // ------------------------------------------------------------------------------------------------

    internal static BiosStateDecodeResult DecodeState(UnlockSessionEvidence ev, MenuCatalog catalog)
    {
        var res = new BiosStateDecodeResult { Snapshot = new BiosSnapshotData { CapturedAt = ev.CapturedAt.ToString("O"), FirmwareRevisionRaw = ev.FirmwareRevisionRaw } };
        try
        {
            string reader = "";
            List<BiosVariable> vars;
            if (ev.PakPath is not null)
            {
                var pak = ParsePak(ev.PakPath);
                res.SourceKind = "BIOSSTATE.PAK";
                res.SourceName = Path.GetFileName(ev.PakPath);
                res.Mode = pak.Mode;
                res.Status = $"PAK CRC32 通过 · {pak.EntryCount} 条载荷";
                if (pak.Files.TryGetValue("READER.TXT", out var rb)) reader = Encoding.UTF8.GetString(rb);
                vars = ParseManifest(pak.Files.TryGetValue("MANIFEST.TSV", out var mb) ? Encoding.UTF8.GetString(mb) : throw new InvalidDataException("PAK 中缺少 MANIFEST.TSV。"),
                    name => pak.Files.TryGetValue(name, out var b) ? b : null);
            }
            else if (ev.RawStateDir is not null)
            {
                res.SourceKind = "BIOSSTATE 原始变量目录";
                res.SourceName = "BIOSSTATE";
                res.Mode = "manual/raw-folder";
                res.Status = "原始变量已读取（目录格式无 PAK CRC）";
                string rp = Path.Combine(ev.RawStateDir, "READER.TXT");
                if (File.Exists(rp)) reader = File.ReadAllText(rp);
                string mp = Path.Combine(ev.RawStateDir, "MANIFEST.TSV");
                vars = ParseManifest(File.ReadAllText(mp), name => Path.Combine(ev.RawStateDir, name) is var fp && File.Exists(fp) ? File.ReadAllBytes(fp) : null);
            }
            else throw new InvalidDataException("未找到 BIOSSTATE.PAK 或 BIOSSTATE 原始变量目录。");
            if (vars.Count == 0) throw new InvalidDataException("MANIFEST.TSV 没有变量记录。");
            res.ReaderVersion = ExtractReaderVersion(reader);
            res.ReaderSummary = reader.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim() ?? "";
            ev.FirmwareRevisionRaw = string.IsNullOrWhiteSpace(ev.FirmwareRevisionRaw) ? ExtractFirmwareRevision(reader) : ev.FirmwareRevisionRaw;
            if (string.IsNullOrWhiteSpace(ev.FirmwareVersion)) ev.FirmwareVersion = FirmwareVersionFromRevision(ev.FirmwareRevisionRaw);
            res.Snapshot.FirmwareRevisionRaw = ev.FirmwareRevisionRaw;
            res.Snapshot.SourceKind = res.SourceKind;
            res.Snapshot.SourceName = res.SourceName;
            res.Snapshot.Variables = vars;
            var available = vars.Where(v => IsSuccessStatus(v.Status)).Where(v => v.Data.Length > 0).ToList();
            res.Snapshot.Fields = DecodeFields(catalog, available);
            if (res.Snapshot.Fields.Count == 0) res.Warnings.Add("状态快照已读取，但未能把变量字段映射到当前菜单目录。");
            if (res.Snapshot.Fields.Count(f => f.FromFieldMap) == 0) res.Warnings.Add("当前固件目录未命中已知性能字段映射；仅使用目录自身的通用解码。");
            return res;
        }
        catch (Exception ex)
        {
            res.Status = "快照分析失败：" + ex.Message;
            res.Warnings.Add(res.Status);
            return res;
        }
    }

    private static List<BiosVariable> ParseManifest(string manifestText, Func<string, byte[]?> fileReader)
    {
        var result = new List<BiosVariable>();
        var lines = manifestText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return result;
        var head = lines[0].TrimStart('\uFEFF').Split('\t');
        int Col(string n) => Array.FindIndex(head, h => h.Trim().Equals(n, StringComparison.OrdinalIgnoreCase));
        int cName = Col("name"), cGuid = Col("guid"), cStatus = Col("status"), cAttr = Col("attributes"), cSize = Col("size"), cFile = Col("file");
        if (cName < 0 || cGuid < 0 || cSize < 0) throw new InvalidDataException("MANIFEST.TSV 缺少 name/guid/size 列。");
        foreach (var line in lines.Skip(1))
        {
            var c = line.Split('\t');
            string F(int ix) => ix >= 0 && ix < c.Length ? c[ix].Trim() : "";
            string name = F(cName); if (name.Length == 0) continue;
            string status = F(cStatus); if (status.Length == 0) status = "0x0";
            int size = int.TryParse(F(cSize), out var s) ? s : 0; string file = F(cFile);
            byte[] data = Array.Empty<byte>();
            bool ok = IsSuccessStatus(status);
            if (ok && file.Length > 0 && file != "-")
            {
                var candidate = fileReader(file);
                if (candidate is not null && candidate.Length == size && candidate.Length > 0) data = candidate;
            }
            result.Add(new BiosVariable
            {
                Name = name, Guid = F(cGuid).ToUpperInvariant(), Status = status, Attributes = F(cAttr), Size = size,
                Data = data, Sha256 = data.Length > 0 ? Convert.ToHexString(SHA256.HashData(data)) : ""
            });
        }
        return result;
    }

    private sealed record FieldCandidate(FormSetInfo FormSet, FormInfo Form, MenuItemInfo Item, VarStoreInfo Store, BiosVariable Variable, int Offset, int SizeBits);

    private static List<BiosStateField> DecodeFields(MenuCatalog catalog, List<BiosVariable> vars)
    {
        var byIdentity = new Dictionary<string, BiosVariable>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in vars)
        {
            byIdentity[$"{v.Guid}|{v.Name}"] = v;
            byIdentity[$"{v.Guid}|{v.Size}"] = v;
        }
        var best = new Dictionary<string, (int Rank, FieldCandidate Candidate)>(StringComparer.OrdinalIgnoreCase);
        int fsIndex = 0;
        foreach (var fs in catalog.FormSets)
        {
            fsIndex++;
            var stores = new Dictionary<string, VarStoreInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var st in fs.VarStores) if (!string.IsNullOrWhiteSpace(st.Id)) stores[HexId(st.Id)] = st;
            foreach (var form in fs.Forms)
            {
                foreach (var item in form.Items)
                {
                    string kind = item.Kind ?? "";
                    if (!(kind.Equals("OneOf", StringComparison.OrdinalIgnoreCase) || kind.Equals("Numeric", StringComparison.OrdinalIgnoreCase) || kind.Equals("CheckBox", StringComparison.OrdinalIgnoreCase))) continue;
                    if (string.IsNullOrWhiteSpace(item.VarStoreId) || string.IsNullOrWhiteSpace(item.VarOffset) || item.Size is null) continue;
                    int bits = item.Size.Value; if (bits is not (8 or 16 or 32 or 64)) continue;
                    if (!stores.TryGetValue(HexId(item.VarStoreId), out var store)) continue;
                    if (!TryParseHex(item.VarOffset, out var off) || off < 0) continue;
                    string guid = NormalizeGuid(store.Guid);
                    if (!byIdentity.TryGetValue($"{guid}|{store.Name}", out var v)) continue;
                    if (off + bits / 8 > v.Data.Length) continue;
                    string key = $"{guid}|{v.Name}|{off}|{bits}";
                    int rank = (fs.HiddenByFirmwareTable ? 100000 : 0) + (form.Reachable ? 0 : 10000) + fsIndex * 100 + form.Index * 5
                               + (string.IsNullOrWhiteSpace(item.Prompt) ? 20000 : 0) + Math.Max(0, 500 + item.Options.Count);
                    // Prefer the visible, reachable occurrence, then the first canonical occurrence in menu order.
                    if (!best.TryGetValue(key, out var old) || rank < old.Rank) best[key] = (rank, new FieldCandidate(fs, form, item, store, v, off, bits));
                }
            }
        }
        var fields = new List<BiosStateField>();
        foreach (var (key, entry) in best)
        {
            var c = entry.Candidate;
            ulong raw = 0;
            for (int i = 0; i < c.SizeBits / 8; i++) raw |= (ulong)c.Variable.Data[c.Offset + i] << (8 * i);
            var fm = FindFieldMap(c.Variable.Name, c.Variable.Guid, c.Offset, c.SizeBits, c.Item.QuestionId);
            string prompt = (c.Item.Prompt ?? "").Trim();
            string label = fm is not null && !string.IsNullOrWhiteSpace(fm.Label) ? fm.Label : prompt;
            string formTitle = string.Join(" › ", c.Form.PathTitles.Select(x => x.Trim()).Where(x => x.Length > 0));
            if (formTitle.Length == 0) formTitle = c.Form.DisplayTitle.Trim();
            string pathBase = formTitle.Equals(c.FormSet.TabTitle, StringComparison.Ordinal) || formTitle.StartsWith(c.FormSet.TabTitle + " › ", StringComparison.Ordinal)
                ? formTitle : $"{c.FormSet.TabTitle} › {formTitle}";
            string path = $"{pathBase} › {prompt}";
            string display = fm is not null ? DescribeFieldMap(fm, raw) : DescribeCatalog(c.Item, raw);
            ulong? defaultRaw = null;
            if (c.Item.DefaultValue is { } declaredDefault)
            {
                try { if (declaredDefault >= 0) defaultRaw = (ulong)declaredDefault; } catch (OverflowException) { }
            }
            if (defaultRaw is null && c.Item.CheckboxDefault is { } checkboxDefault) defaultRaw = checkboxDefault ? 1UL : 0UL;
            string defaultDisplay = defaultRaw is { } dv ? (fm is not null ? DescribeFieldMap(fm, dv) : DescribeCatalog(c.Item, dv)) : "";
            fields.Add(new BiosStateField
            {
                Key = key, VarName = c.Variable.Name, VarGuid = c.Variable.Guid, VarStoreId = HexId(c.Store.Id), Offset = c.Offset,
                OffsetHex = $"0x{c.Offset:x}", SizeBits = c.SizeBits, Kind = c.Item.Kind, QuestionId = c.Item.QuestionId ?? "",
                Label = label, CatalogPrompt = prompt, Category = fm?.Category ?? "", UnitHint = fm?.UnitHint ?? "",
                FormSetGuid = c.FormSet.Guid, FormSetTitle = c.FormSet.Title, HiddenFormSet = c.FormSet.HiddenByFirmwareTable,
                FormId = c.Form.FormId, FormTitle = formTitle, MenuPath = path, MappedToMenu = true, FromFieldMap = fm is not null,
                Raw = raw, RawHex = raw.ToString("X" + (c.SizeBits / 4), CultureInfo.InvariantCulture), Display = display,
                HasDefault = defaultRaw.HasValue, DefaultRaw = defaultRaw, DefaultDisplay = defaultDisplay,
                MatchesDefault = defaultRaw.HasValue && defaultRaw.Value == raw
            });
        }
        return fields;
    }

    /// <summary>
    /// Re-decode raw variables already stored in a historical snapshot with the current catalog rules.
    /// This fills IFR default-to-current comparison data for snapshots imported by older versions
    /// without modifying the original evidence or captured values.
    /// </summary>
    public static void RefreshDecodedFields(BiosSnapshotData snapshot, MenuCatalog catalog)
    {
        if (snapshot.Variables.Count == 0) return;
        var available = snapshot.Variables.Where(v => IsSuccessStatus(v.Status) && v.Data.Length > 0).ToList();
        if (available.Count > 0) snapshot.Fields = DecodeFields(catalog, available);
    }

    private static string DescribeCatalog(MenuItemInfo item, ulong raw)
    {
        foreach (var o in item.Options)
            if (o.Value.HasValue && o.Value.Value >= 0 && (ulong)o.Value.Value == raw) return $"{o.Label} (raw={raw})";
        if (item.Kind.Equals("CheckBox", StringComparison.OrdinalIgnoreCase)) return raw == 0 ? "Disabled (raw=0)" : "Enabled (raw=1)";
        return raw.ToString(CultureInfo.InvariantCulture);
    }

    private static string DescribeFieldMap(StateFieldMapEntry f, ulong raw)
    {
        if (f.Kind.Equals("oneof", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var o in f.Options) if (o.Value >= 0 && (ulong)o.Value == raw) return $"{o.Label} (raw={raw})";
        }
        string label = f.Label;
        if (raw == 0 && ((label.Contains("Power Limit", StringComparison.OrdinalIgnoreCase) && label is not ("Power Limit 1 Override" or "Power Limit 2 Override" or "Power Limit 4 Override" or "Power Limit 4 Lock")) || label.Contains("VR Current Limit", StringComparison.OrdinalIgnoreCase)))
        {
            if (label.Contains("Current", StringComparison.OrdinalIgnoreCase)) return "0（AUTO）";
            return "0（默认/不覆盖或 AUTO；不是无限）";
        }
        if (label.Contains("Power Limit", StringComparison.OrdinalIgnoreCase) && label is not ("Power Limit 1 Override" or "Power Limit 2 Override" or "Power Limit 4 Override" or "Power Limit 4 Lock"))
            return $"{raw}（{raw / 1000d:F3} W）";
        if (label.StartsWith("VR Current Limit", StringComparison.OrdinalIgnoreCase)) return $"{raw}（≈{raw / 4d:F2} A）";
        if (label == "TDC Current Limit") return $"{raw}（≈{raw / 8d:F2} A）";
        if (label == "AC Brick Capacity") return raw.ToString(CultureInfo.InvariantCulture);
        if (label.Contains("Fan Speed", StringComparison.OrdinalIgnoreCase)) return $"{raw} %";
        if (label.Contains("Trip Point", StringComparison.OrdinalIgnoreCase) && !label.Contains("Trip Points", StringComparison.OrdinalIgnoreCase)) return $"{raw} °C";
        return raw.ToString(CultureInfo.InvariantCulture);
    }

    private static StateFieldMapEntry? FindFieldMap(string varName, string varGuid, int offset, int bits, string? questionId)
    {
        string normGuid = NormalizeGuid(varGuid);
        if (!FieldMap.Value.TryGetValue($"{normGuid}|{offset}|{bits}", out var entries)) return null;
        string q = HexId(questionId ?? "");
        return entries.FirstOrDefault(e => e.Var.Equals(varName, StringComparison.OrdinalIgnoreCase) && HexId(e.QuestionId).Equals(q, StringComparison.OrdinalIgnoreCase))
            ?? entries.FirstOrDefault(e => e.Var.Equals(varName, StringComparison.OrdinalIgnoreCase));
    }

    private static Dictionary<string, List<StateFieldMapEntry>> LoadFieldMap()
    {
        var result = new Dictionary<string, List<StateFieldMapEntry>>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("BIOSMenuStudio.Core.field_map.json");
            if (stream is null) return result;
            var doc = JsonSerializer.Deserialize<StateFieldMapDocument>(stream, JsonOpts);
            foreach (var f in doc?.Fields ?? new())
            {
                string key = $"{NormalizeGuid(f.VarGuid)}|{f.Offset}|{f.SizeBits}";
                if (!result.TryGetValue(key, out var list)) result[key] = list = new();
                list.Add(f);
            }
        }
        catch { }
        return result;
    }

    // ------------------------------------------------------------------------------------------------
    // History ordering + diffs
    // ------------------------------------------------------------------------------------------------

    public static void RecomputeHistory(UnlockHistoryDocument doc, Func<string, BiosSnapshotData?> loadSnapshot)
    {
        var ordered = doc.Events.OrderBy(e => ParseTime(e.CapturedAt)).ThenBy(e => ParseTime(e.ImportedUtc)).ThenBy(e => e.Id, StringComparer.OrdinalIgnoreCase).ToList();
        BiosSnapshotData? previous = null; UnlockHistoryEvent? previousEvent = null;
        foreach (var ev in ordered)
        {
            ev.Changes = new List<ModificationChange>();
            ev.PreviousSnapshotEventId = ""; ev.PreviousCaptureLabel = "";
            ev.IsBaselineSnapshot = false; ev.RawChangedVariableCount = 0; ev.RawChangedVariables = new List<string>();
            if (!ev.HasStateSnapshot) continue;
            var snapshot = loadSnapshot(ev.Id);
            if (snapshot is null) { ev.Warnings.Add("历史快照文件缺失，无法比较此批次。"); continue; }
            if (previous is null || previousEvent is null) ev.IsBaselineSnapshot = true;
            else
            {
                ev.PreviousSnapshotEventId = previousEvent.Id; ev.PreviousCaptureLabel = previousEvent.CaptureLabel;
                CompareSnapshots(previous, snapshot, ev);
            }
            previous = snapshot; previousEvent = ev;
        }
        doc.Events = ordered;
    }

    private static void CompareSnapshots(BiosSnapshotData old, BiosSnapshotData now, UnlockHistoryEvent ev)
    {
        var oldFields = old.Fields.ToDictionary(f => f.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var nf in now.Fields)
        {
            if (!oldFields.TryGetValue(nf.Key, out var of)) continue;
            if (of.Raw == nf.Raw) continue;
            ev.Changes.Add(new ModificationChange
            {
                Key = nf.Key, VarName = nf.VarName, VarGuid = nf.VarGuid, VarStoreId = nf.VarStoreId, Offset = nf.Offset,
                OffsetHex = nf.OffsetHex, SizeBits = nf.SizeBits, Kind = nf.Kind, QuestionId = nf.QuestionId, Label = nf.Label,
                Category = nf.Category, CatalogPrompt = nf.CatalogPrompt, FormSetGuid = nf.FormSetGuid, FormSetTitle = nf.FormSetTitle,
                HiddenFormSet = nf.HiddenFormSet, FormId = nf.FormId, FormTitle = nf.FormTitle, MenuPath = nf.MenuPath,
                OldRaw = of.Raw.ToString(CultureInfo.InvariantCulture), NewRaw = nf.Raw.ToString(CultureInfo.InvariantCulture),
                OldDisplay = of.Display, NewDisplay = nf.Display, OldHex = of.RawHex, NewHex = nf.RawHex
                , PreviousObservedAt = ev.PreviousCaptureLabel, ObservedAt = ev.CaptureLabel
            });
        }
        var oldVars = old.Variables.Where(v => v.Data.Length > 0).ToDictionary(v => v.Name, StringComparer.OrdinalIgnoreCase);
        var nowVars = now.Variables.Where(v => v.Data.Length > 0).ToDictionary(v => v.Name, StringComparer.OrdinalIgnoreCase);
        foreach (var nv in nowVars.Values)
        {
            if (!oldVars.TryGetValue(nv.Name, out var ov)) { ev.RawChangedVariables.Add(nv.Name + "（新采集）"); continue; }
            if (!ov.Data.AsSpan().SequenceEqual(nv.Data)) ev.RawChangedVariables.Add(nv.Name);
        }
        foreach (var ov in oldVars.Values) if (!nowVars.ContainsKey(ov.Name)) ev.RawChangedVariables.Add(ov.Name + "（本次未采集）");
        ev.RawChangedVariableCount = ev.RawChangedVariables.Count;
    }

    private static DateTimeOffset ParseTime(string? text)
    {
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t)) return t.ToUniversalTime();
        return DateTimeOffset.MinValue;
    }

    // ------------------------------------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------------------------------------

    private static string NormalizeGuid(string? s) => (s ?? "").Trim().Trim('{', '}').ToUpperInvariant();
    private static bool IsSuccessStatus(string? status)
    {
        string t = (status ?? "").Trim();
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        return ulong.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) && v == 0;
    }
    private static string HexId(string? s)
    {
        string t = (s ?? "").Trim();
        if (t.Length == 0) return "";
        try { return "0x" + Convert.ToUInt64(t.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? t[2..] : t, 16).ToString("x", CultureInfo.InvariantCulture); }
        catch { return t.ToLowerInvariant(); }
    }
    private static bool TryParseHex(string? s, out int value)
    {
        value = 0;
        string t = (s ?? "").Trim();
        if (t.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) t = t[2..];
        return int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
    }
    private static string Sha256File(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 131072, FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
    }
}
