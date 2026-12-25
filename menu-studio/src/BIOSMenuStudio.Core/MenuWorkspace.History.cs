using System.Security.Cryptography;
using System.Text.Json;

namespace BIOSMenuStudio.Core;

public sealed partial class MenuWorkspaceService
{
    private sealed record KitEvidenceInfo(string ToolVersion, string Profile, string InputName, string InputSha256, string CandidateGuid);

    private static KitEvidenceInfo? ReadKitEvidence(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(path));
            var root = doc.RootElement;
            string S(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            var input = root.TryGetProperty("input", out var i) ? i : default;
            return new KitEvidenceInfo(S(root, "version"), S(root, "profile"), S(input, "name"), S(input, "sha256"),
                root.TryGetProperty("candidate", out var c) ? S(c, "guid") : "");
        }
        catch (Exception ex) when (ex is JsonException or IOException) { return null; }
    }

    private SourceRecord ResolveHistoryTarget(UnlockSessionEvidence session, SourceRecord? preferred, out string reason)
    {
        var ready = Records.Where(r => r.IsReady && !r.IsVirtual && !string.IsNullOrWhiteSpace(r.CatalogPath) && File.Exists(r.CatalogPath)).ToList();
        if (ready.Count == 0) throw new InvalidOperationException("源文件库中没有已解析完成的真实固件。请先导入并等待对应版本 BIOS 解析完成，再导入解锁日志。");

        var kit = ReadKitEvidence(session.KitPath);
        if (!string.IsNullOrWhiteSpace(kit?.InputSha256))
        {
            var byHash = ready.Where(r => string.Equals(r.Sha256, kit.InputSha256, StringComparison.OrdinalIgnoreCase)).ToList();
            if (byHash.Count == 0)
                throw new InvalidOperationException($"日志批次的 HWBOOT_KIT.json 指向固件 {kit.InputName}（SHA-256 {kit.InputSha256[..Math.Min(16, kit.InputSha256.Length)]}…），但源文件库没有相同输入的已解析版本。请先导入该固件。");
            var chosen = byHash.FirstOrDefault(r => preferred is not null && r.Id == preferred.Id) ?? byHash[0];
            reason = $"HWBOOT_KIT.json 输入 SHA-256 精确匹配 · {kit.InputName}";
            return chosen;
        }

        string version = session.FirmwareVersion;
        if (version.Length > 0)
        {
            var matches = ready.Where(r => UnlockLogAnalyzer.VersionFromRecord(r).Equals(version, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 0)
            {
                // A uniquely imported source may not carry a version in its filename; do not guess when several versions exist.
                var unversioned = ready.Where(r => UnlockLogAnalyzer.VersionFromRecord(r).Length == 0).ToList();
                if (ready.Count == 1 && unversioned.Count == 1) { reason = $"日志固件版本 {version}；唯一真实源文件名未标注版本，已归入该源"; return ready[0]; }
                throw new InvalidOperationException($"日志来自 BIOS {version}（firmware_revision={session.FirmwareRevisionRaw}），但源文件库没有匹配的已解析版本。请先导入 BIOS {version} 固件。");
            }
            var chosen = matches.FirstOrDefault(r => preferred is not null && r.Id == preferred.Id) ?? matches[0];
            if (matches.Count > 1 && preferred is null)
                throw new InvalidOperationException($"源文件库中有多份 BIOS {version} 源，无法自动判断日志归属。请先在源文件库选中目标源，再返回修改记录导入。");
            reason = $"BIOS 版本 {version} 匹配 · firmware_revision={session.FirmwareRevisionRaw}";
            return chosen;
        }

        if (preferred is not null)
        {
            var p = ready.FirstOrDefault(r => r.Id == preferred.Id);
            if (p is not null) { reason = $"日志未携带固件版本或输入哈希，归入当前选中的 BIOS {UnlockLogAnalyzer.VersionFromRecord(p)} 源"; return p; }
        }
        if (ready.Count == 1)
        {
            reason = "日志未携带固件版本或输入哈希，归入唯一已解析真实源";
            return ready[0];
        }
        throw new InvalidOperationException("日志未携带固件版本或 HWBOOT_KIT.json 输入哈希，无法自动判断对应固件。请先在源文件库选中目标版本，再导入日志。");
    }

    /// <summary>
    /// Discover and analyze original unlock-tool logs in a folder. The folder may be a USB root,
    /// one capture folder, or a parent containing multiple timestamped historical captures.
    /// Evidence is copied to the matched source's managed history; originals are never modified.
    /// </summary>
    public async Task<UnlockLogImportResult> ImportUnlockLogsAsync(string folder, SourceRecord? preferredRecord = null, CancellationToken ct = default)
    {
        var sessions = UnlockLogAnalyzer.DiscoverSessions(folder);
        var result = new UnlockLogImportResult();
        var docs = new Dictionary<string, (SourceRecord Record, UnlockHistoryDocument Doc)>(StringComparer.OrdinalIgnoreCase);
        var catalogs = new Dictionary<string, MenuCatalog>(StringComparer.OrdinalIgnoreCase);
        var plannedSnapshots = new List<(SourceRecord Record, string EventId, BiosSnapshotData Snapshot)>();
        SourceRecord? primary = null;

        foreach (var session in sessions)
        {
            ct.ThrowIfCancellationRequested();
            var target = ResolveHistoryTarget(session, preferredRecord, out string reason);
            primary = target;
            result.TargetRecords.RemoveAll(r => r.Id == target.Id); result.TargetRecords.Add(target);
            if (!docs.TryGetValue(target.Id, out var pair))
            {
                pair = (target, ModificationHistoryStore.Load(target));
                docs[target.Id] = pair;
            }
            var doc = pair.Doc;
            if (doc.Events.Any(e => e.Fingerprint.Equals(session.Fingerprint, StringComparison.OrdinalIgnoreCase)))
            {
                result.SkippedDuplicates++;
                continue;
            }

            string id = "log-" + session.Fingerprint[..Math.Min(16, session.Fingerprint.Length)];
            while (doc.Events.Any(e => e.Id == id)) id += "-" + Guid.NewGuid().ToString("N")[..4];
            var ev = new UnlockHistoryEvent
            {
                Id = id, Fingerprint = session.Fingerprint, ImportedUtc = DateTimeOffset.UtcNow.ToString("O"),
                CapturedAt = session.CapturedAt.ToString("O"), CaptureLabel = session.CaptureLabel,
                SourceFolder = session.DirectoryPath, EvidenceDirectory = "events/" + id,
                FirmwareVersion = session.FirmwareVersion, FirmwareRevisionRaw = session.FirmwareRevisionRaw, MatchReason = reason,
                KitToolVersion = ReadKitEvidence(session.KitPath)?.ToolVersion ?? "",
                KitProfile = ReadKitEvidence(session.KitPath)?.Profile ?? "",
                KitInputName = ReadKitEvidence(session.KitPath)?.InputName ?? "",
                KitInputSha256 = ReadKitEvidence(session.KitPath)?.InputSha256 ?? "",
                KitCandidateGuid = ReadKitEvidence(session.KitPath)?.CandidateGuid ?? ""
            };
            var kit = ReadKitEvidence(session.KitPath);
            if (kit is not null && session.FirmwareVersion.Length == 0) ev.FirmwareVersion = UnlockLogAnalyzer.VersionFromText(kit.InputName);

            // Preserve the exact original evidence before analysis; managed copies only.
            string recordHistory = ModificationHistoryStore.HistoryDirectory(target);
            string evidenceRoot = Path.Combine(ModificationHistoryStore.EventDirectory(target, id), "evidence");
            foreach (var (src, rel) in session.Files)
            {
                string cleanRel = rel.Replace('\\', '/');
                if (cleanRel.Split('/').Any(part => part.Length == 0 || part is "." or "..")) throw new InvalidDataException("证据相对路径非法：" + rel);
                string dest = Path.GetFullPath(Path.Combine(evidenceRoot, cleanRel.Replace('/', Path.DirectorySeparatorChar)));
                if (!dest.StartsWith(Path.GetFullPath(evidenceRoot) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("证据路径越界：" + rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(src, dest, true);
                using var fs = new FileStream(dest, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, FileOptions.SequentialScan);
                ev.EvidenceFiles.Add(new UnlockEvidenceFile { RelativePath = cleanRel, Size = fs.Length, Sha256 = Convert.ToHexString(SHA256.HashData(fs)) });
            }

            UnlockLogAnalyzer.ApplySrepLog(ev, session.SrepLogPath);
            UnlockLogAnalyzer.ApplyLauncherLogs(ev, session.LauncherLogPaths);

            if (session.PakPath is not null || session.RawStateDir is not null)
            {
                if (!catalogs.TryGetValue(target.Id, out var catalog))
                {
                    catalog = await MenuEngineService.ReadCatalogAsync(target.CatalogPath, ct);
                    catalogs[target.Id] = catalog;
                }
                var decoded = UnlockLogAnalyzer.DecodeState(session, catalog);
                ev.StateStatus = decoded.Status; ev.StateSourceKind = decoded.SourceKind; ev.StateSourceName = decoded.SourceName; ev.StateMode = decoded.Mode;
                ev.StateReaderVersion = decoded.ReaderVersion; ev.StateReaderSummary = decoded.ReaderSummary;
                ev.Warnings.AddRange(decoded.Warnings);
                if (string.IsNullOrWhiteSpace(ev.FirmwareVersion) && session.FirmwareVersion.Length > 0) ev.FirmwareVersion = session.FirmwareVersion;
                if (ev.FirmwareRevisionRaw.Length == 0 && decoded.Snapshot.FirmwareRevisionRaw.Length > 0) ev.FirmwareRevisionRaw = decoded.Snapshot.FirmwareRevisionRaw;
                if (decoded.Snapshot.Variables.Count > 0 && decoded.Snapshot.Fields.Count > 0 && !decoded.Status.StartsWith("快照分析失败", StringComparison.Ordinal))
                {
                    var snap = decoded.Snapshot;
                    snap.CapturedAt = session.CapturedAt.ToString("O");
                    ev.HasStateSnapshot = true;
                    ev.VariableCount = snap.Variables.Count(v => v.Data.Length > 0);
                    ev.TotalVariableCount = snap.Variables.Count;
                    ev.DecodedFieldCount = snap.Fields.Count;
                    ev.MappedMenuFieldCount = snap.Fields.Count(f => f.MappedToMenu);
                    ev.FieldMapHitCount = snap.Fields.Count(f => f.FromFieldMap);
                    ModificationHistoryStore.SaveSnapshot(target, id, snap);
                    ev.SnapshotSha256 = ComputeSha256(ModificationHistoryStore.SnapshotPath(target, id));
                    plannedSnapshots.Add((target, id, snap));
                }
                else if (string.IsNullOrWhiteSpace(ev.StateStatus) || !ev.StateStatus.StartsWith("快照分析失败", StringComparison.Ordinal))
                {
                    ev.Warnings.Add("快照中没有可解码并映射到当前菜单的字段。");
                }
            }
            else
            {
                ev.StateStatus = "此批次没有 BIOS 状态快照，仅记录解锁/启动证据。";
            }
            doc.Events.Add(ev); result.AddedEvents.Add(ev);
        }

        // Rebuild every affected timeline chronologically. Importing an older archive later
        // therefore inserts at the right place and recomputes baselines/diffs correctly.
        foreach (var (_, (record, doc)) in docs)
        {
            UnlockLogAnalyzer.RecomputeHistory(doc, eventId => ModificationHistoryStore.LoadSnapshot(record, eventId));
            ModificationHistoryStore.Save(record, doc);
            result.Warnings.AddRange(doc.Events.Where(e => result.AddedEvents.Any(a => a.Id == e.Id)).SelectMany(e => e.Warnings.Select(w => $"{e.CaptureLabel}：{w}")));
        }
        result.TargetRecords = result.TargetRecords.OrderBy(r => r.Id).ToList();
        result.PrimaryRecord = primary;
        if (primary is not null && docs.TryGetValue(primary.Id, out var primaryPair))
        {
            result.TotalEvents = primaryPair.Doc.Events.Count;
            result.TotalChanges = primaryPair.Doc.Events.Sum(e => e.Changes.Count);
        }
        if (result.AddedEvents.Count == 0 && primary is not null)
        {
            // No new event means the evidence was already imported; include a helpful count in the result.
            var known = docs[primary.Id].Doc;
            result.TotalEvents = known.Events.Count; result.TotalChanges = known.Events.Sum(e => e.Changes.Count);
        }
        return result;
    }
}
