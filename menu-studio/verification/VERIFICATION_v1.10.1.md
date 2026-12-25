# BIOS Menu Studio v1.10.1 — GPL有限高度滚动模块与发起人多次点击来信彩蛋

验证日期：2026-12-26（Asia/Shanghai）。最终交付：`release\BIOSMenuStudio_v1.10.1\BIOSMenuStudio.exe`，**107,434,496字节**，SHA-256 `1ABF6DE37B3D2AFE076B2234E9B9C75FCEC8177F5202500B6A3B83AD4CB67758`。本版是v1.10.0的小修订，保留GPL-3.0-or-later、免费使用徽标、作者/发起人/测试设备、隐藏测试者名单预留、运行时感谢纸条/三张彩蛋、U盘成功重启提示及此前所有功能。

## 1. 关于页：GPL全文收进有限高度滚动模块

**改动**：在 `MainWindow.xaml` 的“开源许可”卡片中，`AboutLicenseFullText` 仍从运行时同目录的 `COPYING` 读取完整原文并显示GPL摘要；唯一布局变化是把正文放进 `AboutLicenseTextViewer`，由 `AboutLicenseModule` 深色边框限制为 **Height=300 DIP**，模块内 `VerticalScrollBarVisibility=Auto`、水平禁用、禁止缩放。上方增加“GNU GPLv3 全文 · 有限高度滚动模块”的说明，下方注明可滚动到全文末尾、完整原文仍随附于 `COPYING`。GNU官方原文、LICENSE和GPL授予/声明均未修改。

| 检查 | 最终实测 |
|---|---|
| 官方 `COPYING` 未改 | 35,149字节，SHA-256 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986` |
| 应用加载正文 | `gpl_chars=35128`（CRLF规范化并Trim）；仍含 `GNU GENERAL PUBLIC LICENSE`、`Version 3, 29 June 2007`、`THERE IS NO WARRANTY FOR THE PROGRAM`，六档 `gpl_title=True gpl_version3=True gpl_no_warranty=True` |
| 外层模块高度 | 六档全部 `gpl_module_height=300`、`gpl_viewport=274`、`gpl_viewer_scrollable=11858`，模块可滚动但高度固定 |
| 模块内滚动到末尾 | 六档均执行模块内滚动到 `vertical_offset=11858`、`at_end=True`；全文仍为35,128字符，没有截断正文 |
| 外层关于页总内容高度（ScrollableHeight+ViewportHeight） | w1262：**1,632**；w1100：1,650；w1024：1,704；w960：1,740；w900：1,744；w860目标（实际最小根宽887）：1,744 DIP |
| 外层关于页可滚动高度 | 890 / 967 / 1062 / 1118 / 1142 / 1182 DIP；v1.10.0宽屏该值约12,720 DIP，v1.10.1不再由GPL正文拉长整页 |
| 布局 | 六档每档10状态共**60/60** `viewport_overflow=0 child_beyond_parent=0`，`LAYOUT_AUDIT_OK`；73张最终审计PNG（比v1.10.0新增6张模块末尾截图与1张来信底图） |

目视确认：`w1262-10b-about-thirdparty-license.png` 显示第三方列表尾部和GPL模块开头，深色框下边界可见、正文在框内截断并由内部滚动承载；`w1262-10c-about-gpl-module-end.png` 显示框内已滚到GPL最后一段（“The GNU General Public License does not permit incorporating your program into proprietary programs…”以及`why-not-lgpl.html`）而外层页尾说明仍在同一画面；窄窗`w900-10c-about-gpl-module-end.png`同样完整可读。正式文档截图见 [`docs/screenshots/28-about-thirdparty-license.png`](../docs/screenshots/28-about-thirdparty-license.png)、`29-narrow900-about-license.png` 与新增 [`31-about-gpl-module-end.png`](../docs/screenshots/31-about-gpl-module-end.png)。原始审计逐档记录在 [`release_v1101_compact_gpl_initiator_test.txt`](release_v1101_compact_gpl_initiator_test.txt)，全部截图/日志归档在 [`layout_v1101_final\`](layout_v1101_final/)。

## 2. 项目发起人的多次点击彩蛋：StellNihil的来信

**触发与正文**：

- 位置：关于本工具 → “作者与项目发起人”卡片。把姓名、图标和测试设备所在的发起人整行命名 `AboutInitiatorRow`，透明背景可接收整行点击，`Tapped="AboutInitiatorRow_Tapped"`。
- 次数/窗口：`InitiatorLetterRequiredClicks=7`、`InitiatorLetterClickWindow=8秒`。从首次点击起计时，8秒内第7次触发；离开/重新进入关于页重置计数，弹窗打开期间不重复触发。前6次没有任何弹窗或计数提示。
- 正文唯一来源：[`Credits.cs`](../src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.InitiatorLetter`（C#原始多行字符串常量，源码文件3,185字节，SHA-256 `1CB3332AAC7DC6EE6B082571E2C649C352506CF2C6CBD17E1B63DA020F7D0C06`）。按StellNihil提供的原文逐字保留，包括英文标点、`DeepSeek-V4.1-Flash-1214`、`华为Acend`拼写、`GPL协议`及落款`-----------StellNihil于2026年12月26日`；未润色或改写。规范化后正文287字符（含两处分段换行），落款位于第三行。
- 展示：`MainWindow.ShowInitiatorLetterAsync` 创建原生 WinUI `ContentDialog`，标题 **“来自项目发起人的一封信”**，关闭按钮 **“收下这份心意”**、`DefaultButton=Close`、无主按钮。正文放在可选中、可滚动的 `TextBlock`；只读，不启动进程、不写文件、不改任何设置。

**最终自动化证据**（在最终 `--layout-audit` 的w1262阶段通过 `AboutInitiatorRow_Tapped` 调用的同一个 `HandleInitiatorLetterClickAsync` 入口驱动；没有操作系统级真实鼠标注入，弹窗由真实WinUI运行实例创建）：

```text
INITIATOR_LETTER_BELOW_THRESHOLD clicks=6 count=6 dialog_open=False shown_delta=0
INITIATOR_LETTER_DIALOG dialog_open=True shown_delta=1 action=showing required_clicks=7 window_seconds=8 title=来自项目发起人的一封信 close=收下这份心意 default=Close primary_empty=True body_chars=287 exact_source_match=True mentions_DeepSeek_V4_1=True mentions_Acend=True mentions_GPL=True signature=True
INITIATOR_LETTER_CLOSED dialog_open=False action=closed shown_total=1
```

其中 `exact_source_match=True` 是把实际弹窗内 `TextBlock.Text` 与 `ProjectCredits.InitiatorLetter` 逐字符比较的结果；`mentions_*` 与 `signature` 均由实际弹窗正文检查。弹窗用原生 `ContentDialog`，独立Popup不在主窗口 `RenderTargetBitmap`内；`w1262-10d-about-initiator-letter-root-underlay.png`只是显示时的RootGrid底图，不冒充来信像素截图。弹窗打开/关闭及字段由上述运行时日志确认。该彩蛋只在w1262阶段实际打开一次用于验证；其他尺寸保留既有署名/模块布局且六档全部通过，未重复弹窗打扰。

**感谢纸条提示**：`src\BIOSMenuStudio.Gui\THANK_YOU.txt` 末尾新增“还有一个只在屏幕里的秘密：到「关于本工具」里，多点和项目发起人 StellNihil 打个招呼吧。”。文件由v1.10.0的1,418字节增至 **1,545字节**，SHA-256 `E98E393AC26D934E185F8894E56E9E17BBDFE1DD5121623F325F25510ACC8A36`。三张小纸条未改：`01` 530字节 `762F...F40788`、`02` 455字节 `1A7B...EA1FD`、`03` 496字节 `9419...56276`（完整哈希见 `release_v1101_launcher_runtime.txt`）。最终解压后实测 `extracted_thank_you_has_initiator_hint=True`。

## 3. 保留功能的最终回归

| 检查 | 最终结果 | 证据 |
|---|---|---|
| GUI Debug / Release | 编译成功，0错误；Release GUI `BIOSMenuStudio.exe` 293,376字节 SHA-256 `FE55C0A4898B6BC2106C38783ABB07DBBCA47C4F8F0BA85D113BF715EAEB7912`；GUI DLL 410,112字节，`.pri` 1,396,400字节；版本 `1.10.1.0` / `1.10.1-compact-gpl-initiator-letter` | [`release_v1101_gui_build.txt`](release_v1101_gui_build.txt)、[`release_v1101_build.txt`](release_v1101_build.txt) |
| GPL/署名/免费提示 | 六档 `author=DeepSeek initiator=StellNihil test_device=提供测试设备：MateBook14s 2023 (HKFG-16) free_use=免费使用 · 无需付费 reserved_tester_count=0 avatar=🐳 badge_loaded=True badge_render=121x20 third_party_count=10 license=GPL-3.0-or-later`，第三方面板仍10项，未显示后续测试者 | [`release_v1101_layout_audit.txt`](release_v1101_layout_audit.txt) |
| 真实源GUI | `DIAGNOSTICS_OK`，16张截图；历史27项修改/5批、3,803项默认对比（3,609一致、194不同）、证据在应用内只读查看、完整套件9文件/4EFI/3CFG回读校验、SREP6文件、复制源路径反馈、引导定位 | [`release_v1101_real_diagnostics.txt`](release_v1101_real_diagnostics.txt)，最终截图见`docs/screenshots/05…20` |
| 全新虚拟源 | `DIAGNOSTICS_OK`，9张截图；Ref=9、fake_return_refs=0、Form=15、EFI/传统启动顺序无返回子菜单、删除受管演示仍保留源资产 | [`release_v1101_virtual_diagnostics.txt`](release_v1101_virtual_diagnostics.txt)、[`release_v1101_virtual_ledger.json`](release_v1101_virtual_ledger.json) |
| 六档布局 | 目标宽度1262/1100/1024/960/900/860 DIP（最后稳定在最小根宽887 DIP），每档10状态 **60/60**零越界，66张常规状态截图+6张GPL模块末尾截图+1张来信底图=**73张**；无GUI错误日志 | [`release_v1101_layout_audit.txt`](release_v1101_layout_audit.txt)、[`layout_v1101_final\`](layout_v1101_final/)（74文件含审计文本） |
| 文档截图 | `docs\screenshots\`刷新为最终v1.10.1的**34张**PNG：虚拟9、真实16、窄屏4、USB2、关于5（宽/窄顶部、宽/窄模块起始、宽模块末尾）。页脚均已是`BIOS MENU STUDIO v1.10.1` | [`docs/screenshots/`](../docs/screenshots/) |

### 继承的USB成功后重启/F12提示

- 最终`--usb-auto-diag`退出0并输出`USB_AUTO_DIAGNOSTICS_OK`，4张截图，原生日志确认：写入回读校验成功后弹窗标题“工具 U 盘制作完成，是否立即重启？”，主按钮“立即重启”，关闭按钮“稍后重启”（默认关闭，不会误重启）；文案提示开机自检（厂商Logo）时连续按F12进入Boot Manager并选择`E: BIOSTOOL`。
- 稍后分支：`USB_READY_LATER_CHOSEN restarted=False action=later restart_invocations=0 override_calls=0 result_hint_persisted=True`，F12指引保留在生成页成功条/结果区/底栏；最终画面[`docs/screenshots/30-usb-ready-f12-persistent.png`](../docs/screenshots/30-usb-ready-f12-persistent.png)已目视确认且页脚v1.10.1。
- 确认分支：`USB_READY_RESTART_CONFIRMED applied=True action=restart-requested restart_invocations_delta=1 override_calls=1`，仍仅由测试替身拦截，未执行真实系统重启。未修改的Core最终`restartplan`为`RESTART_PLAN_OK=True no_process_started=True delay_seconds=3`，计划`C:\WINDOWS\system32\shutdown.exe /r /t 3 /d p:4:1 … F12 for Boot Manager … USB drive.`。[`release_v1101_restart_plan_test.txt`](release_v1101_restart_plan_test.txt)、[`release_v1101_usb_auto_diagnostics.txt`](release_v1101_usb_auto_diagnostics.txt)。
- 证据边界：原生弹窗不属于应用内位图；`release_v1101_usb_ready_restart_prompt_root_underlay.png`只是底图，不冒充弹窗截图。最终自动化未管理员写盘或真正重启机器，写盘/重启路径的实现未改。

## 4. v1.10.1最终构建、便携解压与解出彩蛋

| 对象 | 字节 | SHA-256 |
|---|---:|---|
| **最终交付 `release\BIOSMenuStudio_v1.10.1\BIOSMenuStudio.exe`** | **107,434,496** | **`1ABF6DE37B3D2AFE076B2234E9B9C75FCEC8177F5202500B6A3B83AD4CB67758`** |
| 负载 `build\singlefile\BIOSMenuStudioPayload.zip` | 107,408,650 | `5BDE835F6CD74EE2F69650133E0D00E60AD12479A765DD2F8BA2F00C3E64626` |
| 负载内发布GUI `BIOSMenuStudio.exe`（resource-manifest为requireAdministrator） | 293,376 | `FE55C0A4898B6BC2106C38783ABB07DBBCA47C4F8F0BA85D113BF715EAEB7912` |
| `tests\LauncherTest.exe`（条件编译测试副本，仅验证，不是交付物） | 107,420,672 | `52D2CC720E456D544F0467A83A9AA1D14932BCA90805F49C6A66E163E3561402` |

- 正式版本：外层 `FileVersion=1.10.1.0`、`ProductVersion=1.10.1-portable-single-file-win11`；内层 `1.10.1.0` / `1.10.1-compact-gpl-initiator-letter`。发布目录只含1个干净EXE；`release\BIOSMenuStudio_v1.10.1.sha256`为`1abf6de37b3d2afe076b2234e9b9c75fcec8177f5202500b6a3b83ad4cb67758  BIOSMenuStudio.exe`，与实际哈希一致。
- 外层清单实测`asInvoker`且无`requireAdministrator`；内层发布主程序`requireAdministrator=True`且无`asInvoker`。归档`release_v1101_launcher_manifest.xml`、`release_v1101_inner_manifest.xml`。原生.NET Framework 4.x外层启动器仍先判断Windows版本、普通权限解出运行时，再一次UAC启动主程序。
- **Windows 10提示模式**：注入`BIOSMENU_LAUNCHER_TEST_WIN10_BUILD=19045`，退出86（预期），EXE旁未创建`BIOSMenuStudio_Data`，不进入解压/提权。
- **冷启动解压**：从最终负载重新编译测试启动器，删除测试邻近目录后`--test-prepare-adjacent`退出0，实测约 **3,542ms**；解出`BIOSMenuStudio_Data\Runtime\v1.10.1\` **529文件、239,076,575字节**。其中528个文件与`publish\win-x64`逐文件SHA-256一致（`runtime_publish_file_mismatches=0`），第529个是启动器写入的`.payload.sha256`标记，实测内容`5bdee835f6cd74ee2f69650133e0d00e60ad12479a765dd2f8ba2f00c3e64626`，等于最终负载哈希；负载ZIP共528个条目。
- **缓存复用**：第二次`--test-prepare-adjacent`退出0，实测约 **148ms**；`launcher_error_log_exists=False`。只在`tests\BIOSMenuStudio_Data`创建`Runtime`和`Workspace`；`C:\Program Files\BIOSMenu Studio`与`%LOCALAPPDATA%\HWBootMaker\MenuStudio`均不存在。
- **解出彩蛋/许可实测**：`Runtime\v1.10.1\THANK_YOU.txt` 1,545字节，SHA-256 `E98E393AC26D934E185F8894E56E9E17BBDFE1DD5121623F325F25510ACC8A36`，且读到新增发起人提示；三张`Assets\EasterEggs\`哈希与v1.10.0相同；`LICENSE`1,751字节 `F525B343F8CE367AC36B15EC98A7901E538EB1BC2AB29E164E2041238C727C23`、`COPYING`35,149字节 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`、`THIRD_PARTY_NOTICES.md`5,533字节 `228A3FC2155ED6EE8150D9F2ADD4D5EC868C49D5B1D2392D23263117B32CB1EF`；DSH徽章`F2C4F5EC9CBE847C0C763545C4D839EFA8485BC74203733D0A0E8259F233C653`、虚拟样例`4024F549A424CFEBFF120CAA939464A37ED29D4A8F9174AA70A9707252AEAEC4`均与发布/源码一致。完整逐文件证据：[`release_v1101_launcher_runtime.txt`](release_v1101_launcher_runtime.txt)。
- 测试版启动器由最终`build\singlefile`负载通过`csc /define:LAUNCHER_TEST`编译，只开放非交互检查；正式发布EXE的嵌入负载、清单和哈希如上独立核对，未被测试版替换。

## 5. 证据索引与交付边界

- 发行文档：[`README_v1.10.1_中文.md`](../README_v1.10.1_中文.md)；工作区最新摘要：`HWBootMaker\README_中文.md`。旧[`README_v1.10.0_中文.md`](../README_v1.10.0_中文.md)和[`VERIFICATION_v1.10.0.md`](VERIFICATION_v1.10.0.md)保留为上一版历史记录。
- 源码：[`Credits.cs`](../src/BIOSMenuStudio.Gui/Credits.cs)、[`MainWindow.xaml`](../src/BIOSMenuStudio.Gui/MainWindow.xaml)、[`MainWindow.xaml.cs`](../src/BIOSMenuStudio.Gui/MainWindow.xaml.cs)、[`THANK_YOU.txt`](../src/BIOSMenuStudio.Gui/THANK_YOU.txt)、[`COPYING`](../COPYING)、[`LICENSE`](../LICENSE)、[`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md)。
- v1.10.1本目录原始证据：`release_v1101_build.txt`、`release_v1101_gui_build.txt`、`release_v1101_layout_audit.txt`、`release_v1101_compact_gpl_initiator_test.txt`、`release_v1101_real_diagnostics.txt`、`release_v1101_virtual_diagnostics.txt`、`release_v1101_virtual_ledger.json`、`release_v1101_usb_auto_diagnostics.txt`、`release_v1101_restart_plan_test.txt`、`release_v1101_launcher_runtime.txt`、`release_v1101_launcher_manifest.xml`、`release_v1101_inner_manifest.xml`、`release_v1101_usb_ready_restart_prompt_root_underlay.png`、`release_v1101_usb_ready_f12_persistent.png`、`layout_v1101_final\`（73 PNG + 审计文本）。
- 结论：GPL全文仍完整可得但不再拉长关于页；发起人隐藏来信由多次点击触发并逐字符保留用户原文；感谢纸条保留且新增屏幕彩蛋提示；全部回归通过，未实际重启测试机或真实写入U盘。v1.10.0及v1.9.0中间产物仅为历史记录，不是本次交付物。
