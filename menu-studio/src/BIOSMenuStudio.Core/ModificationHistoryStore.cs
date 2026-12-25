using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace BIOSMenuStudio.Core;

/// <summary>Managed, per-source storage for evidence copies, decoded snapshots and their change history.</summary>
public static class ModificationHistoryStore
{
    private static readonly JsonSerializerOptions ReadOpts = new()
    {
        PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip
    };
    private static readonly JsonSerializerOptions HistoryWriteOpts = new()
    {
        WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly JsonSerializerOptions SnapshotWriteOpts = new()
    {
        WriteIndented = false, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string HistoryDirectory(SourceRecord record) => Path.Combine(record.RecordDirectory, "history");
    public static string HistoryPath(SourceRecord record) => Path.Combine(HistoryDirectory(record), "unlock_history.json");
    public static string EventDirectory(SourceRecord record, string eventId) => Path.Combine(HistoryDirectory(record), "events", eventId);
    public static string SnapshotPath(SourceRecord record, string eventId) => Path.Combine(EventDirectory(record, eventId), "snapshot.json");

    public static UnlockHistoryDocument Load(SourceRecord record)
    {
        string path = HistoryPath(record);
        if (!File.Exists(path)) return new UnlockHistoryDocument { RecordId = record.Id };
        try
        {
            var doc = JsonSerializer.Deserialize<UnlockHistoryDocument>(File.ReadAllText(path, Encoding.UTF8), ReadOpts) ?? new();
            if (doc.SchemaVersion != 1) return new UnlockHistoryDocument { RecordId = record.Id };
            doc.Events ??= new(); doc.RecordId = record.Id;
            return doc;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new UnlockHistoryDocument { RecordId = record.Id };
        }
    }

    public static void Save(SourceRecord record, UnlockHistoryDocument doc)
    {
        Directory.CreateDirectory(HistoryDirectory(record));
        doc.SchemaVersion = 1; doc.RecordId = record.Id; doc.UpdatedUtc = DateTimeOffset.UtcNow.ToString("O");
        string path = HistoryPath(record), tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(doc, HistoryWriteOpts), new UTF8Encoding(false));
        File.Move(tmp, path, true);
    }

    public static void SaveSnapshot(SourceRecord record, string eventId, BiosSnapshotData snapshot)
    {
        string path = SnapshotPath(record, eventId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(snapshot, SnapshotWriteOpts), new UTF8Encoding(false));
        File.Move(tmp, path, true);
    }

    public static BiosSnapshotData? LoadSnapshot(SourceRecord record, string eventId)
    {
        string path = SnapshotPath(record, eventId);
        if (!File.Exists(path)) return null;
        try { return JsonSerializer.Deserialize<BiosSnapshotData>(File.ReadAllText(path, Encoding.UTF8), ReadOpts); }
        catch (Exception ex) when (ex is JsonException or IOException) { return null; }
    }
}
