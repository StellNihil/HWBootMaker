using System.Runtime.InteropServices;
using BIOSMenuStudio.Gui;

internal static class Program
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindWindowW(string? className, string windowTitle);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    private const uint WmClose = 0x0010;

    private static bool Exercise(string title, bool folder)
    {
        bool seen = false;
        var closer = Task.Run(async () =>
        {
            for (int i = 0; i < 80; i++)
            {
                IntPtr h = FindWindowW("#32770", title);
                if (h != IntPtr.Zero && IsWindowVisible(h))
                {
                    seen = true;
                    await Task.Delay(250);
                    PostMessageW(h, WmClose, IntPtr.Zero, IntPtr.Zero);
                    return;
                }
                await Task.Delay(100);
            }
        });
        string? result = folder ? NativeFileDialog.PickFolderAsync(IntPtr.Zero).GetAwaiter().GetResult()
                                : NativeFileDialog.PickBiosFileAsync(IntPtr.Zero).GetAwaiter().GetResult();
        if (!closer.Wait(3000)) throw new TimeoutException("closer did not finish");
        Console.WriteLine($"NATIVE_PICKER {(folder ? "folder" : "file")} dialog_seen={seen} returned_null_after_cancel={result is null}");
        return seen && result is null;
    }

    [STAThread]
    private static int Main()
    {
        try
        {
            bool a = Exercise("选择 BIOS 升级包或固件源文件", folder: false);
            bool b = Exercise("选择包含解锁工具日志的文件夹", folder: true);
            Console.WriteLine($"NATIVE_PICKER_BOTH_OK={a && b}");
            return a && b ? 0 : 1;
        }
        catch (Exception ex) { Console.WriteLine("NATIVE_PICKER_ERROR=" + ex); return 1; }
    }
}
