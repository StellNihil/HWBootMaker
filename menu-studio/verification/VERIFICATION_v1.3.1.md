# BIOS Menu Studio v1.3.1 — 提权后文件选择失败修复

## 手动启动现场

用户手动以v1.3.0 Release启动（进程PID 8432，启动时间2026-12-26 00:04:25，窗口标题“BIOS Menu Studio · 固件菜单结构浏览器”，Responding=True，主窗口正常显示）。只读截图观察到的现场：

- 应用正常到达首次使用引导页，底部状态“菜单引擎就绪 · BIOSMenuCore.exe · 本地静态读取”，页脚v1.3.0；说明UAC提权、WinUI启动、Core加载均已成功。
- 点击导入后居中弹出标题“无法选择 BIOS 源文件”，内容为 **`Attempted to perform an unauthorized operation.`**，按钮“知道了”。
- 尚未进入固件解析/U盘页面，也未见工作区或 `bms-gui-errors.log` 写入；错误在载入任何BIOS之前。
- 该手动进程属于高完整性令牌；CUA只允许截图，不允许无障碍读取/输入，因此没有操作或关闭用户窗口。

`MainWindow.ImportButton_Click/GuideImportButton_Click` 在调用 `NativeFileDialog.PickBiosFileAsync` 后捕获到 `UnauthorizedAccessException` 并显示上述对话框。v1.3.0的 `NativeFileDialog` 使用WinRT `Windows.Storage.Pickers.FileOpenPicker/FolderPicker` 与 `InitializeWithWindow`。在 `requireAdministrator` 的非打包桌面进程中，该WinRT代理选择器会在显示前被拒绝（`0x80070005`形态的“未授权操作”），不是U盘、工作区或用户取消导致的。

## v1.3.1修复

`src\BIOSMenuStudio.Gui\NativeFileDialog.cs` 全部重写为原生Win32 Common Item Dialog COM：

- `[ComImport] FileOpenDialogCoClass` / `IFileOpenDialog` / `IShellItem`，在WinUI STA UI线程直接调用 `IFileOpenDialog.Show(ownerHwnd)`。模态对话框由当前(已提权)进程直接承载，不再经过会拒绝提权的WinRT Picker代理。
- 文件选择：`FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST | FOS_FILEMUSTEXIST`，原生过滤器为BIOS升级程序/固件（exe/zip/bin/fd/rom/cap/wph/7z/rar/json）与所有文件；标题“选择 BIOS 升级包或固件源文件”。
- 文件夹选择（导入日志证据）：追加 `FOS_PICKFOLDERS`，标题“选择包含解锁工具日志的文件夹”。
- `Show` 返回 `0x800704C7`（用户取消）时返回null，正常选择后从 `IShellItem.GetDisplayName(SIGDN_FILESYSPATH)` 取完整路径；其他HRESULT正常抛给现有错误对话框。COM对象均释放。
- `rg`/源码确认 `Windows.Storage.Pickers`、`FileOpenPicker`、`FolderPicker` 已不在GUI选择器实现中；仍保留 `requireAdministrator` 清单与应用内U盘功能。

## Release身份

```text
BIOSMenuStudio.exe          293,376 bytes  21E37764DD3B1934C779012D3996F778AFBFE53E3B1E51DC2F67ED0E533F45A8
BIOSMenuStudio.dll          336,896 bytes  6537F80DC3A391868309D12336A3E541E9E4F443311D9B43A5C0F663794BB179
BIOSMenuStudio.pri        1,382,064 bytes  F56FD71BC390AA577D1F7A20F3F9A1AB6EC762C018DCBF533A62013088FD32C7
BIOSMenuStudio.Core.dll     239,104 bytes  1D37D1CAE468E3AB288C123C2EFC92A5045548B6ABB7AE6E7610AFC73E6D98D4
engine\BIOSMenuCore.exe   9,929,068 bytes  5A7522623E792FE281A64403B9E337A6E4CB0FEB33C5ED12B83FECDFA39E98B5
engine\HWBootMaker.exe    9,942,999 bytes  2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

GUI版本 `1.3.1.0` / `1.3.1-elevated-native-pickers`。构建日志 `rebuild_v1.3.1.txt`。用 `mt.exe` 从最终Release EXE实际提取清单：

```text
release_manifest_requireAdministrator=True
release_manifest_asInvoker=False
trustInfo: requestedExecutionLevel level="requireAdministrator" uiAccess="false"
```

因此v1.3.0启动提权并未被撤销。

## 原生选择器实测

当前自动化会话是标准普通用户，无法代替Release UAC确认。使用链接同一 `NativeFileDialog.cs` 源码的STA探针在标准用户上下文实际创建并显示两个原生对话框，再用窗口消息取消自己打开的探针窗口（不操作用户窗口）：

```text
NATIVE_PICKER file dialog_seen=True returned_null_after_cancel=True
NATIVE_PICKER folder dialog_seen=True returned_null_after_cancel=True
NATIVE_PICKER_BOTH_OK=True
```

说明COM接口定义/vtable、STA调用、两个标题/选项/过滤器设置、模态Show、取消HRESULT归一化、对象释放均实际可运行，不是仅编译通过。证据 `release_v131_native_picker_probe.txt`、`release_v131_uac_picker_check.txt`。

**验证边界**：此自动化环境不能批准交互式UAC，也不能在读权限下操作已提权的用户进程，所以“Elevated v1.3.1中实际选到文件”的最终点击需要用户手动确认。选择器由WinRT代理改为进程内Win32 COM，正是针对现场v1.3.0提权进程在显示前的UnauthorizedAccessException；无法在本会话中用管理员令牌重放。

## 回归

最终v1.3.1代码的非管理员asInvoker测试副本（仅用于自动化，不是发布EXE清单）真实源诊断退出码0、无错误日志：9批日志历史、应用内证据查看器打开/关闭、定位历史值55000、Full 9文件/SREP6文件生成、U盘区域识别E: FAT32并在非管理员时禁用写入、格式化警告均保持正常。真实输出独立重算SHA-256：Full 9/9、SREP 6/6匹配。

全新虚拟源退出码0、无错误日志：首启引导、模拟Performance保存、右下通知、页签同一行、引导高亮、删除受管记录全部通过。最终截图18张已更新为v1.3.1页脚。证据：`release_v131_nonadmin_ui_diagnostics.txt`、`release_v131_virtual_diagnostics.txt`、`release_v131_virtual_ledger.json`。
