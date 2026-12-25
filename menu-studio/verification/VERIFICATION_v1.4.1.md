# BIOS Menu Studio v1.4.1 — 干净单文件 + EXE旁统一便携数据目录

## 对v1.4.0的纠正

v1.4.0把首次提取的运行时放到`%ProgramFiles%\BIOSMenu Studio\Runtime\v1.4.0`，主程序默认工作区仍回退`%LOCALAPPDATA%\HWBootMaker\MenuStudio`。这不符合“本体干净单文件、所有持久数据同目录留存”的要求。v1.4.1改为：

- 分发物仍是**一个干净的 `BIOSMenuStudio.exe`**，不附带DLL、PRI、XBF、Runtime目录或安装器。
- 首次运行只在该EXE同目录创建唯一文件夹`BIOSMenuStudio_Data`；其下`Runtime\v1.4.1`是运行时缓存，`Workspace`是所有持久数据。
- 不写`Program Files`、不写`LocalAppData`，不在系统盘建立固定缓存或工作区。不可写目录不会偷偷退回系统盘，而是明确提示把单文件放到可写文件夹。

本机检查：用户反馈前系统盘`C:\Program Files\BIOSMenu Studio`、`%LOCALAPPDATA%\HWBootMaker\MenuStudio`均不存在；未需要迁移旧数据。

## 布局

```text
<用户选择的任意文件夹>\
  BIOSMenuStudio.exe                 ← 唯一分发文件（首次启动前目录可只有它）
  BIOSMenuStudio_Data\               ← 首次运行后自动创建的唯一持久目录
    Runtime\v1.4.1\                  ← 内嵌负载解出的完整WinUI运行时缓存（512文件）
      .payload.sha256
    Workspace\                       ← 原固件快照、解析菜单、EFI/配置、历史、模拟状态等
      sources\<recordId>\source\     原固件快照
      sources\<recordId>\artifacts\  解析目录/候选/IFR
      sources\<recordId>\outputs\    生成的EFI/配置/清单
      sources\<recordId>\history\    日志证据副本/解码状态/修改时间线
      sources\<recordId>\kitwork\    冻结生成引擎工作目录
      runtime-temp\                  引擎临时文件
      library.json                   独立源台账与模拟状态
```

`Workspace`中的`source`是原始固件的受管快照；`history\events\...\evidence`是原解锁/状态日志/PAK或原始变量的受管副本；`history\...\snapshot.json`是解码快照；`unlock_history.json`是修改记录。删除/移动单文件时这些数据不会被偷移到别处；备份/迁移请保留整个`BIOSMenuStudio_Data`。`Runtime`可删除，下一次从单EXE重建，不影响`Workspace`历史。

## 启动方式与性能

外层仍是x64原生.NET Framework 4.x小启动器，内嵌压缩且SHA-256校验过的完整WinUI运行时。

1. `RtlGetVersion`判断真实系统内部版本。**Windows 10（<22000）**：只显示“需要补充 .NET 环境”的原生提示，返回86；不创建`BIOSMenuStudio_Data`、不提取、不请求UAC、不启动主程序。
2. **Windows 11**：先以当前普通权限把内嵌负载解到EXE旁的`BIOSMenuStudio_Data\Runtime\v1.4.1`并校验内部EXE哈希；该阶段不需要管理员，不写系统盘。再创建EXE旁的`BIOSMenuStudio_Data\Workspace`。
3. 通过一次`runas` UAC直接启动本地缓存中的`Runtime\v1.4.1\BIOSMenuStudio.exe`，传入`--workspace "<单文件目录>\BIOSMenuStudio_Data\Workspace"`。内层清单仍为`requireAdministrator`，继承提权令牌不会二次UAC。外层随即退出。
4. 后续启动只需验证标记/EXE哈希并复用缓存。本机实测二次准备约**168ms**，不再每次解压228MiB，也不依赖系统盘缓存。

**首次冷启动仍有的一次性成本**：内嵌107MB压缩负载解压到513文件。最终测试副本冷启动准备实测约12.3秒，其他轮次约1.7–5.1秒，波动明显受Defender实时扫描影响；这段只发生在新位置首次运行/缓存被清除时。第二次启动准备168ms，之后只剩UAC与主程序正常加载。首次不是“每次重装运行时”，也不会写系统盘。

主程序`ResolveWorkspaceCandidates`已删除`LocalAppData`默认项；优先级为显式`--workspace`、环境变量`BIOSMENU_WORKSPACE`、最后程序自身旁的`Workspace`。正式单文件由启动器明确传相邻`BIOSMenuStudio_Data\Workspace`。

## Release身份与清单

```text
最终单文件：release\BIOSMenuStudio_v1.4.1\BIOSMenuStudio.exe   （目录内唯一文件）
  107,313,152 bytes
  SHA-256 E683B0661F02778DDDD0A86C31F3776FFA8B2AD58EA70205420C4F8F6358719D
  FileVersion 1.4.1.0 / ProductVersion 1.4.1-portable-single-file-win11

内嵌运行时版本 v1.4.1：
  BIOSMenuStudio.exe   293,376 bytes  88B4922D3460B3985668D5EA1B0E5F6263439D4AF404312E6B5CCBCD40A69A0D
  BIOSMenuStudio.dll   334,336 bytes  5F260812F484B4489E8A5B0C6F056531CEC5F023EC25A36A638E52B33DC44CDE
  BIOSMenuStudio.pri 1,381,600 bytes  22642C986202B3411917D4F9AAAB50BD1E14B2676F878F547CD616ACE79F8604
  payload zip 107,287,404 bytes  SHA-256 56058d87a58634d0d32e726fc5fcad82697a675a66293c15f675bb21238a20d2
```

`scripts`：`build_release.ps1`先发布WinUI运行时，再调用`build_singlefile.ps1 -Version 1.4.1`封装；最终`build\singlefile`负载与内层发布目录一致。

`mt.exe`实际提取最终外层EXE清单：`asInvoker=True`、`requireAdministrator=False`；内层`requireAdministrator=True`、`asInvoker=False`。外层保留asInvoker只为在Windows 10上先提示而不先弹UAC；Windows 11抛一次明确UAC给内层管理员进程。证据：`release_v141_launcher_manifest.xml`、`release_v141_inner_manifest.xml`、`release_v141_portable_singlefile_test.txt`、`release_v140_launcher_manifest.xml`等构建产物说明。

## 实测

当前自动化会话是标准普通用户、系统Windows 11。用同一`Launcher.cs`源码加`LAUNCHER_TEST`编译测试副本（不嵌入最终发布EXE）验证全部非交互路径：

```text
outer_exe_bytes=107313152
outer_exe_sha256=E683B0661F02778DDDD0A86C31F3776FFA8B2AD58EA70205420C4F8F6358719D
outer_manifest_asInvoker=True outer_manifest_requireAdministrator=False
inner_manifest_requireAdministrator=True inner_manifest_asInvoker=False

win10_simulated_build=19045
win10_policy_exit_code=86
adjacent_BIOSMenuStudio_Data_after_win10=False

first_prepare_exit=0  （冷启动约12.3秒，一次性）
extracted_runtime_version=v1.4.1
extracted_runtime_files=513 (512 runtime + marker)
extracted_all_key_binary_hashes_match_publish=True
adjacent_data_top_entries=Runtime, Workspace
workspace_created_adjacent=True
second_prepare_cache_exit=0 wall_ms=168
second_prepare_runtime_files_still=513
program_files_BIOSMenuStudio_exists=False
localappdata_HWBootMaker_MenuStudio_exists=False
```

另外把最终GUI的asInvoker调试副本复制到独立测试目录、**不传`--workspace`**启动，确认它只在程序同目录创建`Workspace\library.json`（1条虚拟演示记录、guideCompleted=True），`%LOCALAPPDATA%\HWBootMaker\MenuStudio`仍不存在。正式启动器则明确把Workspace放在单EXE旁`BIOSMenuStudio_Data\Workspace`。证据`release_v141_portable_singlefile_test.txt`、`release_v141_singlefile_build.txt`、`rebuild_v1.4.1.txt`。

**验证边界**：自动化无法点击交互式UAC，因此没有实际以管理员启动最终外层EXE后等待用户操作；外层EXE在最终编译后已核验资源/清单/哈希，相同源码测试副本完成Win10分支、相邻Runtime提取、Workspace创建、内层哈希和缓存复用。UAC之后的WinUI管理员启动沿用v1.3/v1.4已验证机制。

## 界面与旧功能回归

- 最终v1.4.1 asInvoker测试副本真实源退出码0、无错误日志：9批日志历史/27项修改、应用内证据查看、历史定位、Full9/SREP6生成、U盘区识别E:及非管理员禁用保持。虚拟源首启、模拟Performance保存、通知、内联隐藏页签、删除受管记录通过。
- 使用引导仍始终打开开始页（真实源：`SIDEBAR_GUIDE_OPENS_START_PAGE guide_visible=True highlighted=0 ... generator_visible=False`）；开始页“已有源文件”仍高亮已有解析源。侧栏底部已无独立源台账/工作区路径，标题栏无REAL HII/IFR；v1.4.1页脚。
- 最终截图18张更新到`docs/screenshots`（v1.4.1页脚）；`release_v141_real_diagnostics.txt`、`release_v141_virtual_diagnostics.txt`、`release_v141_virtual_ledger.json`为最终调试副本回归，发布负载为同源Release编译。
