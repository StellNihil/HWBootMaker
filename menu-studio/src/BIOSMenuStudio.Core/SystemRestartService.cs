using System.Diagnostics;
using System.Globalization;

namespace BIOSMenuStudio.Core;

/// <summary>
/// Schedules a Windows restart only after an explicit user confirmation. The command arguments are
/// built here so automated checks can verify them without actually rebooting the test machine.
/// </summary>
public static class SystemRestartService
{
    public const int DelaySeconds = 3;

    public static string ShutdownExecutable => Path.Combine(Environment.SystemDirectory, "shutdown.exe");

    public static List<string> BuildRestartArguments() => new()
    {
        "/r", "/t", DelaySeconds.ToString(CultureInfo.InvariantCulture),
        "/d", "p:4:1",
        "/c", "BIOS Menu Studio: Tool USB is ready. Restarting. At startup press F12 for Boot Manager and select the USB drive."
    };

    public static string DescribeRestartPlan() => ShutdownExecutable + " " + string.Join(" ", BuildRestartArguments().Select(a => a.Any(char.IsWhiteSpace) ? "\"" + a + "\"" : a));

    public static void RequestRestart()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("立即重启仅支持 Windows。");
        var psi = new ProcessStartInfo
        {
            FileName = ShutdownExecutable, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(ShutdownExecutable)!
        };
        foreach (var arg in BuildRestartArguments()) psi.ArgumentList.Add(arg);
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Windows 未能启动重启命令。");
        if (process.WaitForExit(5000) && process.ExitCode != 0)
            throw new InvalidOperationException($"Windows 重启命令返回退出码 {process.ExitCode}，未能安排重启。请手动重启并开机时连续按 F12。");
    }
}
