using Windows.Storage.Pickers;

namespace HWBootMaker.Gui;

/// <summary>Windows 11 native file picker initialized for an unpackaged WinUI 3 window.</summary>
internal static class NativeFileDialog
{
    public static async Task<string?> PickSourceFileAsync(nint ownerWindow)
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.Downloads,
            ViewMode = PickerViewMode.List
        };
        foreach (var ext in new[] { ".exe", ".zip", ".fd", ".bin", ".rom", ".cap", ".wph", ".7z", ".rar", "*" })
            picker.FileTypeFilter.Add(ext);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, ownerWindow);
        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }
}
