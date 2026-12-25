# BIOS Menu Studio v1.2.1 — 日志证据查看不再依赖资源管理器

## 修复内容

v1.2.0 的“打开日志证据”沿用了 `ShellService`：它用 `Process.Start(new ProcessStartInfo("explorer.exe", ...))` 新建一个资源管理器子进程。该子进程继承本应用环境，在用户机器上触发 `0xc0000142`（DLL初始化失败）；系统权限策略收紧时则表现为“无权限”。

v1.2.1 **不再打开外部资源管理器**：

- “打开日志证据”改为“查看日志证据”。点击后在应用内打开只读证据查看器，直接读取该源受管目录中的证据副本。
- 可切换该批次的全部证据文件；`SREP.log`、`TOOLDIAG*.TXT`、`TOOLAUTO.TXT`、`HWBOOT_KIT.json`、`READER.TXT`、`MANIFEST.TSV` 等文本格式直接显示；`BIOSSTATE.PAK` 和原始 `.bin` 显示前512字节的十六进制、ASCII侧栏及总大小/SHA-256。
- 支持“复制当前内容”和“复制文件路径”，不依赖Shell激活权限；“关闭”后停留在修改记录页，不丢历史状态。
- 同时移除了 `ShellService.cs`。原先调用资源管理器的“源文件位置 / 输出文件夹 / 打开工作区 / 右键源位置 / IFR文本定位”按钮改为明确的“复制…路径”，只写入剪贴板并反馈到状态栏，不再创建任何外部进程。无权限的机器也不会再弹资源管理器错误。

静态守卫（`release_v121_shell_guard.txt`）：

```text
evidence_button_label=查看日志证据
evidence_container=ContentDialog (in-app read-only preview)
shellservice_refs_in_MainWindow=0
process_start_refs_in_MainWindow=0
explorer_refs_in_MainWindow=0
ShellService_source_present=False
```

## Release 身份

```text
BIOSMenuStudio.exe          292,864 bytes  C3A44BAC735C779F0E1FDD24159CA63D2ED3CE3C0EA167D891BEEED592449286
BIOSMenuStudio.dll          325,632 bytes  0B33704C68595ADD9DA5D6AFC5BA57B7FF0675E1230F05D35EC883186358422D
BIOSMenuStudio.pri        1,380,424 bytes  5431CACB3C332ED1F6A104F9FE5E9ED10B8795369F6D90FFF08FE7806D901E12
BIOSMenuStudio.Core.dll     227,840 bytes  F7C96AB2F7AA14F74C9A11AAAD7CE4DEAE338D404C92AD54D87B8432C9A34564
engine\BIOSMenuCore.exe   9,930,085 bytes  D407F9A9970B0FA2543C35729181D36B02736C32BBA664C3CACFAE762E6FB7E2
engine\HWBootMaker.exe    9,942,999 bytes  2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

GUI版本 `1.2.1.0` / `1.2.1-shell-open-fix`。构建日志 `rebuild_v1.2.1.txt`，构建成功。日志解析/历史数据结构与v1.2.0相同，继续读取已有历史，不会丢记录或重复追加。

## 实际Release验证

用v1.2.1 Release打开已有9批真实历史的1.15工作区，再次传入同一归档以进入修改记录页（9批全部幂等跳过）。诊断程序实际调用“查看日志证据”按钮处理路径并打开应用内对话框：

```text
HISTORY_VIEW_OPEN source=HookeG_BIOS_P02-02W-0S3_1.15.exe version=1.15 events=9 snapshots=9 changes=27 unlock_batches=5 stateful_events_with_changes=3 key_cards=5 show_all_visible=True headline=记录到 27 项设置修改 · 5 个批次含内存解锁证据
HISTORY_SHOW_ALL toggled=true cards=9 content=仅看关键批次（5）
EVIDENCE_IN_APP_VIEWER_OPENED dialog_open=True title=日志证据 · 2026-12-25 21:36 · 5 个文件; files=5; selected=SREP.log; preview_chars=1170 external_process_launch_used=False
EVIDENCE_IN_APP_VIEWER_CLOSED dialog_open=False history_visible=True info_error_open=False
HISTORY_LOCATE_FROM_LOG located=True label=ConfigTDP Level1 Power Limit 1 change=60000（60.000 W）->55000（55.000 W） history_visible=False formset=Advanced hidden_formset=True form=  Config TDP Configurations selected_item=Power Limit 1 question=0x17d var_offset=0x65 inspector_visible=True inspector_caption=历史采集值 · 2026-12-25 19:31 BIOSSTATE 快照 inspector_value=55000（55.000 W）
CAPTURE 13-history-overview.png 2520x1584
CAPTURE 14-history-all-batches.png 2520x1584
CAPTURE 15-history-located-menu.png 2520x1584
DIAGNOSTICS_OK
```

- 应用内对话框打开成功，列出该批5个证据文件；默认选中 `SREP.log`，只读预览为1,170字符，与证据原文件长度一致；整个操作没有外部进程启动，不调用 `ShellService`、`Process.Start` 或 `explorer.exe`。
- 对话框关闭后历史页仍可见、无错误InfoBar，随后“定位”仍进入真实隐藏页并显示历史采集值55000。
- Release退出码0，无 `bms-gui-errors.log`。最新Full 9文件、SREP 6文件独立重算SHA-256全部匹配（9/9、6/6，0失配），生成后界面回归通过。
- v1.2.1在全新虚拟工作区回归：首启引导、模拟Performance持久化、6/6页签同一行、右下通知、引导定位高亮与清零、删除受管记录均通过；退出码0，无错误日志。
- 最终Release截图16张（`docs/screenshots/00`–`15`），其中13/14/15为新版界面；完整日志 `release_v121_real_diagnostics.txt`、`release_v121_virtual_diagnostics.txt`、`release_v121_real_ledger.json`、`release_v121_virtual_ledger.json`。

## 使用

在修改记录页点击事件卡右下角 **查看日志证据**。弹窗顶部下拉框选择同批次证据文件，中间为只读内容，下方可复制当前内容或文件路径。整个过程仅在本应用内完成；若只想把某个路径交给自己的资源管理器，使用对应“复制…路径”按钮即可，不再由本应用拉起 `explorer.exe`。
