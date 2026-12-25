# BIOS Menu Studio v1.8.0 — 虚拟演示校正、官方 DSH 徽章/大肥鱼头像、逐项第三方许可标注

## 虚拟 BIOS 演示不再提供伪造的“返回”子菜单项

### 根因与修正

旧 `VirtualDemo_BIOS_1.0.vbios.json` 在以下四个表单末尾各放了一个 `kind=Ref`、prompt以“返回”开头的合成选项，目标又是父Form，作为“循环引用演示”：

- 高级 / 启动设备顺序 → 返回存储配置（目标存储配置）
- 安全 / 存储设备密码 → 返回安全设置（目标安全）
- 启动 / EFI 启动顺序 → 返回启动设置（目标启动）
- 启动 / 传统启动顺序 → 返回启动设置（目标启动）

真实BIOS设置页不会把一个“返回上一级”动作伪装成可供选择的子菜单项；返回应由界面导航（应用框顶部的 `‹ 返回` / 面包屑）完成。v1.8.0从内置样本删除四个Ref，并同步重算Form/FormSet计数：

```text
removed=4
remaining_return_refs=0
total_forms=15
total_refs=9
0x150 启动设备顺序: items=5 submenuCount=0 visibleItemCount=5
0x210 存储设备密码: items=4 submenuCount=0 visibleItemCount=4
0x310 EFI 启动顺序: items=3 submenuCount=0 visibleItemCount=3
0x320 传统启动顺序: items=3 submenuCount=0 visibleItemCount=3
FS 高级: stats.submenus=6 Ref=6
FS 安全: stats.submenus=1 Ref=1
FS 启动: stats.submenus=2 Ref=2
```

最终样本：`revision 1.0.1`，93,287字节，SHA-256 `4024F549A424CFEBFF120CAA939464A37ED29D4A8F9174AA70A9707252AEAEC4`（旧备份91,718字节 / `F68928CD...FFD122`，仅保留在tests作迁移测试输入）。最终内容仍是15 Form、57问题项、60选项；真正的9个Ref子菜单入口保留，移除的仅是四个循环返回动作。样本中“退出”页的SaveExit/DiscardExit等原有真实操作未被误删。

GUI最终虚拟源诊断进一步证明模型和呈现一致：

```text
VIRTUAL_MENU_STRUCTURE refs=9 fake_return_refs=0 forms=15
VIRTUAL_EFI_BOOT_ORDER items=EFI 设备顺序 / 第一 EFI 设备 / 第二 EFI 设备 ref_count=0
VIRTUAL_LEGACY_BOOT_ORDER items=传统启动设备顺序（虚拟） / 第一传统设备 / 传统 USB 启动 ref_count=0
DIAGNOSTICS_OK
```

截图`docs/screenshots/18-virtual-efi-boot-order-no-back.png`与`19-virtual-legacy-boot-order-no-back.png`可见：设置列表只剩启动设备和开关，没有“返回…”项；窗口框顶部的 `<返回` 是应用导航按钮，不是BIOS设置条目，保留属正常行为。

### 旧工作区自动迁移

仅替换发行包内的JSON不够：已有 `Workspace` 保存的是旧受管快照和解析目录，且台账`VirtualDemoSeeded=true`不会重新种入。新增 `MenuWorkspaceService.RefreshBundledVirtualDemoAsync`，`InitializeAsync`时比较内置样本SHA-256与受管虚拟演示记录的SHA-256，发现旧版本则：

1. 仅匹配`IsVirtual`、管理目录内、快照文件名与内置样本一致的记录；
2. 将新内置样本原子替换到受管快照，删除旧catalog并调用`FinishVirtualAsync`重新加载目录、统计与模拟标签；
3. 保留记录ID、创建信息及仍有效的`SimulatedSelections`；本次四个被删Ref都位于各Form末尾，原有交互项RuntimeKey未被改变；
4. 台账`VirtualDemoRevision`更新为`1.0.1`；真实固件记录及原始文件不受影响。

Core端到端迁移测试（`release_v180_virtual_clean_test.txt`）先用旧样本初始化全新工作区，并保存“平台性能模式=Performance”，再刷新到新样本：

```text
VIRTUAL_SAMPLE old_sha=F68928CD26A681A9 old_refs=13 old_fake_returns=4 old_submenus=13 sim_saved=True simulated_key=D3A00002-...|0x120|1/...
VIRTUAL_SAMPLE new_sha=4024F549A424CFEB new_refs=9 new_fake_returns=0 new_submenus=9 refreshed=1 same_record_id=True sha_updated=True simulated_count=1 sim_key_still_valid=True sim_label=Performance forms=15 questions=57 options=60
VIRTUAL_CLEAN_AND_MIGRATION_OK=True
```

真实GUI回归工作区`release_v120_real_ws`原有旧虚拟记录也自动迁移：记录ID`r89ae71b1f02`保持不变，`revision_label=1.0.1`，SHA-256更新为`4024...`，目录哈希一致，`migrated_fake_return_count=0`、`migrated_ref_count=9`。没有删除或重建用户库。

## 关于页：官方 DSH 徽章与大肥鱼头像

- **DSH 徽章**：从DSH安装的官方`dsh-skill-badge`取得原图，不重画、不变色、不裁剪；文件为726×120 PNG、12,339字节、SHA-256 `F2C4F5EC9CBE847C0C763545C4D839EFA8485BC74203733D0A0E8259F233C653`。原样作为项目`src\BIOSMenuStudio.Gui\Assets\dsh-badge.png`，通过GUI csproj Content复制到输出与发布负载。WinUI以`Width=121 Height=20 Stretch=Uniform`、按规范121×20 DIP渲染，放在关于页“作者”归属部分末尾，并带Tooltip“Powered by DeepSeek Harness (DSH)”。
- 最终嵌入与提取验证：publish中徽章SHA、单EXE提取后`Runtime\v1.8.0\Assets\dsh-badge.png`SHA都与官方原图一致；GUI运行诊断为`badge_loaded=True badge_render=121x20`。目视宽屏/窄窗截图见灰色+蓝色官方`powered by dsh`徽章。
- **大肥鱼头像**：替换旧版“DS”字母圆标。新头像为浅蓝圆底、深青边框，内置Segoe UI Emoji渲染的大号喷水小鲸/大肥鱼`🐳`，有“大肥鱼头像”提示；运行时诊断`avatar=🐳`，宽窄截图均已看到实际彩色头像，不是文字占位符。
- 关于页仍显示作者 **DeepSeek** / “设计与实现 · 人工智能编程助手”，版本徽标`1.8.0`，原创源代码完整MIT文本及Copyright (c) 2026 DeepSeek，权限摘要和无担保说明未变。

## 引用的其他开源项目：从通用提示升级为逐项标注

此前仓库已有 `THIRD_PARTY_NOTICES.md`，但应用内仅写了“第三方保留各自许可”的通用句，没有把项目逐项展示，这个反馈属实。v1.8.0在关于页作者卡后、MIT许可卡前新增“引用的开源项目与第三方组件”卡片，运行时`third_party_count=10`，每项显示名称、版本/作者、许可或上游条款、实际用途：

| 项目 | 标注的许可/条款 | 是否夸大为MIT？ |
|---|---|---|
| IFRExtractor RS v1.6.1 · LongSoft | 上游发布条款（见LongSoft/IFRExtractor-RS）；随附未修改上游二进制 | 否 |
| 7-Zip 25.01 · Igor Pavlov | GNU LGPL + BSD风格，部分unRAR限制 | 否 |
| Python Runtime 3.12 · PSF | PSF License | 否 |
| PyInstaller bootloader 6.22.3 | GPLv2-or-later with bootloader exception | 否，说明不改变原创代码MIT |
| pefile 2024.8.26 | MIT | 是，仅该项目本身 |
| .NET Runtime/SDK 8.0 · Microsoft | MIT + Microsoft Third-Party Notices | 是，附声明 |
| Windows App SDK/WinUI3 1.8.260921001 · Microsoft | MIT | 是 |
| SREP 0.1.4c · 第三方社区项目 | 上游条款、未获背书；仅明确生成的工具套件附带 | 否，不声称MIT |
| Windows SDK BuildTools 10.0.28000.3231 · Microsoft | Microsoft构建时SDK条款 | 否 |
| DeepSeek Harness（DSH） | 开发平台/致谢，官方徽章原样使用；项目URL | 不把DSH当作运行时依赖或更改本项目许可 |

界面明确写明：FWAtlas/HWBootMaker原创组件属于本项目，不混入外部第三方；第三方版权归各自作者，不表示其认可或担保本工具。品牌/项目名仅用于说明来源。

仓库侧同步更新 [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md)（版本、版权、条款、用途、限制）并从早期多文件发布中找回8份实际许可/声明文本放入 [`licenses/`](../licenses/)：`7zip_LICENSE.txt`、`Python_LICENSE.txt`、`PyInstaller_COPYING.txt`、`pefile_LICENSE.txt`、`dotNET_LICENSE.txt`、`dotNET_ThirdPartyNotices.txt`、`WindowsAppSDK_LICENSE.txt`、`WindowsAppSDK_NOTICE.txt`。IFRExtractor RS不臆造许可文本，明确指向上游；SREP不冒充MIT。原创`LICENSE`仍为标准MIT、SHA-256 `EBB4F099...16EA6BE`，应用内全文/文件逐字符比较`True`（1064字符）。证据：`release_v180_about_badge_licenses_test.txt`、`release_v180_THIRD_PARTY_NOTICES.md`。

## 多尺寸布局与回归

最终v1.8.0调试副本（asInvoker同源测试编译）在真实1.15源上执行`--layout-audit`：1262、1100、1024、960、900目标及被最小宽度拦截的860→887 DIP共6档，每档原9类状态（引导、主菜单、深层检查器、生成顶部/底部/U盘警告、修改记录关键/全部、默认对比）加关于页共**60项**，`viewport_overflow=0`且`child_beyond_parent=0`为**60/60**。关于页在每档滚动到底都能加载徽章并展示列表/许可证，共生成66张截图（每档关于页顶部+滚动到底部两张）；`layout_v180_final/`、`release_v180_layout_audit.txt`留存。最终截图`docs/screenshots`共32张。

关于页运行诊断为：

```text
ABOUT_UI visible=True footer_same_bar=True guide_content=使用引导 about_content=关于本工具 author=DeepSeek avatar=🐳 badge_loaded=True badge_render=121x20 third_party_count=10 third_party_badge=10 项标注 license=MIT License copyright=True permission=True warranty=True margin=22,18,14,10
ABOUT_LICENSES_SCROLLED vertical_offset=865 scrollable_height=865
ABOUT_BACK visible_after=False browser_visible=True
```

各档均相同（滚动距离随宽度增加，所有内容可达、无横向越界）。宽窄截图：

- `docs/screenshots/26-about-tool.png`：宽屏作者/大肥鱼/官方DSH徽章/第三方清单开始。
- `docs/screenshots/27-narrow900-about-tool.png`：900 DIP同内容布局。
- `docs/screenshots/28-about-thirdparty-license.png`：宽屏滚动到底，可见列表尾部、DSH行、许可证尾部说明和完整MIT。
- `docs/screenshots/29-narrow900-about-license.png`：窄屏滚动到底完整MIT排版。

旧功能最终回归：

- 真实源：exit0，`DIAGNOSTICS_OK`，无`bms-gui-errors.log`；9批/9快照/27项修改、证据查看、默认对比3,803项（3,609一致/194不同/314不可比较）、194行定位、复制源路径双闪/剪贴板、Full9/SREP6文件逐文件校验、E:枚举、非管理员U盘禁用、格式化警告、使用引导保持。证据`release_v180_real_diagnostics.txt`。
- 新虚拟源：exit0，`DIAGNOSTICS_OK`；首启引导、Performance模拟保存、隐藏页签同排、删除受管记录、使用引导回开始页/已有源高亮清零保持，并新增`VIRTUAL_MENU_STRUCTURE refs=9 fake_return_refs=0`与EFI/传统启动顺序无返回项截图。证据`release_v180_virtual_diagnostics.txt`、`release_v180_virtual_ledger.json`。
- USB自动识别：`USB_AUTO_DIAGNOSTICS_OK`，实际E盘`NoToolEvidence`、分析后提示可见、已有9批证据自动尝试`added=0 skipped=9`、标题栏颜色回读保持；Core端到端新工作区首次新增1/第二次跳过1仍通过。证据`release_v180_usb_auto_diagnostics.txt`、`release_v180_usb_tools_core_test.txt`。

## 正式构建与便携启动器

```text
最终单文件：release\BIOSMenuStudio_v1.8.0\BIOSMenuStudio.exe（目录内唯一文件）
  107,359,744 bytes
  SHA-256 534447380A9A7039C9A726E88EF44217EBEF5351580A6885CEC051341FC11E06
  FileVersion 1.8.0.0 / ProductVersion 1.8.0-portable-single-file-win11
内嵌负载 zip 107,334,191 bytes / 513 entries（加入官方dsh-badge.png）
SHA-256 CBF4E584BEB6B4A3703E7B49A29314231042B2E22C29D8EE6E380920032C7296

内层发布：
BIOSMenuStudio.exe   293,376 bytes  3CAE4EE20B64154604A0DBD08634D459A2EF1B497E64EE0D032AB5F2D6FF9AF1
BIOSMenuStudio.dll   389,120 bytes  C8BCF4C67FDAE056BA7E248EF5DE39A5ABE8A6F5E01272E131C8EB6E42CEFDA2
BIOSMenuStudio.pri 1,395,552 bytes  89F12012FD3D6BE0F39A1A8D9FD2A4B9A21CEA65C0F8C8EB98EBC72C75AE995F
BIOSMenuStudio.Core.dll 247,296 bytes EACE62EEDD153869512CE41DDB5A7722901CBCF70DC06A84B0BF46050B26C5D0
engine\BIOSMenuCore.exe 9,930,250 bytes 8980ADE19747E3268468BFAF9713091C46248798844D593B29B77482A708A93C
engine\HWBootMaker.exe 9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

`build_release.ps1`重建并调用`build_singlefile.ps1 -Version 1.8.0`。sidecar与最终EXE哈希一致；`mt.exe`提取外层asInvoker=True/requireAdministrator=False、内层requireAdministrator=True/asInvoker=False。

同源`LAUNCHER_TEST`测试副本（不发布）：107,346,432字节，SHA-256 `D974DC83D5006621DEE04422C1BE6E78D82DA92EAAD503C3CB1C0DDAA9DB8AFD`。最终实测：Win10模拟exit86且不创建相邻数据；冷提取exit0 wall_ms=5274；解出`Runtime\v1.8.0` **514**文件（513运行时/资产含官方徽章+marker）；EXE/DLL/PRI/Core/引擎/徽章/虚拟样本解出哈希全部与publish一致；缓存复用exit0 wall_ms=154、仍514文件；无测试异常日志；Program Files和LocalAppData位置均不存在。

标准用户自动化不点击最终外层EXE的交互式UAC；同源测试副本覆盖非交互路径，正式清单/嵌入负载已核对。完整证据：`release_v180_portable_singlefile_test.txt`、`release_v180_build.txt`、`release_v180_gui_build.txt`、`release_v180_virtual_clean_test.txt`、`release_v180_about_badge_licenses_test.txt`、诊断/台账/清单及截图。
