using System.Text;
using System.Text.Json;
using BIOSMenuStudio.Core;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
Console.OutputEncoding = new UTF8Encoding(false);
if (args.Length < 3) { Console.Error.WriteLine("usage: AnalyzerHarness <workspace> <captures-folder> <official-decoded-json>"); return 2; }
string ws = Path.GetFullPath(args[0]);
string captures = Path.GetFullPath(args[1]);
string official = Path.GetFullPath(args[2]);
var repoRoot = Environment.GetEnvironmentVariable("HWBOOT_REPO_ROOT") ?? @"D:\workspace\HWBootMaker";
Environment.SetEnvironmentVariable("BIOSMENU_ENGINE", Path.Combine(repoRoot, "menu-studio", "publish", "win-x64", "engine", "BIOSMenuCore.exe"));

var svc = new MenuWorkspaceService(ws);
await svc.InitializeAsync(Path.Combine(repoRoot, "menu-studio", "assets", "VirtualBIOS", "VirtualDemo_BIOS_1.0.vbios.json"));
var real = svc.Records.First(r => !r.IsVirtual && r.IsReady);
Console.WriteLine($"source={real.DisplayName} version={UnlockLogAnalyzer.VersionFromRecord(real)} sha={real.Sha256[..12]}");

if (args.Length > 3 && args[3] == "importfolder")
{
    string folder = Path.GetFullPath(args[1]);
    var imported = await svc.ImportUnlockLogsAsync(folder, real);
    Console.WriteLine($"IMPORT_FOLDER folder={folder} added={imported.AddedEvents.Count} skipped_duplicates={imported.SkippedDuplicates} total_events={imported.TotalEvents} total_changes={imported.TotalChanges} warnings={imported.Warnings.Count}");
    foreach (string w in imported.Warnings) Console.WriteLine("IMPORT_WARNING " + w);
    var history = ModificationHistoryStore.Load(real);
    foreach (var ev in history.Events.OrderBy(e => e.CapturedAt))
    {
        Console.WriteLine($"EVENT id={ev.Id} captured={ev.CapturedAt} label={ev.CaptureLabel}");
        Console.WriteLine($"  srep has={ev.HasSrepLog} version={ev.SrepVersion} applied={ev.RuntimeUnlockApplied} summary={ev.UnlockSummary} patches={string.Join(" | ", ev.RuntimePatches)}");
        Console.WriteLine($"  launcher has={ev.HasLauncherLog} version={ev.LauncherVersion} flow={ev.LaunchFlow} summary={ev.LaunchSummary}");
        foreach (string line in ev.LogHighlights) Console.WriteLine("  highlight " + line);
        Console.WriteLine($"  state has={ev.HasStateSnapshot} status={ev.StateStatus} kind={ev.StateSourceKind} mode={ev.StateMode} reader={ev.StateReaderVersion} summary={ev.StateReaderSummary}");
        Console.WriteLine($"  vars={ev.VariableCount}/{ev.TotalVariableCount} decoded_fields={ev.DecodedFieldCount} mapped={ev.MappedMenuFieldCount} map_hits={ev.FieldMapHitCount} raw_changed_vars={ev.RawChangedVariableCount} raw_changed_names={string.Join(",", ev.RawChangedVariables)}");
        Console.WriteLine($"  baseline={ev.IsBaselineSnapshot} previous={ev.PreviousCaptureLabel} changes={ev.Changes.Count} snapshot_sha={ev.SnapshotSha256}");
        foreach (var c in ev.Changes.Take(40)) Console.WriteLine($"  CHANGE {c.MenuPath} :: {c.CatalogPrompt ?? c.Label} | {c.OldDisplay} (raw={c.OldRaw}) -> {c.NewDisplay} (raw={c.NewRaw})");
        foreach (string w in ev.Warnings) Console.WriteLine("  warning " + w);
    }
    var latest = history.Events.Where(e => e.HasStateSnapshot).OrderByDescending(e => DateTimeOffset.Parse(e.CapturedAt)).FirstOrDefault();
    if (latest is not null)
    {
        var importedSnap = ModificationHistoryStore.LoadSnapshot(real, latest.Id);
        if (importedSnap is not null)
        {
            int withDefault = importedSnap.Fields.Count(f => f.HasDefault), same = importedSnap.Fields.Count(f => f.HasDefault && f.MatchesDefault), diff = importedSnap.Fields.Count(f => f.HasDefault && !f.MatchesDefault);
            Console.WriteLine($"LATEST_SNAPSHOT id={latest.Id} captured={latest.CapturedAt} source={importedSnap.SourceKind}/{importedSnap.SourceName} rev={importedSnap.FirmwareRevisionRaw} vars={importedSnap.Variables.Count} fields={importedSnap.Fields.Count} with_default={withDefault} no_default={importedSnap.Fields.Count - withDefault} same_default={same} differs_default={diff}");
            foreach (string label in new[] { "ConfigTDP Level1 Power Limit 1", "Hyper-Threading", "Configurable TDP Boot Mode", "Charging Method" })
            {
                var f = importedSnap.Fields.FirstOrDefault(x => x.Label == label && x.HasDefault);
                if (f is not null) Console.WriteLine($"  FIELD {f.Label}: default={f.DefaultDisplay} (raw={f.DefaultRaw}) current={f.Display} (raw={f.Raw}) matches={f.MatchesDefault}");
            }
        }
    }
    return 0;
}

if (args.Length > 3 && args[3] == "backfill")
{
    string hist = ModificationHistoryStore.HistoryDirectory(real);
    if (Directory.Exists(hist)) Directory.Delete(hist, true);
    var dirs = Directory.GetDirectories(captures).OrderBy(d => Path.GetFileName(d)).ToList();
    string newer = dirs.First(d => Path.GetFileName(d).Contains("1931-auto"));
    string older = dirs.First(d => Path.GetFileName(d).EndsWith("-1720"));
    var first = await svc.ImportUnlockLogsAsync(newer, real);
    var d1 = ModificationHistoryStore.Load(real);
    Console.WriteLine($"BACKFILL_STEP1 imported={first.AddedEvents.Count} first_capture={d1.Events[0].CaptureLabel} baseline={d1.Events[0].IsBaselineSnapshot} changes={d1.Events[0].Changes.Count}");
    var second = await svc.ImportUnlockLogsAsync(older, real);
    var d2 = ModificationHistoryStore.Load(real);
    Console.WriteLine($"BACKFILL_STEP2 imported={second.AddedEvents.Count} skipped={second.SkippedDuplicates} order={string.Join(" -> ", d2.Events.Select(e => e.CaptureLabel))} baseline={d2.Events[0].CaptureLabel}/{d2.Events[0].IsBaselineSnapshot} newer_changes={d2.Events[1].Changes.Count} newer_previous={d2.Events[1].PreviousCaptureLabel}");
    var third = await svc.ImportUnlockLogsAsync(captures, real);
    var d3 = ModificationHistoryStore.Load(real);
    Console.WriteLine($"BACKFILL_STEP3 added={third.AddedEvents.Count} skipped={third.SkippedDuplicates} order_changes={string.Join(",", d3.Events.Select(e => e.CaptureLabel + ":" + e.Changes.Count))} warnings={third.Warnings.Count}");
    bool ok = first.AddedEvents.Count == 1 && second.AddedEvents.Count == 1 && d2.Events.Count == 2 && d2.Events[0].CaptureLabel.EndsWith("17:19") && d2.Events[0].IsBaselineSnapshot
        && d2.Events[1].CaptureLabel.EndsWith("19:31") && d2.Events[1].Changes.Count == 5 && third.AddedEvents.Count == 7 && third.SkippedDuplicates == 2
        && d3.Events.Count == 9 && d3.Events.Sum(e => e.Changes.Count) == 27 && d3.Events[1].Changes.Count == 22;
    Console.WriteLine($"CHECK first={first.AddedEvents.Count == 1} second={second.AddedEvents.Count == 1} d2count={d2.Events.Count == 2} label0={d2.Events[0].CaptureLabel.EndsWith("17:19")} base0={d2.Events[0].IsBaselineSnapshot} label1={d2.Events[1].CaptureLabel.EndsWith("19:31")} changes1={d2.Events[1].Changes.Count == 5} add3={third.AddedEvents.Count == 7} skip3={third.SkippedDuplicates == 2} d3count={d3.Events.Count == 9} sum={d3.Events.Sum(e => e.Changes.Count) == 27} insertedChanges={d3.Events[1].Changes.Count == 22}");
    Console.WriteLine($"BACKFILL_RECOMPUTE_OK={ok} final_events={d3.Events.Count} final_changes={d3.Events.Sum(e => e.Changes.Count)}");
    return ok ? 0 : 1;
}

if (args.Length > 3 && args[3] == "usb")
{
    var drives = await svc.ListUsbDrivesAsync();
    Console.WriteLine("USB_DRIVES " + string.Join("; ", drives.Select(d => d.Display)));
    var verified = real.Candidates.First(c => c.Verified && c.Buildable);
    var unverified = real.Candidates.First(c => !c.Verified && c.Buildable);
    var normal = MenuWorkspaceService.BuildUsbWriteArguments(real, verified, "full", "e", false, "", true);
    var formatArgs = MenuWorkspaceService.BuildUsbWriteArguments(real, verified, "srep", "E:", true, "e:", true);
    var draftArgs = MenuWorkspaceService.BuildUsbWriteArguments(real, unverified, "srep", "E:", false, "", true);
    static string J(IEnumerable<string> a) => string.Join(" ", a.Select(x => x.Contains(' ') ? "\"" + x + "\"" : x));
    Console.WriteLine("USB_ARGS_NORMAL " + J(normal));
    Console.WriteLine("USB_ARGS_FORMAT " + J(formatArgs));
    Console.WriteLine("USB_ARGS_UNVERIFIED " + J(draftArgs));
    bool normalOk = normal.Contains("--replace-managed") && !normal.Contains("--format") && !normal.Contains("--allow-unverified") && !normal.Contains("--stage") && normal[normal.IndexOf("--drive") + 1] == "E:";
    bool formatOk = formatArgs.Contains("--format") && formatArgs[formatArgs.IndexOf("--erase-yes") + 1] == "E:" && !formatArgs.Contains("--replace-managed");
    bool draftOk = draftArgs.Contains("--allow-unverified");
    bool badConfirmRejected = false;
    try { MenuWorkspaceService.BuildUsbWriteArguments(real, verified, "full", "E:", true, "F:", false); } catch (MenuEngineException) { badConfirmRejected = true; }
    bool badDriveRejected = false;
    try { MenuWorkspaceService.NormalizeUsbDriveLetter("C:\\Windows"); } catch (MenuEngineException) { badDriveRejected = true; }
    bool elevated = MenuWorkspaceService.IsProcessElevated();
    bool adminGuard = false;
    if (!elevated)
    {
        try { await svc.WriteKitToUsbAsync(real, verified, "full", "E:", false, "", true, false); }
        catch (MenuEngineException ex) { adminGuard = ex.Message.Contains("管理员权限"); Console.WriteLine("USB_WRITE_GUARD " + ex.Message); }
    }
    bool usbOk = drives.Any(d => d.Removable) && normalOk && formatOk && draftOk && badConfirmRejected && badDriveRejected && (elevated || adminGuard);
    Console.WriteLine($"USB_ARGUMENT_AND_GUARD_OK={usbOk} elevated={elevated} removable_seen={drives.Count} normal={normalOk} format={formatOk} draft={draftOk} bad_confirm_rejected={badConfirmRejected} bad_drive_rejected={badDriveRejected} nonadmin_write_blocked={adminGuard}");
    return usbOk ? 0 : 1;
}

if (args.Length > 3 && args[3] == "defaults")
{
    var history = ModificationHistoryStore.Load(real);
    var latest = history.Events.Where(e => e.HasStateSnapshot).OrderByDescending(e => DateTimeOffset.Parse(e.CapturedAt)).First();
    var defaultsSnap = ModificationHistoryStore.LoadSnapshot(real, latest.Id)!;
    var catalog = await MenuEngineService.ReadCatalogAsync(real.CatalogPath);
    UnlockLogAnalyzer.RefreshDecodedFields(defaultsSnap, catalog);
    int withDefault = defaultsSnap.Fields.Count(f => f.HasDefault), missingCount = defaultsSnap.Fields.Count(f => !f.HasDefault), same = defaultsSnap.Fields.Count(f => f.HasDefault && f.MatchesDefault), diff = defaultsSnap.Fields.Count(f => f.HasDefault && !f.MatchesDefault);
    Console.WriteLine($"DEFAULT_COMPARE snapshot={latest.CaptureLabel} fields={defaultsSnap.Fields.Count} with_default={withDefault} no_explicit_default={missingCount} same_as_default={same} differs_from_default={diff}");
    foreach (string label in new[] { "ConfigTDP Level1 Power Limit 1", "Hyper-Threading", "Configurable TDP Boot Mode", "Charging Method" })
    {
        var f = defaultsSnap.Fields.FirstOrDefault(x => x.Label == label && x.HasDefault);
        if (f is not null) Console.WriteLine($"  {f.Label}: default={f.DefaultDisplay} (raw={f.DefaultRaw}) current={f.Display} (raw={f.Raw}) matches={f.MatchesDefault}");
    }
    Console.WriteLine("DEFAULT_DIFF_SAMPLE " + string.Join("; ", defaultsSnap.Fields.Where(f => f.HasDefault && !f.MatchesDefault).Take(8).Select(f => f.Label + ":" + f.DefaultDisplay + "->" + f.Display)));
    return withDefault > 3000 && diff > 0 ? 0 : 1;
}

if (args.Length > 3 && args[3] == "usbtools")
{
    string tests = Path.GetDirectoryName(ws)!;
    string cases = Path.Combine(tests, "v160_usb_probe_cases");
    if (Directory.Exists(cases)) Directory.Delete(cases, true);
    string empty = Path.Combine(cases, "empty"); Directory.CreateDirectory(empty);
    string unrelated = Path.Combine(cases, "kit-only"); Directory.CreateDirectory(unrelated);
    File.WriteAllText(Path.Combine(unrelated, "HWBOOT_KIT.json"), "{}");
    File.WriteAllText(Path.Combine(unrelated, "README_TOOL.txt"), "generated kit without runtime logs");
    UsbDriveInfo D(string root) => new() { Letter = "E:", Root = root, Label = "TEST-TOOL", FileSystem = "FAT32", Removable = true };
    var emptyProbe = MenuWorkspaceService.ProbeRemovableToolDrive(D(empty));
    var unrelatedProbe = MenuWorkspaceService.ProbeRemovableToolDrive(D(unrelated));
    var evidenceProbe = MenuWorkspaceService.ProbeRemovableToolDrive(D(captures));
    Console.WriteLine($"USBTools empty={emptyProbe.Presence} sessions={emptyProbe.SessionCount} detail={emptyProbe.Detail}");
    Console.WriteLine($"USBTools kit_only={unrelatedProbe.Presence} sessions={unrelatedProbe.SessionCount} detail={unrelatedProbe.Detail}");
    Console.WriteLine($"USBTools captures={evidenceProbe.Presence} sessions={evidenceProbe.SessionCount} signature={evidenceProbe.EvidenceSignature[..Math.Min(16, evidenceProbe.EvidenceSignature.Length)]} detail={evidenceProbe.Detail}");
    bool probeOk = emptyProbe.Presence == UsbToolPresence.Empty && unrelatedProbe.Presence == UsbToolPresence.NoToolEvidence
        && evidenceProbe.HasToolEvidence && evidenceProbe.SessionCount == 9 && evidenceProbe.EvidenceSignature.Length == 64;
    var actualDrives = await svc.ProbeRemovableToolDrivesAsync();
    foreach (var p in actualDrives) Console.WriteLine($"USBTools actual drive={p.Drive.Letter} label={p.Drive.Label} presence={p.Presence} sessions={p.SessionCount} detail={p.Detail}");
    bool usbPresent = actualDrives.Any(d => d.Drive.Removable);

    // End-to-end automatic-import input: start from a fresh real workspace, analyze the real firmware,
    // then import a single capture folder selected by read-only evidence detection.
    string fresh = Path.Combine(tests, "v160_auto_core_ws");
    if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
    var autoSvc = new MenuWorkspaceService(fresh);
await autoSvc.InitializeAsync(Path.Combine(repoRoot, "menu-studio", "assets", "VirtualBIOS", "VirtualDemo_BIOS_1.0.vbios.json"));
    var freshReal = await autoSvc.ImportAsync(real.SnapshotPath);
    bool analyzed = await autoSvc.AnalyzeAsync(freshReal);
    string oneCapture = Directory.GetDirectories(captures).First(d => Path.GetFileName(d).Contains("2136-auto"));
    var oneProbe = MenuWorkspaceService.ProbeRemovableToolDrive(D(oneCapture));
    var first = await autoSvc.ImportUnlockLogsAsync(oneProbe.EvidenceFolder, freshReal);
    var second = await autoSvc.ImportUnlockLogsAsync(oneProbe.EvidenceFolder, freshReal);
    Console.WriteLine($"USBTools_END_TO_END analyzed={analyzed} probe={oneProbe.Presence}/{oneProbe.SessionCount} first_added={first.AddedEvents.Count} first_skipped={first.SkippedDuplicates} first_events={first.TotalEvents} second_added={second.AddedEvents.Count} second_skipped={second.SkippedDuplicates} total={second.TotalEvents}");
    bool autoOk = analyzed && oneProbe.HasToolEvidence && first.AddedEvents.Count == 1 && first.TotalEvents == 1 && second.AddedEvents.Count == 0 && second.SkippedDuplicates == 1;
    bool ok = probeOk && usbPresent && autoOk;
    Console.WriteLine($"USB_TOOL_PROBE_OK={ok} probe_cases={probeOk} actual_removable_seen={usbPresent} end_to_end_auto_import={autoOk}");
    return ok ? 0 : 1;
}

if (args.Length > 3 && args[3] == "restartplan")
{
    var restartArgs = SystemRestartService.BuildRestartArguments();
    string plan = SystemRestartService.DescribeRestartPlan();
    int r = restartArgs.IndexOf("/r"), t = restartArgs.IndexOf("/t"), d = restartArgs.IndexOf("/d"), c = restartArgs.IndexOf("/c");
    bool ok = r >= 0 && t > r && t + 1 < restartArgs.Count && restartArgs[t + 1] == "3"
        && d > t && d + 1 < restartArgs.Count && restartArgs[d + 1] == "p:4:1"
        && c > d && c + 1 < restartArgs.Count && restartArgs[c + 1].Contains("F12") && restartArgs[c + 1].Contains("Boot Manager") && restartArgs[c + 1].Contains("USB")
        && SystemRestartService.ShutdownExecutable.EndsWith("\\shutdown.exe", StringComparison.OrdinalIgnoreCase);
    Console.WriteLine("RESTART_PLAN " + plan);
    Console.WriteLine($"RESTART_PLAN_OK={ok} no_process_started=True delay_seconds={SystemRestartService.DelaySeconds}");
    return ok ? 0 : 1;
}

if (args.Length > 3 && args[3] == "virtualclean")
{
    string tests = Path.GetDirectoryName(ws)!;
    string project = Path.GetDirectoryName(tests)!;
    string oldBackup = Path.Combine(tests, "v180_virtual_old_sample.json");
    string seedDir = Path.Combine(tests, "v180_old_seed");
    if (Directory.Exists(seedDir)) Directory.Delete(seedDir, true);
    Directory.CreateDirectory(seedDir);
    string oldSeed = Path.Combine(seedDir, "VirtualDemo_BIOS_1.0.vbios.json");
    File.Copy(oldBackup, oldSeed);
    string migratedWs = Path.Combine(tests, "v180_virtual_migration_ws");
    if (Directory.Exists(migratedWs)) Directory.Delete(migratedWs, true);
    string bundled = Path.Combine(project, "assets", "VirtualBIOS", "VirtualDemo_BIOS_1.0.vbios.json");
    var virtualSvc = new MenuWorkspaceService(migratedWs);
    await virtualSvc.InitializeAsync(oldSeed);
    var oldRecord = virtualSvc.Records.Single(r => r.IsVirtual);
    var oldCat = await MenuEngineService.ReadCatalogAsync(oldRecord.CatalogPath);
    MenuEngineService.PrepareRuntimeKeys(oldCat);
    int oldReturns = oldCat.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).Count(i => i.Kind == "Ref" && i.Prompt.StartsWith("返回"));
    int oldRefs = oldCat.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).Count(i => i.Kind == "Ref");
    int oldSubmenus = oldRecord.Summary?.SubmenuCount ?? -1;
    var simItem = oldCat.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).First(i => i.Prompt == "平台性能模式");
    bool simSaved = await virtualSvc.SetSimulationAsync(oldRecord, simItem, "Performance");
    string oldId = oldRecord.Id;
    string oldSha = oldRecord.Sha256;
    int refreshed = await virtualSvc.RefreshBundledVirtualDemoAsync(bundled);
    var newRecord = virtualSvc.Records.Single(r => r.IsVirtual);
    var newCat = await MenuEngineService.ReadCatalogAsync(newRecord.CatalogPath);
    MenuEngineService.PrepareRuntimeKeys(newCat);
    var allItems = newCat.FormSets.SelectMany(fs => fs.Forms).SelectMany(f => f.Items).ToList();
    int newReturns = allItems.Count(i => i.Kind == "Ref" && i.Prompt.StartsWith("返回"));
    int newRefs = allItems.Count(i => i.Kind == "Ref");
    var newSimItem = allItems.First(i => i.Prompt == "平台性能模式");
    bool simPreserved = newRecord.SimulatedSelections.TryGetValue(newSimItem.RuntimeKey, out var migratedSimLabel) && migratedSimLabel == "Performance";
    string bundledSha = MenuWorkspaceService.ComputeSha256(bundled);
    string oldShaRec = MenuWorkspaceService.ComputeSha256(oldBackup);
    Console.WriteLine($"VIRTUAL_SAMPLE old_sha={oldShaRec[..16]} old_refs={oldRefs} old_fake_returns={oldReturns} old_submenus={oldSubmenus} sim_saved={simSaved} simulated_key={simItem.RuntimeKey}/{string.Join(',', oldRecord.SimulatedSelections.Keys)}");
    Console.WriteLine($"VIRTUAL_SAMPLE new_sha={bundledSha[..16]} new_refs={newRefs} new_fake_returns={newReturns} new_submenus={newRecord.Summary?.SubmenuCount} refreshed={refreshed} same_record_id={newRecord.Id == oldId} sha_updated={newRecord.Sha256 == bundledSha} simulated_count={newRecord.SimulatedSelections.Count} sim_key_still_valid={simPreserved} sim_label={migratedSimLabel} forms={newRecord.Summary?.FormCount} questions={newRecord.Summary?.QuestionCount} options={newRecord.Summary?.OptionCount}");
    foreach (string fid in new[] { "0x150", "0x210", "0x310", "0x320" })
    {
        var f = newCat.FormSets.SelectMany(fs => fs.Forms).First(x => x.FormId == fid);
        Console.WriteLine($"VIRTUAL_FORM {fid} {f.Title} items={f.Items.Count} refs={f.Items.Count(i => i.Kind == "Ref")} visible={f.VisibleItemCount} submenus={f.SubmenuCount} prompts={string.Join(" / ", f.Items.Select(i => i.PromptDisplay))}");
    }
    bool ok = oldReturns == 4 && newReturns == 0 && oldRefs == 13 && oldSubmenus == 13 && newRefs == 9 && refreshed == 1 && newRecord.Id == oldId
        && newRecord.Sha256 == bundledSha && newRecord.SimulatedSelections.Count == 1 && simPreserved
        && newRecord.Summary?.SubmenuCount == 9 && newRecord.Summary?.FormCount == 15 && newRecord.Summary?.QuestionCount == 57 && newRecord.Summary?.OptionCount == 60;
    Console.WriteLine($"VIRTUAL_CLEAN_AND_MIGRATION_OK={ok}");
    return ok ? 0 : 1;
}

var started = DateTime.UtcNow;
var result = await svc.ImportUnlockLogsAsync(captures, real);
Console.WriteLine($"IMPORT added={result.AddedEvents.Count} skipped={result.SkippedDuplicates} total_events={result.TotalEvents} total_changes={result.TotalChanges} targets={result.TargetRecords.Count} warnings={result.Warnings.Count} elapsed_ms={(DateTime.UtcNow - started).TotalMilliseconds:F0}");
foreach (var w in result.Warnings) Console.WriteLine("WARN " + w);
var doc = ModificationHistoryStore.Load(real);
foreach (var e in doc.Events)
{
    Console.WriteLine($"EVENT {e.CaptureLabel} | srep={e.RuntimeUnlockApplied} {e.SrepVersion} | flow={e.LaunchFlow} {e.LauncherVersion} | state={e.HasStateSnapshot} {e.StateStatus} | vars={e.VariableCount}/{e.TotalVariableCount} fields={e.DecodedFieldCount} fieldmap={e.FieldMapHitCount} | baseline={e.IsBaselineSnapshot} rawVars={e.RawChangedVariableCount} changes={e.Changes.Count}");
    foreach (var c in e.Changes) Console.WriteLine($"  CHANGE {c.Label} [{c.VarName}+{c.OffsetHex} q={c.QuestionId}] {c.OldDisplay} -> {c.NewDisplay} | {c.MenuPath}");
    if (e.CaptureLabel.EndsWith("16:25") && e.HasStateSnapshot) Console.WriteLine($"  SAMPLE unlock={e.UnlockSummary} launch={e.LaunchSummary} match={e.MatchReason}");
    if (e.CaptureLabel.EndsWith("21:36") && e.HasStateSnapshot) Console.WriteLine($"  SAMPLE unlock={e.UnlockSummary} launch={e.LaunchSummary} match={e.MatchReason}");
}

// Compare every field from the original state reader's decoded JSON against our raw decoder.
var last = doc.Events.Last(e => e.CaptureLabel.EndsWith("21:36"));
var snap = ModificationHistoryStore.LoadSnapshot(real, last.Id)!;
using var jd = JsonDocument.Parse(File.ReadAllText(official));
int compared = 0, rawMismatch = 0, labelMismatch = 0, displayMismatch = 0, missing = 0;
foreach (var f in jd.RootElement.GetProperty("fields").EnumerateArray())
{
    string variable = f.GetProperty("var").GetString() ?? "";
    int off = f.GetProperty("offset").GetInt32();
    var mine = snap.Fields.FirstOrDefault(x => x.VarName == variable && x.Offset == off);
    if (mine is null) { missing++; Console.WriteLine($"  MISSING official {variable}+0x{off:x} {f.GetProperty("label").GetString()}"); continue; }
    compared++;
    ulong raw = f.GetProperty("raw").GetUInt64();
    string lab = f.GetProperty("label").GetString() ?? "";
    string disp = f.GetProperty("decoded").GetString() ?? "";
    if (mine.Raw != raw) { rawMismatch++; Console.WriteLine($"  RAW_MISMATCH {variable}+0x{off:x} official={raw} ours={mine.Raw}"); }
    if (mine.Label != lab) { labelMismatch++; Console.WriteLine($"  LABEL_DIFF official={lab} ours={mine.Label}"); }
    if (mine.Display != disp) { displayMismatch++; Console.WriteLine($"  DISPLAY_DIFF {lab}: official={disp} ours={mine.Display}"); }
}
Console.WriteLine($"OFFICIAL_COMPARE compared={compared} missing={missing} raw_mismatch={rawMismatch} label_mismatch={labelMismatch} display_mismatch={displayMismatch}");

var again = await svc.ImportUnlockLogsAsync(captures, real);
Console.WriteLine($"REIMPORT added={again.AddedEvents.Count} skipped={again.SkippedDuplicates} total_events={again.TotalEvents} total_changes={again.TotalChanges}");
var expectedLabels = new[] { "ConfigTDP Level1 Power Limit 1" };
Console.WriteLine($"EXPECTED {expectedLabels[0]} old=60000 new=55000 present={doc.Events.SelectMany(e => e.Changes).Any(c => c.Label == expectedLabels[0] && c.OldRaw == "60000" && c.NewRaw == "55000")}");
Console.WriteLine($"FIELD_MAP hits_expected_72={snap.Fields.Count(f => f.FromFieldMap) == 72}");
return result.AddedEvents.Count == 9 && result.TotalChanges == 27 && again.AddedEvents.Count == 0 && again.SkippedDuplicates == 9
    && rawMismatch == 0 && missing == 0 && labelMismatch == 0 && displayMismatch == 0
    && snap.Fields.Count(f => f.FromFieldMap) == 72 && doc.Events.All(e => e.Warnings.Count == 0) ? 0 : 1;
