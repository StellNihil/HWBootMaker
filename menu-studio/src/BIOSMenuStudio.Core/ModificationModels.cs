using System.Text.Json.Serialization;

namespace BIOSMenuStudio.Core;

/// <summary>Persistent per-firmware log analysis history. Stored under the source record, never in the firmware.</summary>
public sealed class UnlockHistoryDocument
{
    public int SchemaVersion { get; set; } = 1;
    public string RecordId { get; set; } = "";
    public string UpdatedUtc { get; set; } = "";
    public List<UnlockHistoryEvent> Events { get; set; } = new();
}

public sealed class UnlockHistoryEvent
{
    public string Id { get; set; } = "";
    public string Fingerprint { get; set; } = "";
    public string ImportedUtc { get; set; } = "";
    /// <summary>Capture time inferred from the archive folder name or file times; display only, never used to write the BIOS.</summary>
    public string CapturedAt { get; set; } = "";
    public string CaptureLabel { get; set; } = "";
    public string SourceFolder { get; set; } = "";
    public string EvidenceDirectory { get; set; } = "";
    public List<UnlockEvidenceFile> EvidenceFiles { get; set; } = new();

    public string FirmwareVersion { get; set; } = "";
    public string FirmwareRevisionRaw { get; set; } = "";
    public string MatchReason { get; set; } = "";
    public string KitToolVersion { get; set; } = "";
    public string KitInputName { get; set; } = "";
    public string KitInputSha256 { get; set; } = "";
    public string KitCandidateGuid { get; set; } = "";
    public string KitProfile { get; set; } = "";

    public bool HasSrepLog { get; set; }
    public string SrepVersion { get; set; } = "";
    public bool RuntimeUnlockApplied { get; set; }
    public string UnlockSummary { get; set; } = "";
    public List<string> RuntimePatches { get; set; } = new();
    public bool HasLauncherLog { get; set; }
    public string LauncherVersion { get; set; } = "";
    public string LaunchFlow { get; set; } = "";
    public string LaunchSummary { get; set; } = "";
    public List<string> LogHighlights { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    public bool HasStateSnapshot { get; set; }
    public string StateStatus { get; set; } = "";
    public string StateSourceKind { get; set; } = "";
    public string StateSourceName { get; set; } = "";
    public string StateMode { get; set; } = "";
    public string StateReaderVersion { get; set; } = "";
    public string StateReaderSummary { get; set; } = "";
    public string SnapshotSha256 { get; set; } = "";
    public int VariableCount { get; set; }
    public int TotalVariableCount { get; set; }
    public int DecodedFieldCount { get; set; }
    public int MappedMenuFieldCount { get; set; }
    public int FieldMapHitCount { get; set; }

    public string PreviousSnapshotEventId { get; set; } = "";
    public string PreviousCaptureLabel { get; set; } = "";
    public bool IsBaselineSnapshot { get; set; }
    public List<ModificationChange> Changes { get; set; } = new();
    public int RawChangedVariableCount { get; set; }
    public List<string> RawChangedVariables { get; set; } = new();
}

public sealed class UnlockEvidenceFile
{
    public string RelativePath { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";
}

/// <summary>One menu-mapped state transition between two chronological captures of the same firmware source.</summary>
public sealed class ModificationChange
{
    public string Key { get; set; } = "";
    public string VarName { get; set; } = "";
    public string VarGuid { get; set; } = "";
    public string VarStoreId { get; set; } = "";
    public int Offset { get; set; }
    public string OffsetHex { get; set; } = "";
    public int SizeBits { get; set; }
    public string Kind { get; set; } = "";
    public string QuestionId { get; set; } = "";
    public string Label { get; set; } = "";
    public string Category { get; set; } = "";
    public string CatalogPrompt { get; set; } = "";
    public string FormSetGuid { get; set; } = "";
    public string FormSetTitle { get; set; } = "";
    public bool HiddenFormSet { get; set; }
    public string FormId { get; set; } = "";
    public string FormTitle { get; set; } = "";
    public string MenuPath { get; set; } = "";
    public string OldRaw { get; set; } = "";
    public string NewRaw { get; set; } = "";
    public string OldDisplay { get; set; } = "";
    public string NewDisplay { get; set; } = "";
    public string OldHex { get; set; } = "";
    public string NewHex { get; set; } = "";
    public string PreviousObservedAt { get; set; } = "";
    public string ObservedAt { get; set; } = "";
}

/// <summary>Raw variables plus decoded/menu-mapped values for one capture. Kept with the history for later re-comparison.</summary>
public sealed class BiosSnapshotData
{
    public int SchemaVersion { get; set; } = 1;
    public string CapturedAt { get; set; } = "";
    public string FirmwareRevisionRaw { get; set; } = "";
    public string SourceKind { get; set; } = "";
    public string SourceName { get; set; } = "";
    public List<BiosVariable> Variables { get; set; } = new();
    public List<BiosStateField> Fields { get; set; } = new();
}

public sealed class BiosVariable
{
    public string Name { get; set; } = "";
    public string Guid { get; set; } = "";
    public string Status { get; set; } = "";
    public string Attributes { get; set; } = "";
    public int Size { get; set; }
    public string Sha256 { get; set; } = "";
    public byte[] Data { get; set; } = Array.Empty<byte>();
}

public sealed class BiosStateField
{
    public string Key { get; set; } = "";
    public string VarName { get; set; } = "";
    public string VarGuid { get; set; } = "";
    public string VarStoreId { get; set; } = "";
    public int Offset { get; set; }
    public string OffsetHex { get; set; } = "";
    public int SizeBits { get; set; }
    public string Kind { get; set; } = "";
    public string QuestionId { get; set; } = "";
    public string Label { get; set; } = "";
    public string CatalogPrompt { get; set; } = "";
    public string Category { get; set; } = "";
    public string UnitHint { get; set; } = "";
    public string FormSetGuid { get; set; } = "";
    public string FormSetTitle { get; set; } = "";
    public bool HiddenFormSet { get; set; }
    public string FormId { get; set; } = "";
    public string FormTitle { get; set; } = "";
    public string MenuPath { get; set; } = "";
    public bool MappedToMenu { get; set; }
    public bool FromFieldMap { get; set; }
    public ulong Raw { get; set; }
    public string RawHex { get; set; } = "";
    public string Display { get; set; } = "";
    /// <summary>IFR default raw value when the menu declares one. Null means no explicit default (not comparable).</summary>
    public bool HasDefault { get; set; }
    public ulong? DefaultRaw { get; set; }
    public string DefaultDisplay { get; set; } = "";
    public bool MatchesDefault { get; set; }
}

public sealed class UnlockLogImportResult
{
    public SourceRecord? PrimaryRecord { get; set; }
    public List<SourceRecord> TargetRecords { get; set; } = new();
    public List<UnlockHistoryEvent> AddedEvents { get; set; } = new();
    public int SkippedDuplicates { get; set; }
    public int TotalEvents { get; set; }
    public int TotalChanges { get; set; }
    public List<string> Warnings { get; set; } = new();
}

internal sealed class UnlockSessionEvidence
{
    public string DirectoryPath { get; set; } = "";
    public string DirectoryName { get; set; } = "";
    public DateTimeOffset CapturedAt { get; set; }
    public string CaptureLabel { get; set; } = "";
    public string Fingerprint { get; set; } = "";
    public List<(string FullPath, string RelativePath)> Files { get; set; } = new();
    public string? PakPath { get; set; }
    public string? RawStateDir { get; set; }
    public string? DecodedJsonPath { get; set; }
    public string? SrepLogPath { get; set; }
    public string? KitPath { get; set; }
    public List<string> LauncherLogPaths { get; set; } = new();
    public string FirmwareRevisionRaw { get; set; } = "";
    public string FirmwareVersion { get; set; } = "";
}

internal sealed class BiosStatePakData
{
    public int EntryCount { get; set; }
    public uint PayloadCrc32 { get; set; }
    public bool CrcVerified { get; set; }
    public string Mode { get; set; } = "";
    public Dictionary<string, byte[]> Files { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Warnings { get; set; } = new();
}

internal sealed class StateFieldMapDocument
{
    [JsonPropertyName("fields")] public List<StateFieldMapEntry> Fields { get; set; } = new();
}

internal sealed class StateFieldMapEntry
{
    [JsonPropertyName("var")] public string Var { get; set; } = "";
    [JsonPropertyName("var_guid")] public string VarGuid { get; set; } = "";
    [JsonPropertyName("varstore_id")] public string VarStoreId { get; set; } = "";
    [JsonPropertyName("offset")] public int Offset { get; set; }
    [JsonPropertyName("offset_hex")] public string OffsetHex { get; set; } = "";
    [JsonPropertyName("size_bits")] public int SizeBits { get; set; }
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("question_id")] public string QuestionId { get; set; } = "";
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("unit_hint")] public string UnitHint { get; set; } = "";
    [JsonPropertyName("options")] public List<StateFieldMapOption> Options { get; set; } = new();
}

internal sealed class StateFieldMapOption
{
    [JsonPropertyName("label")] public string Label { get; set; } = "";
    [JsonPropertyName("value")] public long Value { get; set; }
}
