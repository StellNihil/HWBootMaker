# BIOS Menu Studio v1.6.0 — 可移动工具U盘自动识别/导入、构建提示与标题栏按钮可视性

## 需求与实现范围

- 自动识别 Windows 报告为可移动的磁盘中是否有原解锁/状态工具留下的证据，有则自动尝试导入，不要求用户先点“修改记录 → 导入日志文件夹”。
- 若可移动盘为空/没有可导入的工具证据，则在**本次固件分析成功后**提示为对应固件构建工具 U 盘。
- 提高标题栏最小化、最大化/还原、关闭三个系统原生按钮与深色背景的对比度。
- 不自动写入、格式化或替换任何U盘文件；沿用原有管理员权限、可移动盘、FAT32、未验证确认、格式化二次确认护栏。

## Core：只读探测与四类结果

新增 `MenuWorkspaceService.ProbeRemovableToolDrivesAsync` / `ProbeRemovableToolDrive(UsbDriveInfo)`，复用 `ListUsbDrivesAsync`（Windows `DRIVE_REMOVABLE`）和 `UnlockLogAnalyzer.TryDiscoverSessions` 同一套证据发现规则。结果：

| 类型 | 含义 | 行为 |
|---|---|---|
| `ToolEvidence` | 在根目录或允许深度内发现至少一个带 `SREP.log`、`TOOLDIAG*/TOOLAUTO`、`BIOSSTATE.PAK` 或原始 `BIOSSTATE` 的会话；返回批次数及按证据指纹排序计算的SHA-256签名 | 自动尝试导入，仍由现有导入器按 `HWBOOT_KIT.json`输入SHA-256或BIOS版本匹配目标 |
| `Empty` | 根目录只有系统卷信息/回收站等系统项，没有用户文件 | 分析完成时提示构建 |
| `NoToolEvidence` | 有其它文件但未发现可导入的运行日志/状态证据；仅有EFI和`HWBOOT_KIT.json`的已制作工具盘属于此类 | 视为尚未采集工具日志，分析完成时提示构建；不把仅有工具套件误判为已有解锁证据 |
| `Unavailable` | 根目录不存在/不可访问，或扫描发生IO/权限异常 | 明确报告不可读取，不误称空盘，不强行导入 |

探测全程只读，不创建/修改U盘文件。测试证据`release_v160_usb_tools_core_test.txt`：

```text
USBTools empty=Empty sessions=0 detail=可移动盘为空，未发现解锁工具日志。
USBTools kit_only=NoToolEvidence sessions=0 detail=未发现解锁工具日志（无 SREP.log / TOOLDIAG / TOOLAUTO / BIOSSTATE 证据）。
USBTools captures=ToolEvidence sessions=9 signature=3354D9FEAA2B23EB detail=发现 9 个解锁/状态采集批次。
USBTools actual drive=E: label=BIOSTOOL presence=NoToolEvidence sessions=0 detail=未发现解锁工具日志（无 SREP.log / TOOLDIAG / TOOLAUTO / BIOSSTATE 证据）。
USBTools_END_TO_END analyzed=True probe=ToolEvidence/1 first_added=1 first_skipped=0 first_events=1 second_added=0 second_skipped=1 total=1
USB_TOOL_PROBE_OK=True probe_cases=True actual_removable_seen=True end_to_end_auto_import=True
```

- 端到端使用全新 `tests\v160_auto_core_ws`：导入真实1.15源并完成静态分析，然后根据探测结果选择真实采集目录自动导入一份批次，首次新增1个事件；再次导入同证据跳过1个重复，台账总数仍1。没有修改原始采集目录。
- 本机实际 `E: BIOSTOOL` 的只读清点只有EFI文件、README、配置和`HWBOOT_KIT.json`，没有运行日志；测试未向E:复制证据或写入任何内容。

## GUI：触发时机、自动尝试与提示

### 识别与导入

- **启动**：载入工作区后，若已有解析完成的真实源，调用自动探测；选中虚拟演示时优先用源库中首个已解析真实源作为匹配偏好。没有真实源时先不导入，等用户导入固件并分析完成后处理。
- **窗口重新激活**：对热插入U盘或工具刚写回日志进行复用扫描；同一证据签名（盘序列号+证据SHA-256）本会话已尝试则不重复打扰；相同指纹已有批次不重复追加。
- **固件分析完成**：`RunAnalysisAsync`实际的静态分析成功后再次主动探测，即使该证据此前在无匹配固件时尝试失败，此时仍会重试，因为目标库可能已有刚完成的对应固件。
- 检测到 `ToolEvidence` 时调用与手动入口相同的 `ImportUnlockLogsFromFolderAsync` 核心流程，并设置`automatic`标记。新增批次成功归档时显示修改记录/证据并给出“工具U盘日志已自动导入…”状态；若全部已存在，不强制切到历史页，显示顶部信息条和右下角通知“已识别工具U盘 · 日志已导入过”，不追加重复事件。
- 若工具证据来自当前库没有的版本/哈希，导入器拒绝错误归档，自动流程显示“检测到解锁工具U盘，但自动导入未完成”及原因；该盘仍被视为有工具证据，不会被误提示为空盘。
- 本次GUI诊断用真实采集目录作为同一自动导入路径的测试输入；该工作区已有9批证据，所以结果为自动尝试成功、重复9批、无新增。Core新工作区证据证明新增路径首次确实写入1批。

最终GUI诊断`release_v160_usb_auto_diagnostics.txt`：

```text
USB_TOOL_ACTUAL_DRIVES count=1 | E: BIOSTOOL fs=FAT32 presence=NoToolEvidence sessions=0 detail=未发现解锁工具日志（无 SREP.log / TOOLDIAG / TOOLAUTO / BIOSSTATE 证据）。
USB_AUTO_STARTUP_NO_PROMPT probes_total=1 prompt_delta=0 summary=... presence=NoToolEvidence ... | no_tool_evidence_no_prompt
USB_AUTO_TOOL_EVIDENCE_IMPORTED success_delta=1 duplicate_delta=1 failure_count=0 summary=... presence=ToolEvidence sessions=9 ... | automatic_import=ok added=0 skipped=9 target=HookeG_BIOS_P02-02W-0S3_1.15.exe
USB_AUTO_DUPLICATE_FEEDBACK header_open=True header_title=工具U盘日志已存在，未重复导入 header_message=已自动识别 HookeG_BIOS_P02-02W-0S3_1.15.exe 的工具U盘日志，但 9 个批次已经导入过；历史仍为 9 个批次，没有重复追加。 toast_visible=True toast_text=已识别工具U盘 · 日志已导入过
USB_AUTO_DIAGNOSTICS_OK
```

截图`release_v160_usb_auto_existing_logs.png`与`docs/screenshots/25-usb-auto-existing-logs.png`可见顶部说明和右下角通知，没有重复新增日志。

### 固件分析完成后的构建提示

- 只有 `afterFirmwareAnalysis=true`、本次分析成功且 `record.IsReady`、未发现任何`ToolEvidence`、`record.HasBuildableKit`且至少一个可构建候选时才调用提示。启动/重新激活时即使盘为空也不弹提示。
- 提示是原生 `ContentDialog`，标题“未发现解锁工具日志，构建对应的工具 U 盘？”，内容说明实际检测到的盘及“空盘/可读取但无日志/未检测到可读U盘”的原因，并列出目标固件与将使用的已验证候选（无已验证时用可构建候选并明确标未验证）。
- 主按钮“前往构建工具 U 盘”：关闭提示后调用`ShowGeneratorAsync`，进入该源生成页，仍不会自动生成写入U盘或格式化；用户要在生成页明确选候选/模式/设备并点击制作。
- 关闭按钮“稍后”：暂缓，不改变权限或盘内容；以后插入含日志工具盘仍会自动尝试导入。
- 最终GUI诊断实际打开并读取该对话框：`dialog_open=True shown_delta=1 action=showing title=未发现解锁工具日志，构建对应的工具 U 盘？ primary=前往构建工具 U 盘 close=稍后`；`dialog.Hide()`后`dialog_open=False action=hidden-or-cancelled`，状态提示已暂缓。
- WinUI的`ContentDialog`位于独立Popup层，应用自己的`RenderTargetBitmap(RootGrid)`不包含它，`release_v160_usb_build_prompt_root_underlay.png`只是提示显示时的主界面底图，不冒充对话框截图。外部CUA对本次独立演示进程的访问审批超时，未绕过权限改用其他工具抓屏；对话框可见性依据实际WinUI控件返回的`dialog_open=True`、标题/按钮文本和状态日志验证。完整输入/取消/主按钮分支由同一`ContentDialog`标准API和代码路径保证，自动化未实际执行“前往构建”鼠标点击。

## 标题栏三个原生按钮对比度

`ConfigureWindow`在`AppWindow.TitleBar`实际设置并回读：

| 状态 | 前景 | 背景 | 与标题栏背景对比度 |
|---|---|---|---:|
| 正常 | `#FFEAF6FF` 浅蓝白 | 透明（显示`#081520`） | **16.80:1** |
| 非活动 | `#FFB8CDDF` | 透明（显示`#081520`） | **11.28:1** |
| 悬停 | `#FFFFFFFF` | `#FF23526D` 蓝青 | **8.40:1** |
| 按下 | `#FFFFFFFF` | `#FF2F6D91` 更亮蓝青 | **5.65:1** |

对比度按WCAG相对亮度公式计算，详见`release_v160_caption_contrast.txt`。最终GUI诊断`TITLEBAR_CAPTION_COLORS applied=True normal=#FFEAF6FF inactive=#FFB8CDDF hover=#FFFFFFFF/#FF23526D pressed=#FFFFFFFF/#FF2F6D91 title_bg=#081520`证明赋值成功并被实际属性读回。未改变系统标题栏三按钮尺寸/位置/热区。

**可视性边界**：程序回读颜色成功；外部CUA请求对独立测试窗口授权超时，未取得包含系统非客户区的桌面截图，应用内`RenderTargetBitmap`截图也天然不含原生caption层。因此有实际属性赋值/读回与标准WinUI原生渲染依据，但没有声称已完成原生三按钮的屏幕像素截图验收。

## 回归与布局约束

- **真实源最终调试副本**：退出码0、`DIAGNOSTICS_OK`、无`bms-gui-errors.log`。9批/9快照/27项修改、证据查看、默认值对比3,803项（3609一致/194不同/314不可比较）、194行定位、两个复制入口双闪/通知/剪贴板、Full9文件/SREP6文件逐文件校验、E:枚举与管理页权限禁用、格式化警告、使用引导全部保持；见`release_v160_real_diagnostics.txt`。
- **全新虚拟源**：首启引导、Performance模拟保存、6/6页签同排与隐藏琥珀标、删除受管记录、使用引导回开始页、已有源高亮/清零全部通过，退出码0无错误；见`release_v160_virtual_diagnostics.txt`、库状态`release_v160_virtual_ledger.json`。
- **多尺寸逐页布局复测**：v1.6最终代码在真实1.15上以1262、1100、1024、960、900目标及被最小宽度拦截的860→887 DIP共6档，每档9类页面状态（引导、主菜单、深层检查器、生成顶部/底部/U盘警告、修改记录关键/全部、默认对比）共**54项，viewport_overflow=0且child_beyond_parent=0为54/54**。证据`release_v160_layout_audit.txt`、`layout_v160_final/`（54张截图+审计）；最终页脚v1.6.0。
- 截图归档：`docs/screenshots`共26张：真实/虚拟标准截图、窄窗重点截图，以及新增`25-usb-auto-existing-logs.png`。工具盘提示的测试底图仅在`verification`中按真实含义命名。

## 正式构建与便携启动器

```text
最终单文件：release\BIOSMenuStudio_v1.6.0\BIOSMenuStudio.exe（目录内唯一文件）
  107,335,680 bytes
  SHA-256 F5F6DA9A64AAF162A6E2B0DF77DB6528FB32CCB7BE6AD895C78E95E30ED7E732
  FileVersion 1.6.0.0 / ProductVersion 1.6.0-portable-single-file-win11
内嵌负载 zip 107,310,196 bytes / 512 entries
SHA-256 8139A325959B5563CBBE86899829800E7934D1BA16EA4EE466C874BCC1D880B3

内层发布：
BIOSMenuStudio.exe   293,376 bytes  E62BE0D9EFB3175A78E8F8C3450EEDB2584B2761CF61C12F69A40809F1E9CB72
BIOSMenuStudio.dll   381,952 bytes  50D9F813129A3C092D3316360C397E73AC304F9372C541509B808CB42DD24FE0
BIOSMenuStudio.pri 1,383,872 bytes  4F376EA3E1F013DC38AE52B37F4ADEA86904034FD24EDBDB731247FE9F42C528
BIOSMenuStudio.Core.dll 244,736 bytes C66073F5DBFA429D40F6CB90468B494C3C6442EEB6DA1533576E1A680D275035
engine\BIOSMenuCore.exe 9,929,192 bytes 95F9F57C5FFAB0B47B985D3EC7263C274AE8955E6493CF3AABBEE0AE5620650B
engine\HWBootMaker.exe 9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

`build_release.ps1`重建Core/GUI Release、冻结引擎并调用`build_singlefile.ps1 -Version 1.6.0`。sidecar`release\BIOSMenuStudio_v1.6.0.sha256`与最终EXE实测哈希一致。`mt.exe`提取：`release_v160_launcher_manifest.xml` asInvoker=True/requireAdministrator=False；`release_v160_inner_manifest.xml` requireAdministrator=True/asInvoker=False。

同源`LAUNCHER_TEST`测试副本（不发布）：107,322,368字节，SHA-256 `01ED72FB23AAEE9306D163306C03F5CE8CC4AE8FE5713C148619986B3851DEC0`。测试代码在`#if LAUNCHER_TEST`下增加异常日志，Release编译不包含此分支。

```text
win10_simulated_build=19045 → exit86；不创建相邻数据
最终测试副本在全新目录连续5次冷提取均exit0，wall_ms=7471,1733,1867,1812,1798
解出Runtime\v1.6.0 513文件（512运行时+marker）；六个关键二进制哈希全部与最终publish一致
相邻目录仅Runtime、Workspace；缓存复用exit0 wall_ms=155，仍513文件
Program Files\BIOSMenu Studio不存在；LocalAppData\HWBootMaker\MenuStudio不存在
```

**启动器测试异常记录**：最终payload首次测试在刚完成构建后返回过一次退出码2，未提交`Runtime\v1.6.0`，临时目录由启动器清理；当时测试副本未记录捕获异常。随后立即重试成功，加入仅测试分支的异常写入后最终测试副本连续5次全新冷提取全部成功（上述数据），Win10分支与缓存复用也通过，未再记录异常。该一次性失败无法复现，可能是实时扫描/瞬时文件锁；未声称找到确定性根因。正式外层EXE嵌入负载SHA-256、内部EXE/各DLL/引擎解出后均与publish核对一致。

**UAC边界**：标准用户自动化未点击最终外层EXE的交互式UAC；同源测试副本覆盖非交互启动/提取/缓存，正式内外层清单与嵌入负载已核对。自动U盘功能不触发任何自动提权或写入。

归档证据：`release_v160_build.txt`、`release_v160_gui_build.txt`、`release_v160_usb_tools_core_test.txt`、`release_v160_usb_auto_diagnostics.txt`、`release_v160_caption_contrast.txt`、`release_v160_portable_singlefile_test.txt`、真实/虚拟诊断与台账、USB提示/反馈截图、54状态布局审计、最终单文件哈希sidecar。
