# BIOS Menu Studio v1.5.1 — 全页面宽度约束与窄窗口布局

## 复现与根因

用户反馈生成套件页右侧越界。用同一真实1.15源、同一套GUI XAML在1262–860 DIP窗口宽度逐页检查，发现：最大化和约1024 DIP时问题被较宽空间掩盖；到900 DIP及以下，生成套件页“此源的历史输出”每条第二行（时间 · 候选GUID · 文件/EFI/配置摘要）没有换行，文本所需宽度超过左侧星号列，实际绘制越过条目边界并延伸到右侧“复制输出目录”按钮后面。桌面宽度1262 DIP下只是刚好容纳，用户缩窄窗口或较长内容即触发。

修复前窄窗口审计（`release_v151_layout_audit_before.txt`，测试时界面版本仍为v1.5.0）：

```text
WINDOW_AUDIT target_dip=900x680 ... root_actual=900.0x708.5 window_client=1800x1418
LAYOUT page=w900/generator-top root_dip=900.0x708.5 nodes=393 viewport_overflow=0 max_right=886.0 child_beyond_parent=14 PARENT_OFFENDERS=TextBlock:'2026-12-26 00:42:19 · C6D4769E-7F48-4D2A-98E9-87ADCC…'[296..768] | ...
LAYOUT page=w900/generator-bottom ... child_beyond_parent=14 ...
LAYOUT page=w900/generator-usb-warning ... child_beyond_parent=14 ...
WINDOW_AUDIT target_dip=860x660 ... root_actual=860.0x688.5 ...
LAYOUT page=w860/generator-top ... child_beyond_parent=14 ...
```

- w900与w860各有3个生成页状态报告**14个真实TextBlock越过自身父容器**；对应截图中历史摘要末尾被右侧复制按钮遮挡。其它历史/对比页当时未发现同类动态文字越界。
- 审计同时发现一些不应误判的WinUI模板内部现象：源列表.Status的裁剪（已顺带改为规范省略号）、Button的`HighlightBackground`模板装饰、ListView回收的负坐标容器。正式最终审计已排除这些框架内部回收/装饰节点，只统计实际页面内容和控件。
- 初始两个较宽目标1440/1280超过本机屏幕，被窗口限制为1262；最终审计改用实际可达的1262、1100、1024、960、900以及860目标。DPI缩放为2.0，实际客户区DIP见下表。

## 修复内容

### 生成套件页

- `RefreshGeneratorHistory`的历史条目第一行（状态/模式）与第二行（时间、完整候选GUID、摘要）由不换行改为`TextWrapping=Wrap`；左侧`*`列受右侧按钮列约束，完整长路径继续可换行，复制按钮始终单独位于自动宽度列并右对齐。长行在文字空间不足时换行，不发生重叠。
- `ShowGeneratedResult`文件行保留路径列星号约束与`CharacterEllipsis`，添加完整路径工具提示；大小/哈希保持短固定列。
- 候选配方RadioButton的显示内容改为可换行的TextBlock，并设置MinWidth=0、左对齐，长GUID/说明不会越过卡片。
- 生成进度、U盘进度从横向StackPanel改为`Auto / Auto / *`网格：按钮、进度环固定列，工作文字在剩余有限宽度内换行，不再按无限宽度测量。
- 生成页头与USB小节头从叠层改为`* / Auto`独立列；源名称/说明可换行。历史输出数量、刷新按钮不覆盖文字。历史为空、结果标题、USB提示等文字补全换行。
- 每次进入生成套件页滚回顶部，避免沿用上一次底部滚动位置。

### 浏览器、检查器与引导

- 真实/虚拟源浏览页头的操作按钮集中在`HeaderActionsPanel`。根客户区宽度小于1120 DIP时，按钮整行移到完整源文件名下方；宽窗口保持原来与标题同一行。窄窗不再把文件名挤成几个字，也不溢出右边界。
- BIOS框顶部面包屑从自动宽度列改为`*`列，长路径省略；`CurrentFormMetaText`仍在右侧自动列内。列表值保持原MaxWidth/裁剪规则。
- 源列表状态文字添加规范省略号，避免在窄侧栏被硬切；侧栏宽度、导航和源操作保持。
- 检查器选项内容改为可换行TextBlock，选项标题、数字模拟范围说明换行；帮助、路径、值、条件、元数据、来源原本已有Wrap。固定356 DIP检查器及关闭按钮仍在窗口内。
- 引导页的步骤说明和紫框说明添加换行，标题保持Wrap与MaxWidth；860附近及最终最小窗口实测不溢出。

### 修改记录与默认值对比

- 修改记录页头（标题+来源说明 / 导入与返回按钮）、默认值对比页头（标题+来源说明 / 返回修改记录）使用独立星号列与自动按钮列；来源说明可换行，长来源名不会伸入按钮。
- 修改记录概览从右侧固定250 DIP预留改为独立星号/自动网格，标题与总数各在其列，总数可换行；历史卡片的来源路径、正文、修改路径和对比行原本均受星号列约束或Wrap，复测通过。
- 默认值对比汇总/说明和194条差异行在窄宽度自动换行；定位按钮保持独立自动列。默认值对比统计与定位逻辑未改。

### 窗口宽度下限

`ConfigureWindow`通过`OverlappedPresenter.PreferredMinimumWidth/PreferredMinimumHeight`设置目标最小900×640 DIP，并按`GetDpiForWindow/96`换算物理像素。最终在2.0缩放、目标860×640 DIP的强制收缩测试中，客户区实际停在约887×668.5 DIP，说明窗口不能再缩到破坏布局的宽度。内容区自身同时有上述弹性约束，不依赖最小宽度掩盖越界。

## 最终多尺寸逐页审计

最终v1.5.1调试副本使用与Release同源XAML/代码，在真实1.15源上实际运行，按每档尺寸依次切换并检查以下9类页面/状态：

1. 首次引导整页。
2. 真实固件主菜单浏览（含顶栏动作、页签滚动条、列表）。
3. 深层隐藏页`Advanced › CPU Configuration › Hyper-Threading` + 检查器打开 + 技术详情展开。
4. 生成套件页顶部（候选、模式、生成动作、最近结果）。
5. 生成套件页底部（26个真实历史输出条目、大量时间/GUID/摘要/长路径、USB区）。
6. 生成页U盘格式化警告展开。
7. 修改记录关键批次视图。
8. 修改记录全部9批次视图。
9. 固件默认值 vs 当前采集值（194条差异行）。

最终审计（`release_v151_layout_audit.txt`与`layout_v151_final/layout_audit.txt`）：

| 目标DIP | 实际客户根尺寸DIP | 页面状态数 | 横向越出窗口 | 实际内容越出父容器 |
|---|---:|---:|---:|---:|
| 1262×848 | 1262×848 | 9 | 0 | 0 |
| 1100×760 | 1100×788.5 | 9 | 0 | 0 |
| 1024×720 | 1024×748.5 | 9 | 0 | 0 |
| 960×700 | 960×728.5 | 9 | 0 | 0 |
| 900×680 | 900×708.5 | 9 | 0 | 0 |
| 860×640（被下限拦截） | 887×668.5 | 9 | 0 | 0 |

```text
layout_page_checks=54
zero_overflow_checks=54
LAYOUT_AUDIT_OK
error_log_exists=False
```

审计对每个可见FrameworkElement读取`TransformToVisual(RootGrid)`实际边界，检查右边界是否超过根客户区、是否超过直接父容器；故意水平滚动的页签条单独跳过，ListView回收槽/按钮模板装饰不作为内容错误。`layout_v151_final`保存最终54张真实尺寸截图（每档`w{width}-01…09`），最终版本页脚为v1.5.1。`release\docs\screenshots`同时归档标准21张（真实+虚拟）和4张窄窗重点截图：

- `21-narrow900-generator-history.png`：900 DIP生成历史，长摘要换行、复制按钮独立，无覆盖。
- `22-narrow900-responsive-header.png`：900 DIP真实浏览器，完整文件名在上，操作按钮整行在下。
- `23-narrow900-history.png`：900 DIP修改记录，来源说明/标题正常换行，按钮不覆盖。
- `24-narrow900-default-comparison.png`：900 DIP默认对比，194行可换行和逐项定位。

最终还在1262 DIP查看真实生成顶部/Full/SREP结果、浏览器、检查器、历史/对比及虚拟源截图；在900 DIP查看引导、浏览器、检查器、生成顶部/底部/U盘警告、修改记录、默认对比；各控件均在页面边界内，右侧留白与条目边框一致。

## 功能回归

最终v1.5.1 asInvoker调试副本（发布为同源Release自包含构建）：

```text
real_exit=0, DIAGNOSTICS_OK, no bms-gui-errors.log
virtual_exit=0, DIAGNOSTICS_OK, no bms-gui-errors.log
```

- 真实源：9批/9快照/27项修改、应用内证据查看/关闭、默认对比3,803项（3,609一致/194不同/314不可比较）、194行、Hyper-Threading定位、两个复制入口双闪+勾选通知、实际剪贴板路径、Full9文件/SREP6文件逐文件校验、E:可移动盘枚举、非管理员U盘禁用、格式化警告均保持；证据见`release_v151_real_diagnostics.txt`。
- 虚拟源全新workspace：首启引导、选择Performance模拟并保存、技术信息默认折叠、6/6页签同排与隐藏琥珀标、删除受管记录、侧栏“使用引导”始终回开始页、开始页“已有源文件”定位/高亮后清零全部通过。自定义RadioButton换行Content后模拟选择仍正确生效。
- 与v1.5.0相比Core与业务逻辑未改，只调整布局、控件文本承载、响应式页头、最小窗口宽度及版本身份；核心默认比较证据保存在`release_v151_defaults_core_test.txt`。

## Release身份、便携行为与证据

```text
最终单文件：release\BIOSMenuStudio_v1.5.1\BIOSMenuStudio.exe（目录内唯一文件）
  107,325,952 bytes
  SHA-256 75880BB2721C1295E34A4C3102E0CACCCEFF820B6F6D164A2D0162F5BCE83B2A
  FileVersion 1.5.1.0 / ProductVersion 1.5.1-portable-single-file-win11
内嵌负载 zip 107,300,292 bytes / 512 entries
SHA-256 EC6B8236EF1F92BFE2184ADF4F05D14447DFB3B90062C85ED265C1A365A463FD

内层发布：
BIOSMenuStudio.exe   293,376 bytes  2471CBFAEAAADF69738EB95F675D1BBFE0E750BC96D0963B2EF49C4372A81554
BIOSMenuStudio.dll   361,984 bytes  51C898F8F4BBA5CBB95AED203066FF55556D13D10D38A011DD1E661DE17C7FE5
BIOSMenuStudio.pri 1,383,872 bytes  B0B16DA12A5CDCC34689D2C759B6B8EC127C7695D72A3DDC1AF7B1C9D3244C27
BIOSMenuStudio.Core.dll 240,640 bytes 23E0EF0293205570F8A5D613C7F49401DDEFCCC576E50141B904AF6D2B9A8097
engine\BIOSMenuCore.exe 9,930,308 bytes 26CD5680F3EBA45C9957366A7F6E3331DE9BB65795C25CDB450F5211B0A4646B
engine\HWBootMaker.exe 9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

`build_release.ps1`成功重建Core/GUI Release、冻结引擎并调用`build_singlefile.ps1 -Version 1.5.1`。sidecar`release\BIOSMenuStudio_v1.5.1.sha256`与最终EXE实测哈希一致。`mt.exe`从最终外层/内层提取：`release_v151_launcher_manifest.xml`为asInvoker且无requireAdministrator；`release_v151_inner_manifest.xml`为requireAdministrator且无asInvoker。

同源`LAUNCHER_TEST`测试副本（不发布，107,312,128字节，SHA-256 `B50DCC8F65FF4DD68F893CA73AFCB5ECD6CDAF4CA6C97B98106A9CBFC51A2EDC`）及`release_v151_portable_singlefile_test.txt`实测：

```text
win10_simulated_build=19045 → exit86；不创建相邻数据
Windows11-like首次准备 exit0，3.4秒（受Defender扫描影响），解出Runtime\v1.5.1 513文件
解出的EXE/DLL/PRI/Core/引擎全部与最终publish SHA-256一致
相邻目录仅Runtime、Workspace；二次准备 exit0 wall_ms=144，仍513文件
C:\Program Files\BIOSMenu Studio不存在；LocalAppData\HWBootMaker\MenuStudio不存在
```

**验证边界**：自动化是普通权限会话，未实际点击最终外层EXE的交互式UAC；同源测试副本已覆盖全部非交互启动/提取/缓存路径，最终外层与内层清单、版本、嵌入负载哈希已核对。真实源调试副本为同源Release逻辑的asInvoker测试编译，正式Release身份与requireAdministrator清单单独提取确认。

归档证据：`release_v151_build.txt`、`release_v151_gui_build.txt`、`release_v151_layout_audit.txt`、`release_v151_layout_audit_before.txt`、`layout_v151_final/`（54张+审计）、`release_v151_real_diagnostics.txt`、`release_v151_virtual_diagnostics.txt`、`release_v151_virtual_ledger.json`、`release_v151_portable_singlefile_test.txt`、`release_v151_defaults_core_test.txt`、内外层清单XML；文档`README_v1.5.1_中文.md`。
