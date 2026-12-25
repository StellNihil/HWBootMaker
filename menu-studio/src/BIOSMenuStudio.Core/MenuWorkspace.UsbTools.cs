using System.Security.Cryptography;
using System.Text;

namespace BIOSMenuStudio.Core;

public sealed partial class MenuWorkspaceService
{
    private static readonly string[] UsbSystemEntries = { "System Volume Information", "$RECYCLE.BIN", "found.000" };

    /// <summary>Enumerate real removable drives and classify each without writing or altering any file on it.</summary>
    public async Task<List<UsbToolProbeResult>> ProbeRemovableToolDrivesAsync(CancellationToken ct = default)
    {
        var drives = await ListUsbDrivesAsync(ct);
        ct.ThrowIfCancellationRequested();
        return drives.Select(ProbeRemovableToolDrive).ToList();
    }

    /// <summary>
    /// Pure per-drive probe shared by the UI and tests. Recognition uses the exact same log/state evidence
    /// rules as ImportUnlockLogsAsync; a generated kit alone (HWBOOT_KIT.json + EFI files) is not runtime evidence.
    /// </summary>
    public static UsbToolProbeResult ProbeRemovableToolDrive(UsbDriveInfo drive)
    {
        string root = string.IsNullOrWhiteSpace(drive.Root) ? drive.Letter + "\\" : drive.Root;
        var result = new UsbToolProbeResult { Drive = drive };
        if (!Directory.Exists(root))
        {
            result.Presence = UsbToolPresence.Unavailable;
            result.Detail = "可移动盘根目录当前不可读取。";
            return result;
        }
        try
        {
            bool hasOnlySystemEntries = true;
            foreach (var entry in Directory.EnumerateFileSystemEntries(root))
            {
                string name = Path.GetFileName(entry.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (name.StartsWith('.') || UsbSystemEntries.Any(s => s.Equals(name, StringComparison.OrdinalIgnoreCase))) continue;
                hasOnlySystemEntries = false;
                break;
            }
            if (hasOnlySystemEntries)
            {
                result.Presence = UsbToolPresence.Empty;
                result.Detail = "可移动盘为空，未发现解锁工具日志。";
                return result;
            }
            if (!UnlockLogAnalyzer.TryDiscoverSessions(root, out var sessions, out string error))
            {
                result.Presence = UsbToolPresence.NoToolEvidence;
                result.Detail = "未发现解锁工具日志（无 SREP.log / TOOLDIAG / TOOLAUTO / BIOSSTATE 证据）。";
                return result;
            }
            result.Presence = UsbToolPresence.ToolEvidence;
            result.SessionCount = sessions.Count;
            result.Detail = $"发现 {sessions.Count} 个解锁/状态采集批次。";
            string fingerprintList = string.Join("|", sessions.Select(s => s.Fingerprint).OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
            result.EvidenceSignature = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprintList)));
            return result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException)
        {
            result.Presence = UsbToolPresence.Unavailable;
            result.Detail = "无法读取可移动盘：" + ex.Message;
            return result;
        }
    }
}
