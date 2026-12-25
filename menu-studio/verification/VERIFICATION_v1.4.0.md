# BIOS Menu Studio v1.4.0 — 界面精简与Windows 11单文件版

## 界面行为调整

- **删除独立源台账区域**：侧栏底部不再有“独立源台账”标题、工作区路径、复制工作区路径等条目；仅保留一个紧凑的“使用引导”按钮。`WorkspacePathText`、`OpenWorkspaceButton`及其XAML/代码引用全部移除。
- **使用引导对应开始页**：`GuideButton_Click`直接调用`ShowGuidePanel()`，无论是否已有解析源都显示开始页；不再触发源库定位或高亮。开始页底部“已有源文件，直接进入源文件库”保留定位/短暂高亮行为；首次启动自动进入开始页的逻辑不变。
- **标题栏精简**：删除 `REAL HII / IFR` 徽标，保留应用图标、`BIOS MENU STUDIO`、分隔线与“固件菜单结构浏览器”；页脚只保留版本`BIOS MENU STUDIO v1.4.0`。
- 其他界面、日志记录、历史定位、U盘制作、原生选择器保持。

最终代码的非管理员asInvoker测试副本（仅用于自动化）真实源诊断退出码0、无错误日志：

```text
SIDEBAR_GUIDE_OPENS_START_PAGE guide_visible=True highlighted=0 ready=2 selected=HookeG_BIOS_P02-02W-0S3_1.15.exe stayed_on_source=True generator_was_visible=True generator_visible=False guide_completed=True sidebar_footer_uses_guide_button=使用引导
CAPTURE 11-start-page.png 2520x1584
GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=dismiss_button guide_visible=False highlighted=2 ready=2 selected=HookeG_BIOS_P02-02W-0S3_1.15.exe selected_highlighted=True guide_completed=True
CAPTURE 12-library-highlight.png 2520x1584
GUIDE_DISMISS_HIGHLIGHT_PULSE_FINISHED highlighted_after=0 guide_visible=False status=源文件库就绪 · 已有 2 个解析源
DIAGNOSTICS_OK
```

全新虚拟源同样通过：首启开始页、Performance模拟保存、6/6页签同一行、通知、使用引导`guide_visible=True highlighted=0`、开始页直接进入虚拟源并高亮后清零、删除受管记录，退出码0，无错误日志。截图`11-start-page.png`可见标题栏无REAL HII/IFR、侧栏底只有使用引导；`05-real-main.png`可见无独立源台账/路径；`12-library-highlight.png`验证开始页的直接进入仍高亮。最终截图18张（`00`–`17`，11、12为新名称）。

## 单文件交付结构

`release\BIOSMenuStudio_v1.4.0\`只包含一个文件：

```text
BIOSMenuStudio.exe  107,312,128 bytes
SHA-256 580423904E3ED8FEAB61BB3F1E57828BC098457E4C400C6BD3698E4A4861EC8E
```

同目录没有DLL/PRI/XBF/引擎文件或子目录；`release\BIOSMenuStudio_v1.4.0.sha256`仅是可选的校验文本。源码在`src\BIOSMenuStudio.Launcher`，`build_release.ps1`发布完整WinUI运行时后调用`build_singlefile.ps1`封装。

### 启动器工作方式

外层是用Windows内置.NET Framework 4.x编译器构建的x64原生PE启动器（图标/app manifest/版本资源齐备），通过`/resource`内嵌zip负载：

```text
payload_zip_bytes=107,287,022
payload_zip_sha256=fb1a0f84d4cf6a8b716ea6966fa7d24a6d9613df5225f06bec96d467c06fc353
inner runtime publish: 512 files, 227.6 MiB
inner BIOSMenuStudio.exe SHA-256 F59154D42B836E81EEA1C3C83F4154D4A105B34F1C0E245489D7185559CCC8F6
```

1. 外层清单是`asInvoker`，先通过`ntdll!RtlGetVersion`读取真实系统内部版本。这样Windows 10不会先弹UAC再提示。
2. **Windows 10（build<22000）**：只显示原生MessageBox，标题“BIOS Menu Studio · 需要补充 .NET 环境”，内容说明此单文件版需要Windows 11及对应.NET 8 Desktop Runtime / Windows App Runtime，请补充环境后再运行；本次仅提示，不启动。返回退出码86。在提取任何文件、提权、启动程序之前返回。
3. **Windows 11**：外层启动器以`runas`重新启动自身`--elevated-run`，只请求一次UAC。用户取消时静默退出，不启动主程序。
4. 提权实例读取嵌入资源、验证整包SHA-256，检查`%ProgramFiles%\BIOSMenu Studio\Runtime\v1.4.0`缓存。缓存不完整或内部EXE哈希不符则重建：解压到临时目录，阻止路径穿越，核对内部`BIOSMenuStudio.exe`哈希后原子移动到受保护Program Files目录并写入`.payload.sha256`标记。低权限用户不能篡改提权运行目录。
5. 提权实例用继承的管理员令牌启动内部WinUI `BIOSMenuStudio.exe`（其清单仍为`requireAdministrator`，不会二次UAC）；外层进程退出。后续启动验证标记和内层EXE哈希后直接复用缓存（约百毫秒）。
6. 内层WinUI应用、菜单Core、U盘写入引擎、原生IFileOpenDialog选择器、日志历史和所有旧功能原样在内嵌负载中；完整运行时自包含，Windows 11不需要预装.NET或Windows App Runtime。

### 清单核验

`mt.exe`实际提取：

- 外层最终EXE：`asInvoker=True`、`requireAdministrator=False`；FileVersion `1.4.0.0`、ProductVersion `1.4.0-single-file-win11`。
- 内嵌/发布的BIOSMenuStudio.exe：`requireAdministrator=True`、`asInvoker=False`，FileVersion `1.4.0.0`。

证据：`release_v140_launcher_manifest.xml`、`release_v140_inner_manifest.xml`、`release_v140_singlefile_test.txt`、`release_v140_singlefile_build.txt`。

## 单文件实测

当前自动化会话是标准普通用户、系统为Windows 11。使用同一`Launcher.cs`源码加`LAUNCHER_TEST`条件编译出测试副本（不属于发布物，不嵌入最终EXE）验证内部逻辑：

```text
win10_simulated_build=19045
win10_policy_exit_code=86（仅提示分支；无提取目录、无重启自身、无程序启动）

win11_actual_payload_extract_exit=0 wall_seconds=1.7
extracted_files=513 (512 runtime files + .payload.sha256 marker)
extracted_file_set_matches_publish=True
BIOSMenuStudio.exe matches_publish=True
BIOSMenuStudio.dll matches_publish=True
BIOSMenuStudio.pri matches_publish=True
BIOSMenuStudio.Core.dll matches_publish=True
engine\BIOSMenuCore.exe matches_publish=True
engine\HWBootMaker.exe matches_publish=True

second_run_cache_reuse_exit=0 wall_ms=140
extracted_files_still=513
```

测试实际读取嵌入资源并核对负载SHA-256、解压全部512文件到标准用户可写测试目录，逐一核对文件集合和关键二进制哈希；第二次运行走缓存校验快速返回。Windows 10模拟分支在提取前返回86，`Program Files`运行目录未被创建。

**验证边界**：自动化会话不是管理员，无法批准外层Windows 11分支的交互式UAC，因此没有在真实`Program Files`执行提权提取，也没有在Windows 10机器上实际显示MessageBox。生产外层/内层清单、真实OS分支、内嵌负载提取与缓存逻辑均已核验；最终一次“双击→UAC→运行”需要用户在Windows 11确认。代码没有绕过UAC或添加自动提权后门。

## 旧功能回归

- asInvoker测试副本: 日志历史9批27项、应用内证据查看/关闭、历史定位55000、Full9/SREP6生成、U盘区识别E:及非管理员权限禁用、格式化警告均保持；真实输出独立SHA-256重算9/9、6/6匹配，无错误日志。
- 原生文件/文件夹选择器探针结果仍为`NATIVE_PICKER_BOTH_OK=True`（上一版验证，v1.4内层仍为同一实现）。
- 构建日志`rebuild_v1.4.0.txt`、`release_v140_singlefile_build.txt`，诊断`release_v140_real_diagnostics.txt`、`release_v140_virtual_diagnostics.txt`、`release_v140_virtual_ledger.json`。
