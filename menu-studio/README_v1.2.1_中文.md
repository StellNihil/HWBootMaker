# BIOS Menu Studio v1.2.1

> **追加测试**：已在 2022–2026 年款的华为 / 联想官方 BIOS 更新包上实测，固件浏览解析功能可以正常使用；Intel、AMD 双平台均可解析并浏览固件结构，但尚未进行真机测试。目前真实的全功能平台测试仅在 HKFG-XX 平台确认完成。

原生 WinUI 3 的 BIOS 菜单浏览器：能从真实升级固件生成可启动的 EFI 与 SREP 配置，也能读取原“一键解锁 / 获取BIOS状态”工具留下的日志，把解锁证据和已保存设置的变化对应回固件自己的菜单并保留历史。

![真实1.15生成Full套件](docs/screenshots/09-generated-full-efi-config.png)

> **v1.2.1 修复**：修改记录页的“查看日志证据”改为应用内只读查看器，直接读取受管证据副本，不再调用或启动 `explorer.exe`；因此不会出现资源管理器 `0xc0000142` 或无权限错误。其他原先打开资源管理器的按钮改为复制路径到剪贴板，应用不再启动任何外部程序来显示文件。

## 使用

1. 解压后运行 `BIOSMenuStudio.exe`，保留整个文件夹。
2. 首次启动进入简短引导。选择“导入 BIOS 并开始”或“先浏览虚拟 BIOS 演示”。之后点左下角 **使用引导**：已有解析完成的源时，不再跳回启动页，而是留在/进入源文件库，选中当前源并把已有解析源短暂高亮；没有可用源时才重新显示引导。
3. 导入真实固件后：
   - 中央直接显示真实页签、子菜单与设置值；
   - 点击设置项才按需打开右侧详情，技术详情默认折叠；
   - 点击顶部 **生成 EFI / 配置**，选择候选和模式，生成到该源独立 `outputs` 目录。
4. 右键左侧源记录可删除。只删除本应用管理的快照、菜单、生成输出和模拟状态，不删除原始文件。
5. 在真实固件页点击顶部 **修改记录**，再点 **导入日志文件夹**，选择原工具U盘根目录或历史采集归档目录。

## 界面

- **主区优先**：侧栏收窄至244，检查器只在点击设置项时覆盖显示，不再挤压中央菜单。
- **层级切换动画**：切换页签、进入子菜单、返回上级、搜索定位时，菜单页面滑入并淡入；窗口右下角独立浮现类似 Windows 通知的提示卡（如“切换页签 · Boot”“已定位 · CPU Configuration”），约1.45秒后淡出，不占用或遮挡页面动画控件。
- **隐藏菜单同一行**：固件表隐藏的 FormSet 不再单独分组，也没有额外展开层级；它们直接排在普通页签后，以琥珀色、锁图标和“隐藏”徽标提示。变量偏移、条件表达式、IFR 来源仍放在“显示技术详情”里。
- **真实导航**：点击 Ref 子菜单进入下一级，支持面包屑与返回；搜索可直接定位全部页面中的设置（含隐藏 FormSet），命中隐藏页时对应页签显示琥珀色选中高亮。
- **真实源只读**：界面显示的是 IFR 的固件默认声明，不是当前 NVRAM 值，不写固件或硬件。
- **修改可追溯**：历史批次记录解锁版本、内存补丁偏移、自动回采流程、状态快照及相邻快照间的字段变化；点击“定位”可跳回对应 BIOS 页面，检查器用琥珀色显示该次历史采集值，并明确区分固件 IFR 默认值。

![引导页](docs/screenshots/00-guide-first-run.png)

![已有解析源时使用引导直接定位并高亮](docs/screenshots/11-guide-existing-source-highlight.png)

## 解锁日志与修改记录

点顶部 **修改记录 → 导入日志文件夹**。可选择一个采集批次、原工具U盘根目录，或包含多个时间戳批次的历史归档父目录；自动识别：

- `SREP.log`：补丁版本、目标映像、命中偏移与 `Patched` 标记；明确标注为**仅当次启动的内存补丁，不改写 SPI**。
- `TOOLDIAG.TXT`、`TOOLAUTO.TXT`（兼容历史 `TOOLDIAG_*.txt`）：一次 BootNext 武装、pending marker、自动回采、实际加载的采集器、失败状态。
- `BIOSSTATE.PAK`（校验整体/逐条 CRC32 并读取内嵌变量）或 `BIOSSTATE\MANIFEST.TSV + *.bin + READER.TXT` 原始变量目录；`HWBOOT_KIT.json` 如存在则读取所用工具版本、候选与输入哈希。

**自动对应版本**：优先用 `HWBOOT_KIT.json` 的输入 SHA-256 与源记录精确匹配；否则读取 `READER.TXT` 的 `firmware_revision`（本样本 `0x00010015 → BIOS 1.15`）匹配文件名中的版本。若所选批次既无版本也无输入哈希，则归入当前选中的真实源，并在记录中写明依据。若日志明确指向另一版本而库中没有对应已解析真实源，会拒绝误归档并提示先导入该版本。

**状态解码与修改比较**：把可用 UEFI 变量按真实菜单目录的 VarStore/GUID、偏移、位宽和选项解码；1.15 样本从 18 个可用变量（共捕获 22 个条目）映射出 **4,117 个菜单字段**。通用解码使用内嵌的已知性能字段映射加强 72 个字段的名称/单位/解释，结果与原状态读取器的 72 项原始值、标签和解码文本逐项一致；其余字段只采用目录中明确的定义。每个快照与**同一固件上一个时间批次**比较，按采集时间排序；补录较旧日志会自动重算基线及相邻差异。相同指纹重复导入不会追加。

真实历史归档（9 个批次、9 份快照）验证结果：

- 5 个批次含 SREP 内存解锁成功证据，启动器版本覆盖 v1.2 → v3.1-auto，PAK 自动回采模式验证到 v3.1。
- 16:25 为基线；17:19 相对基线有 22 项已保存字段变化；17:58 有 2 项；19:31 相对 17:58 有 3 项；共 **27 项菜单字段变化**，全部落在实际变化的原始变量字节中，无未映射的原始变量差异。旧工具的 72 字段白名单只覆盖其中一部分，本列表是更完整的目录解码结果。
- 这些是相邻 BIOSSTATE 快照之间观察到的 NVRAM 已保存值差异，可能来自 SREP 解锁后的 BIOS 设置保存或其他固件行为；不把它们一概归因成 SREP 直接写入。SREP 自身仍只被记录为运行时内存补丁。

真实样本中的一项归因示例：`ConfigTDP Level1 Power Limit 1`（`CpuSetup+0x65`，Question `0x17d`）从 60000（60.000 W）变为 55000（55.000 W）。点记录中的 **定位** 后会打开真实固件隐藏的 `Advanced › Power & Performance › … › Config TDP Configurations` 并选中对应 `Power Limit 1`，检查器显示“历史采集值 · 2026-12-25 19:31 BIOSSTATE 快照 = 55000”，并说明固件 IFR 默认声明为 0。整个查看过程只读，不写硬件。

![修改记录与解锁日志](docs/screenshots/13-history-overview.png)

![从修改记录定位到真实菜单项及历史采集值](docs/screenshots/15-history-located-menu.png)

证据副本保存在对应源记录受管目录内；每个批次保留日志/快照原件副本和 SHA-256，原文件夹不被改写。点事件卡右下角 **查看日志证据**，在应用内只读查看器中选择文件：文本日志/清单/JSON直接预览，PAK和原始 `.bin`显示十六进制与ASCII预览；可一键复制当前内容或证据文件路径，全程不启动资源管理器或其他外部程序。删除该源记录时会一并删除它的受管历史，但不删除原日志。

## 生成 EFI 与配置

导入后解析器会列出可生成的 SREP 候选及验证等级。真实1.15：

| 候选 | 状态 | 结果 |
|---|---|---|
| `C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC` | 已验证配方 | 默认选中，可生成正式套件 |
| `C1E0B01A-607E-4B75-B8BB-0631ECFAACF2` | 未验证候选 | 默认不生成；必须输入 `UNDERSTAND`，仅草稿 |

两种模式：

- **Full · v3.1**：`BOOTX64.EFI`（高分辨率启动器）、`SREP.EFI`、`BIOSSTATE.EFI`、`BIOSAUTO.EFI`、3份相同的 `SREP_Config.cfg`、README、清单；共9个文件。
- **SREP · 直启**：`EFI\BOOT\BOOTX64.EFI`=`SREP.EFI`、3份配置、README、清单；共6个文件。

结果显示真实输出目录、每个文件的类型/大小/SHA 前缀，并可“复制输出目录路径”。历史输出按源、按批次独立保存。生成调用冻结的 HWBootMaker v1.0.0 引擎，逐文件回读 SHA-256；不刷写 BIOS，不自动写U盘。

![生成选项](docs/screenshots/08-generator-options.png)

Release 实测真实1.15：

- Full：4个EFI + 3份配置 + 清单 + README = **9文件，全部哈希匹配**。启动器 `BOOTX64.EFI` SHA-256 `D13728B5…BD01D00B`，SREP `53375D86…F7DCD6`。
- SREP：1个EFI + 3份配置 + 清单 + README = **6文件，全部哈希匹配**；启动器 `BOOTX64.EFI` SHA-256 `53375D86…F7DCD6`。
- 三份配置均为173字节，SHA-256 `830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA`。
- 未验证候选无确认被核心拒绝，输出数仍为0；虚拟源不生成真实套件。

## 菜单仿真范围

真实1.15导入后实际还原：**8个Setup FormSet（6可见、2隐藏）、210个Form、4460个问题项、8283个选项**。六个默认可见页签 `Main / Advanced / Security / Power / Boot / Exit` 与隐藏的 `Main`、完整 `Advanced` **全部在同一行**；两个隐藏页签用琥珀色锁标和“隐藏”徽标区分，点击即可进入查看，仅静态查看，未执行解锁。

内置 [VirtualDemo_BIOS_1.0.vbios.json](VirtualBIOS/VirtualDemo_BIOS_1.0.vbios.json) 是合成的交互演示，91,718字节，SHA-256 `F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122`。它有5个可见中文页签和一个隐藏演示页签，六者也在同一行，隐藏演示页以琥珀色锁标呈现；虚拟源可修改模拟值并保存在本地台账，真实源不可模拟。虚拟样本不是真实固件，不启动、不刷写、不生成真实 EFI。

![虚拟BIOS模拟](docs/screenshots/03-virtual-power-simulated.png)

## 目录与身份

工作区默认 `%LOCALAPPDATA%\HWBootMaker\MenuStudio`，不可写时回退程序旁 `Workspace\`。

```text
<workspace>\sources\<recordId>\
  source\<源快照>
  catalog\menu_catalog.json                虚拟演示
  artifacts\menu_catalog.json             真实菜单目录
  artifacts\fwatlas\report.json           候选、验证等级、扫描报告
  artifacts\ifr_work\...                  真实IFR文本
  outputs\<时间>_<profile>_<GUID>\         生成的EFI、SREP配置与清单
  history\unlock_history.json             此源的解锁/状态批次与修改时间线
  history\events\<批次>\evidence\...      原始日志/PAK或原始变量的受管副本
  history\events\<批次>\snapshot.json     解码后的变量与字段，用于重算相邻差异
```

本发布包：

```text
BIOSMenuStudio.exe           v1.2.1  292,864 bytes
  SHA-256 C3A44BAC735C779F0E1FDD24159CA63D2ED3CE3C0EA167D891BEEED592449286
BIOSMenuStudio.dll                   325,632 bytes
  SHA-256 0B33704C68595ADD9DA5D6AFC5BA57B7FF0675E1230F05D35EC883186358422D
BIOSMenuStudio.Core.dll              227,840 bytes
  SHA-256 F7C96AB2F7AA14F74C9A11AAAD7CE4DEAE338D404C92AD54D87B8432C9A34564
engine\BIOSMenuCore.exe      菜单重建后台
  SHA-256 D407F9A9970B0FA2543C35729181D36B02736C32BBA664C3CACFAE762E6FB7E2
engine\HWBootMaker.exe       冻结EFI/配置生成引擎 v1.0.0
  SHA-256 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

## 边界

- 仅对真实 HKFG-XX 官方1.15配方做过完整端到端验证；其它固件会解析候选，但未验证的只能生成警告草稿。
- 菜单是 HII/IFR 静态还原；动态日期/时间等显示为运行时值，条件默认不求值，只作为徽标保留。
- 日志分析只理解原工具已知的 `SREP.log`、启动器诊断、`BIOSSTATE.PAK` v1、`BIOSSTATE` 原始变量目录与 `HWBOOT_KIT.json`。损坏/截断的PAK会报告CRC或格式错误，不生成修改结论；日志未携带版本且存在多个真实源时需先在源文件库选中目标源。通用字段解码仅覆盖当前目录中明确的8/16/32/64位数值、单选项及开关，文本/列表等不猜测。
- 修改记录反映采集到的 NVRAM 已保存变量差异，不推断EC、MSR或当时实际功耗表现，也不证明某项变化一定由解锁工具直接造成。
- GUI 不提供格式化/写入U盘。生成的套件目录可交给既有 HWBootMaker 流程；错误候选、错误固件或真实硬件设置风险仍需自行承担。

完整 Release 诊断、解码核对、27项修改、乱序补录重算、重启持久化、生成文件哈希及此前界面回归见 `verification\VERIFICATION_v1.2.0.md`；v1.2.1证据查看器修复与无外部Shell启动验证见 `verification\VERIFICATION_v1.2.1.md`。源码在 `source\`，重建脚本 `source\build_release.ps1`。
