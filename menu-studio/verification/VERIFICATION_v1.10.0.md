# BIOS Menu Studio v1.10.0 — GPL-3.0-or-later、免费使用、署名致谢与感谢彩蛋

验证日期：2026-12-26（Asia/Shanghai）。最终发布物：`release\BIOSMenuStudio_v1.10.0\BIOSMenuStudio.exe`。本版保留v1.8.0的虚拟演示校正、🐳大肥鱼头像、官方DSH徽章、10项第三方组件清单与8份许可文本，并包含v1.9.0的U盘成功重启提示；本记录同时验证这些功能在v1.10.0最终构建中的回归。

## 1. 原创源代码切换为GPL-3.0-or-later

- GNU官方GPLv3原文直接从 <https://www.gnu.org/licenses/gpl-3.0.txt> 获取为 [`COPYING`](../COPYING)，未改写：**35,149字节**，SHA-256 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`。包含 `GNU GENERAL PUBLIC LICENSE`、`Version 3, 29 June 2007`、`END OF TERMS AND CONDITIONS` 与 `How to Apply These Terms to Your New Programs`。
- [`LICENSE`](../LICENSE) 为项目GPL授予/无担保通知和免费使用声明，**1,751字节**，SHA-256 `F525B343F8CE367AC36B15EC98A7901E538EB1BC2AB29E164E2041238C727C23`。包含 `Copyright (C) 2026 DeepSeek`、`SPDX-License-Identifier: GPL-3.0-or-later`、标准“either version 3 … or any later version”条款、项目发起人StellNihil与测试设备署名；指引用户查看 `COPYING`。
- [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md) 同步更新（**5,533字节**，SHA-256 `228A3FC2155ED6EE8150D9F2ADD4D5EC868C49D5B1D2392D23263117B32CB1EF`）：明确当前原创源为GPL-3.0-or-later；第三方仍是各自许可、不因一起分发被重新许可；原按MIT发布的旧版本所授权利保留，新源码和构建不再使用MIT。pefile、.NET Runtime/SDK、Windows App SDK等第三方MIT标注未被错误替换；PyInstaller bootloader例外独立于此项目自己的GPL。
- **免费说明**：关于页显示金绿色“**免费使用 · 无需付费**”；项目声明官方版本不要求付款、订阅或授权密钥。此声明不限制GPL权利，GPL允许对副本收费。它不是对GPL增补额外限制。
- **应用内正文**：`ApplyProjectCreditsAndLicense` 从运行时同目录的 `COPYING` 读取正文，规范化CRLF后 `Trim()` 赋给关于页；最终六档均实测 `license=GPL-3.0-or-later`、`gpl_title=True`、`gpl_version3=True`、`gpl_no_warranty=True`、`gpl_chars=35128`。关于页已移除原创代码的MIT全文，GPL正文可滚动到尾部。
- 源码与构建版本已统一为1.10.0：GUI程序集/List信息、Launcher属性、app.manifest、发布脚本与页脚。发布GUI的 `FileVersion=1.10.0.0`、`ProductVersion=1.10.0-gplv3-credits-easter-eggs`；外层启动器为 `1.10.0.0` / `1.10.0-portable-single-file-win11`。

## 2. 关于页署名、头像、徽章与后续测试者格式

- 署名唯一维护入口为 [`Credits.cs`](../src/BIOSMenuStudio.Gui/Credits.cs)：`ProjectCredits` 中 `AuthorName="DeepSeek"`、`InitiatorName="StellNihil"`、`ProvidedTestDevice="MateBook14s 2023 (HKFG-16)"`。关于页标题改为“作者与项目发起人”，作者 DeepSeek 下新增分隔线、星标和发起人/测试设备两行；完整显示“提供测试设备：MateBook14s 2023 (HKFG-16)”。
- **保留项**：🐳大肥鱼头像仍在；官方DSH徽章仍由 `Assets\dsh-badge.png` 原样加载（12,339字节，SHA-256 `F2C4F5EC9CBE847C0C763545C4D839EFA8485BC74203733D0A0E8259F233C653`，121×20渲染）；第三方列表仍为10项，许可/致谢文字改为与GPL区分。8份随附第三方许可文本仍在源码和发布运行时中。
- **未显示的扩展名单**：`ReservedTesterAcknowledgements` 为 `IReadOnlyList<TesterAcknowledgement>`，当前为 `Array.Empty<TesterAcknowledgement>()`。源码用中文注释预留一行一项的格式：`new TesterAcknowledgement("公开昵称", "测试设备 / 型号代号", "可选贡献说明")`；贡献参数可省略，允许匿名测试者，只添加同意公开者，不填写隐私。本版不读取它作界面显示，最终六档 `reserved_tester_count=0`。
- 最终 `--layout-audit` 关于页在六档尺寸都记录同一证据：

```text
ABOUT_UI visible=True footer_same_bar=True guide_content=使用引导 about_content=关于本工具 author=DeepSeek initiator=StellNihil test_device=提供测试设备：MateBook14s 2023 (HKFG-16) free_use=免费使用 · 无需付费 reserved_tester_count=0 avatar=🐳 badge_loaded=True badge_render=121x20 third_party_count=10 third_party_badge=10 项标注 license=GPL-3.0-or-later gpl_title=True gpl_version3=True gpl_no_warranty=True gpl_chars=35128 margin=22,18,14,10
```

最终截图已刷新到 [`docs/screenshots/26-about-tool.png`](../docs/screenshots/26-about-tool.png)、`27-narrow900-about-tool.png`、`28-about-thirdparty-license.png`、`29-narrow900-about-license.png`。宽屏与900 DIP窄窗均可看到版本1.10.0、免费徽标、StellNihil、MateBook14s设备、大肥鱼与DSH徽章；滚动到底可看到GPL正文结尾及许可文件说明。

## 3. 解压后的感谢彩蛋：从发布负载到实际解压逐字节核对

文件为UTF-8纯文本并在csproj中以 `CopyToOutputDirectory` / `CopyToPublishDirectory` 复制；启动器解压单EXE后位于 `BIOSMenuStudio_Data\Runtime\v1.10.0\`，不自动执行。作者在关于页不弹出这些纸条，只有查看运行时目录才会发现。

| 相对 `Runtime\v1.10.0\` | 字节 | SHA-256 | 内容 |
|---|---:|---|---|
| `THANK_YOU.txt` | 1,418 | `D975CEF6CCFC5608F3F9112B07BDCAA2CA67591A1724AC81F13B509CAA17493E` | “谢谢你使用 BIOS Menu Studio”的一封小纸条，含免费说明、DeepSeek/StellNihil/测试设备署名、记得吃饭喝水，并提示 `Assets\EasterEggs\` 还有三张。 |
| `Assets\EasterEggs\01_you_found_a_note.txt` | 530 | `762F959FA5FAD4B7517DC7A65BB597F1AADF46413E6DCADAB48EC56BB3F40788` | 第一张小纸条与“大肥鱼”咕噜祝福。 |
| `Assets\EasterEggs\02_from_stellnihil.txt` | 455 | `1A7B53581D419B6D37DA8EE143666D2047A451B679274DA23A850C82833EA1FD` | 给发起人的回声：“谢谢你用我的项目。真的，谢谢。” |
| `Assets\EasterEggs\03_big_fish_bubble.txt` | 496 | `94197FF1CE8579BFC52772D01B4749FB032149F1E9AED7CA53CDEDE4AD856276` | 大肥鱼 `>^o_o^<` 泡泡与三句祝福、备份/不熬夜提醒。 |

实际最终发布负载由 [`release_v1100_launcher_runtime.txt`](release_v1100_launcher_runtime.txt) 验证：测试版启动器由最终 `build\singlefile` 内嵌负载编译，冷启动 `exit=0`，解出 `Runtime\v1.10.0\` **529个文件、239,065,532字节**；publish有528个文件，解压文件与publish逐文件SHA-256比较 `runtime_publish_file_mismatches=0`，第529个文件是启动器写入的 `.payload.sha256` 标记，内容 `046da7982d29187bae758467cc00482fd9deb4c5ac5b4495b594819943a185ed`，与最终负载哈希一致。上述四份彩蛋、`LICENSE`、`COPYING`、`THIRD_PARTY_NOTICES.md`、`licenses\7zip_LICENSE.txt`、DSH徽章及虚拟样例的实测字节/哈希已记录其中；解压出的 `THANK_YOU.txt` 开头（标题和“嗨，好奇的你”）也已目视确认。

## 4. 工具U盘成功后的重启提示（v1.9.0功能，v1.10.0最终复测）

- `RunUsbWriterAsync` 只在写入并逐文件回读校验成功后，将成功摘要与 `UsbReadyBootHint` 写入成功信息条和结果区，滚动到生成页底部，然后调用 `ShowUsbReadyRestartPromptAsync`。原生 `ContentDialog` 标题“工具 U 盘制作完成，是否立即重启？”，主按钮“立即重启”，关闭按钮“稍后重启”，`DefaultButton=Close`。界面用醒目 `F12` 大字块展示：看到开机自检（厂商Logo）时连续按F12进入Boot Manager（启动管理器），选择对应U盘（本次示例 `E: BIOSTOOL`）。非成功路径不弹此询问。
- 最终 `--usb-auto-diag` 不写U盘、不实际重启测试机：用已知证据目录合成工具U盘检测与成功写入UI，重启请求由 `_restartRequestOverride` 替身拦截。原始证据 [`release_v1100_usb_auto_diagnostics.txt`](release_v1100_usb_auto_diagnostics.txt) 与4张截图在 `tests\v1100_usb_auto_diag\`，关键输出：

```text
USB_READY_RESTART_PROMPT dialog_open=True shown_delta=1 action=showing title=工具 U 盘制作完成，是否立即重启？ primary=立即重启 close=稍后重启 hint=重启后，在开机自检（厂商 Logo）出现时连续按 F12，进入 Boot Manager（启动管理器），选择 U 盘 E: BIOSTOOL 启动。
USB_READY_LATER_CHOSEN restarted=False action=later restart_invocations=0 override_calls=0 result_hint_persisted=True status=工具U盘已完成 · 已选择稍后重启 · 开机时连续按 F12 进入 Boot Manager，选择 U 盘 E: BIOSTOOL
USB_READY_RESTART_CONFIRMED applied=True action=restart-requested restart_invocations_delta=1 override_calls=1 plan=C:\WINDOWS\system32\shutdown.exe /r /t 3 /d p:4:1 /c "BIOS Menu Studio: Tool USB is ready. Restarting. At startup press F12 for Boot Manager and select the USB drive." status=已提交重启请求 · Windows 将在 3 秒后重启 · 开机时连续按 F12 进入 Boot Manager，选择 U 盘 E: BIOSTOOL
USB_AUTO_DIAGNOSTICS_OK
```

- **稍后**：不调用真实或替身重启，`restart_invocations=0`；F12提示仍保留在生成页成功信息条、结果区与状态栏。最终持久画面 [`docs/screenshots/30-usb-ready-f12-persistent.png`](../docs/screenshots/30-usb-ready-f12-persistent.png)，验证为 `result_hint_persisted=True`。
- **确认**：仅“立即重启”路径进入 `ApplyUsbReadyRestartResultAsync(Primary)`；正式调用 `SystemRestartService.RequestRestart()` 启动 `%SystemRoot%\System32\shutdown.exe`（`UseShellExecute=false`、`CreateNoWindow=true`、逐项 `ArgumentList`），参数 `/r /t 3 /d p:4:1 /c "…press F12 for Boot Manager and select the USB drive."`，3秒后重启；若命令返回非0退出码则报错，不谎称已提交。自动化只调用测试替身一次，`restart_invocations_delta=1 override_calls=1`，实际系统重启次数为0。Core的 `restartplan` 实测 [`release_v1100_restart_plan_test.txt`](release_v1100_restart_plan_test.txt)：`RESTART_PLAN_OK=True no_process_started=True delay_seconds=3`。
- **证据边界**：WinUI原生 `ContentDialog` 是独立Popup，应用内 `RenderTargetBitmap` 只捕获主窗口RootGrid，因此 `27-usb-ready-restart-prompt.png`（归档副本 [`release_v1100_usb_ready_restart_prompt_root_underlay.png`](release_v1100_usb_ready_restart_prompt_root_underlay.png)）只是弹窗显示时的底图，不冒充包含弹窗像素的截图；实际弹窗打开、标题、主/关闭按钮、提示文案由上面运行时日志确认。自动化未真正执行重启或管理员写盘；真实重启链路与往版相同依赖Windows `shutdown.exe`，可在确认按钮后执行。
- `ApplyUsbReadyRestartResultAsync` 失败分支将错误显示在 `UsbInfoBar` 并保留F12提示；此边界由实现路径检查，最终自动诊断覆盖稍后和替身确认分支，没有故意让系统重启命令失败以干扰测试机。

## 5. 最终功能回归与六档布局

| 检查 | 结果 | 证据 |
|---|---|---|
| Release GUI编译/发布 | 成功，无编译错误；发布EXE `BIOSMenuStudio.exe` SHA-256 `856FFFCDC032B7F88C14838875ABBA289C8A34673B88F0A856BE322C03E680B7`，293,376字节；GUI DLL 401,920字节、`BIOSMenuStudio.pri` 1,395,944字节，版本1.10.0 | [`release_v1100_build.txt`](release_v1100_build.txt)、`release_v1100_gui_build.txt` |
| 真实源GUI诊断 | `DIAGNOSTICS_OK`，16张截图；修改记录27项/5解锁批次、3,803项默认对比（3,609一致、194不同）、证据在应用内只读查看、Full与SREP生成回读校验、复制路径闪框/通知、使用引导定位与高亮、非管理员U盘制作禁用与格式化警告 | [`release_v1100_real_diagnostics.txt`](release_v1100_real_diagnostics.txt)，`tests\v1100_real_shots\` |
| 全新虚拟源诊断 | `DIAGNOSTICS_OK`，9张截图；Ref=9、fake_return_refs=0、Form=15；EFI/传统启动顺序仅真实设置项，无返回子菜单；隐藏页签同排琥珀高亮、模拟性能模式、删除受管演示保留源资产、引导返回开始页 | [`release_v1100_virtual_diagnostics.txt`](release_v1100_virtual_diagnostics.txt)、[`release_v1100_virtual_ledger.json`](release_v1100_virtual_ledger.json)，`tests\v1100_virtual_shots\` |
| 六档尺寸逐页布局 | 1262/1100/1024/960/900/887 DIP，每档10状态，**60/60** `viewport_overflow=0 child_beyond_parent=0`，`LAYOUT_AUDIT_OK`；66张审计PNG；关于页GPL/署名/免费徽标六档全部通过且滚到GPL末尾 | [`release_v1100_layout_audit.txt`](release_v1100_layout_audit.txt)、[`layout_v1100_final\`](layout_v1100_final/)（67文件） |
| 文档截图 | `docs\screenshots\`刷新为最终v1.10的33张PNG：虚拟9、真实16、窄屏4、USB持久/证据2、关于4；非旧版页脚冒充 | [`docs/screenshots`](../docs/screenshots/) |

真实源诊断中的实际生成目录（时间戳会随重跑变化）已验证 `FULL_GENERATED=True files=9 efis=4 cfgs=3 verified=True`，SREP `files=6 efis=1 cfgs=3 verified=True`；历史视图 `events=9 snapshots=9 changes=27 unlock_batches=5`，比较表194行并可定位回真实菜单。最终归档运行未使用管理员权限或真实写入E:，但UI仍正确显示证据盘、目标盘和禁用授权状态。

## 6. 最终发布物与便携启动器

| 对象 | 字节 | SHA-256 |
|---|---:|---|
| **最终单文件 `release\BIOSMenuStudio_v1.10.0\BIOSMenuStudio.exe`** | **107,429,376** | **`203F4388795CA64C36DB06D09C4A89B5400798222BEEDDBBA600BF283428F9E0`** |
| 内嵌 `build\singlefile\BIOSMenuStudioPayload.zip` | 107,403,553 | `046DA7982D29187BAE758467CC00482FD9DEB4C5AC5B4495B594819943A185ED` |
| 负载内GUI `BIOSMenuStudio.exe` | 293,376 | `856FFFCDC032B7F88C14838875ABBA289C8A34673B88F0A856BE322C03E680B7` |
| 测试版 `tests\LauncherTest.exe`（条件编译TEST，仅本地验证，不是交付物） | 107,415,552 | `ED254FBC843A50F37BBFAC9E22F57D89755347B45F917BB8D0ED24A3BEDA6992` |

- 发布目录只包含1个干净单文件；`release\BIOSMenuStudio_v1.10.0.sha256` 为 `203f4388795ca64c36db06d09c4a89b5400798222beeddbba600bf283428f9e0  BIOSMenuStudio.exe`，与实际文件SHA-256一致。负载ZIP有528个条目，与publish528文件解压比对全部一致。
- 最终外层清单（`mt.exe`提取自真实发布EXE）：`level="asInvoker"`、不含 `requireAdministrator`；内层发布主程序清单：`requireAdministrator=True`、不含asInvoker。归档为 `release_v1100_launcher_manifest.xml` 与 `release_v1100_inner_manifest.xml`。外层先判系统、普通权限校验并解压原生.NET Framework 4.x启动器，然后一次UAC启动requireAdministrator的WinUI主程序。
- **Windows 10拒绝**：向测试版注入 `BIOSMENU_LAUNCHER_TEST_WIN10_BUILD=19045` 的提示模式，`exit=86`（预期86），EXE旁未创建 `BIOSMenuStudio_Data`，不进入解压或提权。
- **冷启动**：删除测试目录后 `--test-prepare-adjacent` 退出0；本机两次冷解压实测约3.5秒（第一批）与1.701秒（归档原始日志批次），受Defender/磁盘影响。之后缓存准备退出0，约150–151ms。普通权限，错误日志不存在。
- **位置**：测试只在 `tests\BIOSMenuStudio_Data` 创建 `Runtime` 与 `Workspace`；`C:\Program Files\BIOSMenu Studio` 不存在，`%LOCALAPPDATA%\HWBootMaker\MenuStudio` 不存在。解压后标记内容与内嵌负载哈希一致，运行时不改系统盘。
- 正式EXE采用与测试版相同的最终嵌入负载和Launcher源码；测试版只通过 `LAUNCHER_TEST` 条件开放非交互检查接口并以 `csc /define:LAUNCHER_TEST` 编译，未替换或修改正式发布EXE。

## 7. 证据索引与文档

- 源码：[`LICENSE`](../LICENSE)、[`COPYING`](../COPYING)、[`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md)、[`Credits.cs`](../src/BIOSMenuStudio.Gui/Credits.cs)、[`THANK_YOU.txt`](../src/BIOSMenuStudio.Gui/THANK_YOU.txt)、[`Assets\EasterEggs\`](../src/BIOSMenuStudio.Gui/Assets/EasterEggs/)。
- 发行说明：[`README_v1.10.0_中文.md`](../README_v1.10.0_中文.md)；工作区最新摘要：`HWBootMaker\README_中文.md`。
- 本目录v1.10原始/生成证据：`release_v1100_build.txt`、`release_v1100_gui_build.txt`、`release_v1100_layout_audit.txt`、`release_v1100_real_diagnostics.txt`、`release_v1100_virtual_diagnostics.txt`、`release_v1100_virtual_ledger.json`、`release_v1100_usb_auto_diagnostics.txt`、`release_v1100_restart_plan_test.txt`、`release_v1100_launcher_runtime.txt`、`release_v1100_launcher_manifest.xml`、`release_v1100_inner_manifest.xml`、`layout_v1100_final\`（66 PNG + 审计文本）。
- 验证结论：GPL/免费/署名/隐藏致谢格式/彩蛋均已进入v1.10.0正式构建；真实、虚拟、UI布局和USB成功重启诊断最终回归通过；未实际重启测试机、未真实写入U盘。旧MIT版本与v1.9.0中间构建不是v1.10.0交付物，仅保留为历史记录。
