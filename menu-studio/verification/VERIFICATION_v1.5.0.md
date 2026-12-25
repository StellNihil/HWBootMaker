# BIOS Menu Studio v1.5.0 — 默认值对比、二级页面留白与复制路径反馈

## 版本目标

- 补全固件 IFR 默认值与最新 BIOSSTATE 采集值的对比，而不只显示默认值或相邻历史快照差异。
- 调整真实菜单浏览后的二级页面（生成 / 制作U盘、修改记录、默认值对比）顶部留白，让标题与右上返回按钮不贴标题栏。
- 右键复制源文件路径成功时给出明显的闪动与成功通知。
- 保留干净单文件分发、EXE旁`BIOSMenuStudio_Data`便携布局及其余已发布功能。

## IFR 默认值 vs 采集值

Core `BiosStateField` 新增 `HasDefault/DefaultRaw/DefaultDisplay/MatchesDefault`。`DecodeFields` 从当前菜单目录的 `MenuItemInfo.DefaultValue` 转成 raw，缺失时使用 `CheckboxDefault`，再按与当前值相同的字段映射/目录规则生成默认显示文本并比较 raw。只有固件显式声明默认的字段参与；没有默认声明的字段为“不可比较”，不会默认判为一致。

`UnlockLogAnalyzer.RefreshDecodedFields(snapshot, catalog)` 让旧版本已保存的快照用自身已留存的原始变量在内存中重解码，只补比较信息，不改原始证据、采集值或历史台账。正式 GUI 在载入真实源或打开修改记录时读取最新有快照的历史事件；新导入日志也会保存比较字段。

Core 实测（`release_v150_defaults_core_test.txt`，真实HookeG 1.15，最新快照2026-12-25 21:36）：

```text
DEFAULT_COMPARE snapshot=2026-12-25 21:36 fields=4117 with_default=3803 no_explicit_default=314 same_as_default=3609 differs_from_default=194
  ConfigTDP Level1 Power Limit 1: default=0（默认/不覆盖或 AUTO；不是无限） (raw=0) current=55000（55.000 W） (raw=55000) matches=False
  Hyper-Threading: default=Enabled (raw=1) (raw=1) current=Disabled (raw=0) (raw=0) matches=False
  Configurable TDP Boot Mode: default=Nominal (raw=0) (raw=0) current=Level1 (raw=1) (raw=1) matches=False
  Charging Method: default=Normal Charging (raw=0) (raw=0) current=Normal Charging (raw=0) (raw=0) matches=True
```

（测试程序原本还会附加一次raw；`DescribeFieldMap`生成的显示文本已含`(raw=N)`，因此样本行出现重复，但raw比较结果不受影响。正式界面使用同一`DefaultDisplay`且未再次附加raw。）

GUI 真实源最终诊断（`release_v150_real_diagnostics.txt`）：

```text
HISTORY_COMPARE_ENTRY visible=True content=默认值 vs 当前值 · 194 项不同 history_panel_margin=22,18,14,10
HISTORY_COMPARE_OPEN comparison_visible=True history_visible=False snapshot=2026-12-25 21:36 compared=3803 same=3609 different=194 unavailable=314 rows=194 margin=22,18,14,10 headline=已比较 3,803 项：3,609 项与默认一致，194 项与默认不同
```

- 历史概览卡新增“默认值 vs 当前值 · 194 项不同”入口；对比页列出全部194个差异项及路径、变量/偏移、默认值、当前值，右上提供“返回修改记录”。一致项和无显式默认字段纳入汇总但不逐行堆叠，避免构造3,800多个重型控件。
- 普通真实菜单检查器仍以主值框显示IFR默认；有最新快照时提示当前采集值与一致/不同。定位“Hyper-Threading”后的真实日志：`inspector_hint=真实固件只读 · 最新 BIOSSTATE 快照（2026-12-25 21:36）：IFR 默认值为 Enabled (raw=1)；当前采集值为 Disabled (raw=0)，与默认不同。` 选项区标题注明“勾选=固件默认，标注=当前采集”，实际采到的 `Disabled` 标注“当前采集值”（截图`07-real-search-hyper-threading.png`）。
- 对比页“定位”真实结果：`COMPARISON_LOCATE located=True comparison_visible=False label=Hyper-Threading change=Enabled (raw=1)->Disabled (raw=0) inspector_caption=当前采集值 · 2026-12-25 21:36 BIOSSTATE 快照 inspector_value=Disabled (raw=0)`。成功返回BIOS菜单并选中真实隐藏的Advanced页中项目；常规历史定位仍显示“历史采集值”，两种语义已区分。
- 边界：这里的“当前值”是最新已保存采集快照，不是实时读取NVRAM；314项无显式IFR默认的字段不参与一致/不同计数。统计数字对应真实1.15样本，其它源需导入相应日志后才可比较。

截图：`docs/screenshots/19-default-vs-current.png`、`docs/screenshots/20-comparison-located.png`、`docs/screenshots/07-real-search-hyper-threading.png`。

## 二级页面顶部留白

`GeneratorPanel`、`HistoryPanel`、新增`ComparisonPanel`的`ScrollViewer.Margin`统一为`22,18,14,10`（顶部18 DIP，原为0）。真实诊断记录`history_panel_margin=22,18,14,10`、`GENERATOR_PANEL_MARGIN=22,18,14,10`、`COMPARISON margin=22,18,14,10`。最终截图`08-generator-options.png`、`13-history-overview.png`、`19-default-vs-current.png`经目视确认：标题和右上返回按钮与顶部标题栏已留出清晰间隔，无贴边或重叠。

## 复制源路径闪动反馈

`CopyTextAsync` 现在返回是否成功；右键“复制源文件路径”或源标题栏“复制源路径”成功后，复用窗口右下角可访问通知并让对应源卡片青色边框闪动两次（约0.26秒亮、0.14秒暗、0.36秒亮）。失败不闪；源切换或新操作会取消计时；闪动完成后不残留高亮。

真实最终调试副本实测（`release_v150_real_diagnostics.txt`）：

```text
COPY_SOURCE_PATH_FLASH first_pulse=True toast_visible=True toast_text=已复制源文件路径到剪贴板 toast_icon= status=已复制源文件快照路径到剪贴板
CAPTURE 18-copy-source-path-flash.png 2520x1584
COPY_SOURCE_PATH_FLASH_FINISHED highlighted_after=False toast_visible_after=False
COPY_SOURCE_PATH_FLASH_HEADER first_pulse=True toast_visible=True toast_text=已复制源文件路径到剪贴板 status=已复制源文件快照路径到剪贴板
COPY_SOURCE_PATH_FLASH_HEADER_FINISHED highlighted_after=False
```

运行结束后从系统剪贴板实际读回：

```text
D:\workspace\HWBootMaker\menu-studio\tests\release_v120_real_ws\sources\r3c628ab0e39\source\HookeG_BIOS_P02-02W-0S3_1.15.exe
```

截图`docs/screenshots/18-copy-source-path-flash.png`可见左上源卡片的亮青色闪框以及右下角带勾的通知“已复制源文件路径到剪贴板”。同时分别实测了右键“复制源文件路径”（上面前两行）和标题栏“复制源路径”（上面后两行）两个入口，均实际触发闪框/通知并恢复。

## 正式构建与便携启动器

最终产物：

```text
release\BIOSMenuStudio_v1.5.0\BIOSMenuStudio.exe   （目录内唯一文件）
  107,319,296 bytes
  SHA-256 FC8F45248B761AD31DAC747AF0A9CC2777DEF3C2F1524C1D635B8B3637ADB2F3
  FileVersion 1.5.0.0 / ProductVersion 1.5.0-portable-single-file-win11
内嵌负载 zip 107,293,890 bytes / 512 entries
SHA-256 DADC97DEBFA2979D2FA6F7AAB7723D1E66F5E68123132846A25C6FB44789FD36

内层发布：
BIOSMenuStudio.exe   293,376 bytes  7BB9545EF8E6AD518319F7DDD71A0BFB63CFFC0DFCD2BA5B08AF28C452CE8D1B
BIOSMenuStudio.dll   350,208 bytes  6724CF8B07DBA42E87264B500155FE2DB0838E28174ACD48EDCC9A7C1CC8BD38
BIOSMenuStudio.pri 1,383,096 bytes  C1A0DB014FF00323C336524196CF15CB4840A7A41D4A1FF3D13DBF745BEC65EA
BIOSMenuStudio.Core.dll 240,640 bytes 23E0EF0293205570F8A5D613C7F49401DDEFCCC576E50141B904AF6D2B9A8097
engine\BIOSMenuCore.exe 9,928,847 bytes AB6C76F3749AF9E97793D6CF6A0568F493FB86902E4C058D2FD8539F3F476B9B
engine\HWBootMaker.exe 9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

`build_release.ps1`重新发布Release并调用`build_singlefile.ps1 -Version 1.5.0`；外层资源、sidecar与上述哈希一致。`mt.exe`从最终EXE实际提取的清单：`release_v150_launcher_manifest.xml`为asInvoker且无requireAdministrator；`release_v150_inner_manifest.xml`为requireAdministrator且无asInvoker。

用同一最终`Launcher.cs`源码与最终内嵌负载编译仅用于自动化的`LAUNCHER_TEST`副本（不属于发布物），证据`release_v150_portable_singlefile_test.txt`：

```text
test_variant_exe_sha256=DB63753C699F79A915C2E28ADDBE6F6D90B2FEE18CC87A7D257C620A346C88A1
win10_simulated_build=19045 → exit86；adjacent_BIOSMenuStudio_Data_after_win10=False
Windows11-like首次准备 exit0，2.3秒；解出Runtime\v1.5.0 513文件（512运行时+标记）
关键内层二进制全部与publish SHA-256一致；相邻顶层仅Runtime、Workspace
二次准备 exit0，146ms，仍513文件
Program Files\BIOSMenu Studio不存在；LocalAppData\HWBootMaker\MenuStudio不存在
```

边界不变：标准用户自动化无法实际确认最终外层EXE的交互式UAC，因此未以管理员真机点击启动最终外层；相同源码测试副本完成全部非交互分支，正式内层仍由已验证的requireAdministrator机制启动。没有绕过或自动确认UAC。

## 回归与交付证据

- 最终非管理员调试副本（同源Release发布）真实源退出码0、`DIAGNOSTICS_OK`、无`bms-gui-errors.log`。9批日志/9快照/27项修改、应用内证据查看/关闭、历史定位、Full9文件/SREP6文件生成并逐文件SHA校验、E:可移动盘识别与非管理员U盘写入禁用均保持；两个复制入口的闪框/通知也已实测，最终输出哈希详情见`release_v150_real_diagnostics.txt`。
- 全新虚拟源独立workspace回归退出码0：首启引导、选择Performance模拟保存、页签同排/隐藏琥珀标、通知、删除受管记录、侧栏“使用引导”始终回开始页（不保留定位高亮）、开始页“已有源文件”直接定位并高亮后清零均通过；见`release_v150_virtual_diagnostics.txt`、`release_v150_virtual_ledger.json`。
- 最终截图21张在`docs/screenshots`，页脚为`BIOS MENU STUDIO v1.5.0`；补充新截图18/19/20。证据归档：`release_v150_build.txt`、`release_v150_defaults_core_test.txt`、`release_v150_real_diagnostics.txt`、`release_v150_virtual_diagnostics.txt`、`release_v150_virtual_ledger.json`、`release_v150_portable_singlefile_test.txt`、内外层清单XML。
- 构建日志定位`tests\rebuild_v150.txt`，调试构建`tests\gui_build_v150.txt`，启动器测试构建`tests\launcher_test_build.txt`；`release\BIOSMenuStudio_v1.5.0.sha256`与最终EXE实测哈希一致。
