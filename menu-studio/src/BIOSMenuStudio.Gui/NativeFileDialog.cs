using System.Runtime.InteropServices;

namespace BIOSMenuStudio.Gui;

/// <summary>
/// Native Win32 Common Item Dialog (IFileOpenDialog). We deliberately do not use the WinRT
/// FileOpenPicker/FolderPicker broker here: when this app runs elevated with its
/// requireAdministrator manifest, those broker calls fail with UnauthorizedAccessException
/// ("Attempted to perform an unauthorized operation") before any dialog is shown.
/// </summary>
internal static class NativeFileDialog
{
    private const uint FosPickFolders = 0x00000020;
    private const uint FosForceFileSystem = 0x00000040;
    private const uint FosPathMustExist = 0x00000800;
    private const uint FosFileMustExist = 0x00001000;
    private const uint SigdnFileSysPath = 0x80058000;
    private const int ErrorCancelled = unchecked((int)0x800704C7);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct FilterSpec
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string Name;
        [MarshalAs(UnmanagedType.LPWStr)] public string Spec;
    }

    [ComImport, Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"), ClassInterface(ClassInterfaceType.None)]
    private class FileOpenDialogCoClass { }

    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
        void GetParent(out IShellItem ppsi);
        void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
        void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
        void Compare(IShellItem psi, uint hint, out int piOrder);
    }

    [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes(uint cFileTypes, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] FilterSpec[] rgFilterSpec);
        void SetFileTypeIndex(uint iFileType);
        void GetFileTypeIndex(out uint piFileType);
        void Advise(IntPtr pfde, out uint pdwCookie);
        void Unadvise(uint dwCookie);
        void SetOptions(uint fos);
        void GetOptions(out uint pfos);
        void SetDefaultFolder(IShellItem psi);
        void SetFolder(IShellItem psi);
        void GetFolder(out IShellItem ppsi);
        void GetCurrentSelection(out IShellItem ppsi);
        void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string pszName);
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);
        void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);
        void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);
        void GetResult(out IShellItem ppsi);
        void AddPlace(IShellItem psi, int fdap);
        void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);
        void Close(int hr);
        void SetClientGuid(ref Guid guid);
        void ClearClientData();
        void SetFilter(IntPtr pFilter);
        void GetResults(out IntPtr ppenum);
        void GetSelectedItems(out IntPtr ppsai);
    }

    private static readonly FilterSpec[] BiosFilters =
    {
        new() { Name = "BIOS 升级程序或固件 (*.exe;*.zip;*.bin;*.fd;*.rom;*.cap;*.wph;*.7z;*.rar;*.json)", Spec = "*.exe;*.zip;*.bin;*.fd;*.rom;*.cap;*.wph;*.7z;*.rar;*.json" },
        new() { Name = "所有文件 (*.*)", Spec = "*.*" }
    };

    public static Task<string?> PickBiosFileAsync(nint ownerWindow)
        => Task.FromResult(Pick(ownerWindow, pickFolder: false));

    public static Task<string?> PickFolderAsync(nint ownerWindow)
        => Task.FromResult(Pick(ownerWindow, pickFolder: true));

    private static string? Pick(nint ownerWindow, bool pickFolder)
    {
        IFileOpenDialog? dialog = null;
        IShellItem? item = null;
        try
        {
            // This runs on the WinUI UI thread (STA). The native modal dialog pumps its own
            // message loop and works for an elevated unpackaged desktop process.
            dialog = (IFileOpenDialog)new FileOpenDialogCoClass();
            dialog.GetOptions(out uint options);
            options |= FosForceFileSystem | FosPathMustExist | (pickFolder ? FosPickFolders : FosFileMustExist);
            dialog.SetOptions(options);
            if (pickFolder)
            {
                dialog.SetTitle("选择包含解锁工具日志的文件夹");
            }
            else
            {
                dialog.SetTitle("选择 BIOS 升级包或固件源文件");
                dialog.SetFileTypes((uint)BiosFilters.Length, BiosFilters);
                dialog.SetFileTypeIndex(1);
            }
            int hr = dialog.Show(ownerWindow);
            if (hr == ErrorCancelled) return null;
            if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            dialog.GetResult(out item);
            item.GetDisplayName(SigdnFileSysPath, out string path);
            return path;
        }
        finally
        {
            if (item is not null) Marshal.ReleaseComObject(item);
            if (dialog is not null) Marshal.ReleaseComObject(dialog);
        }
    }
}
