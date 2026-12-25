using System.Globalization;
using System.Text.Json.Serialization;

namespace BIOSMenuStudio.Core;

public sealed class UsbDriveInfo
{
    public string Letter { get; set; } = "";
    public string Root { get; set; } = "";
    public string Label { get; set; } = "";
    public string FileSystem { get; set; } = "";
    public int DriveType { get; set; }
    public string SerialHex { get; set; } = "";
    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public bool Removable { get; set; }
    public double TotalGib { get; set; }
    public double FreeGib { get; set; }

    [JsonIgnore] public bool IsFat32 => FileSystem.Equals("FAT32", StringComparison.OrdinalIgnoreCase);
    [JsonIgnore] public string Display => $"{Letter}  {Label ?? ""} · {FileSystem} · {FreeGib.ToString("F1", CultureInfo.InvariantCulture)} / {TotalGib.ToString("F1", CultureInfo.InvariantCulture)} GiB 可用";
    public override string ToString() => Display;
}

public enum UsbToolPresence
{
    ToolEvidence,
    Empty,
    NoToolEvidence,
    Unavailable
}

/// <summary>Read-only classification of one removable drive for original unlock-tool evidence.</summary>
public sealed class UsbToolProbeResult
{
    public UsbDriveInfo Drive { get; set; } = new();
    public UsbToolPresence Presence { get; set; } = UsbToolPresence.Unavailable;
    public int SessionCount { get; set; }
    public string EvidenceSignature { get; set; } = "";
    public string Detail { get; set; } = "";
    [JsonIgnore] public bool HasToolEvidence => Presence == UsbToolPresence.ToolEvidence;
    [JsonIgnore] public string EvidenceFolder => string.IsNullOrWhiteSpace(Drive.Root) ? Drive.Letter + "\\" : Drive.Root;
}

public sealed class UsbWriteResult
{
    public string DriveLetter { get; set; } = "";
    public string Label { get; set; } = "";
    public string FileSystem { get; set; } = "";
    public string Profile { get; set; } = "";
    public string CandidateGuid { get; set; } = "";
    public int FilesWritten { get; set; }
    public bool Formatted { get; set; }
    public bool ReplacedManaged { get; set; }
    public bool Verified { get; set; }
    public string Summary { get; set; } = "";
    public string ToolOutputTail { get; set; } = "";
}
