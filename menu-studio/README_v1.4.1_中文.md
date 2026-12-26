# BIOS Menu Studio v1.4.1 · Windows 11 便携单文件版

> **追加测试**：已在 2022–2026 年款的华为 / 联想官方 BIOS 更新包上实测，固件浏览解析功能可以正常使用；Intel、AMD 双平台均可解析并浏览固件结构，但尚未进行真机测试。目前真实的全功能平台测试仅在 HKFG-XX 平台确认完成。

原生 WinUI 3 的 BIOS 菜单浏览器：能从真实升级固件生成可启动的 EFI 与 SREP 配置，也能读取原“一键解锁 / 获取BIOS状态”工具留下的日志，把解锁证据和已保存设置的变化对应回固件自己的菜单并保留历史。

![真实1.15生成Full套件](docs/screenshots/09-generated-full-efi-config.png)

> **v1.4.1**：分发物仍是**一个干净的 `BIOSMenuStudio.exe`**，旁边不需要任何DLL或运行时文件。首次启动只会在EXE同目录创建一个 `BIOSMenuStudio_Data` 文件夹，所有需要留存的东西都放在里面：`Runtime\v1.4.1`是内嵌且SHA-256校验过的程序运行时缓存；`Workspace`保存原固件快照、解析菜单、生成的EFI/配置、模拟状态、导入日志证据、解码状态和固件修改历史。**不写 `Program Files`，不写 `LocalAppData`，不往系统盘丢缓存或数据。**

> 便携说明：首次启动由普通权限在EXE旁解出运行时（本机冷启动约5–12秒，受 Defender 扫描影响），之后复用缓存（实测准备约0.17秒），然后只弹一次UAC启动主程序。只移动EXE到新位置等于全新数据目录；备份/迁移请整体保留它旁边的 `BIOSMenuStudio_Data`。若EXE所在目录不可写，会提示移到可写文件夹，不会改存系统盘。

> 保留v1.3.1的原生文件/文件夹选择器：不再使用提权后会被拒绝的WinRT Picker；保留启动提权、一键制作工具U盘、日志历史与应用内只读证据查看。

## 使用

1. **只下载一个干净的 `BIOSMenuStudio.exe` 即可运行**，无需解压其他文件。建议放在自己可写、可备份的普通文件夹（例如 `D:\Tools\BIOSMenuStudio\`）。Windows 11上会弹出一次UAC，请选择“是”授予管理员权限；制作工具U盘需要该权限。Windows 10不支持运行，只会显示需要补充.NET环境的提示，不创建数据目录。
2. 首次启动进入开始页。选择“导入 BIOS 并开始”或“先浏览虚拟 BIOS 演示”。左下角简化为单个 **使用引导** 按钮，点击始终返回开始页；开始页的“已有源文件，直接进入源文件库”仍可定位并短暂高亮已有解析源。
3. 导入真实固件后：
   - 中央直接显示真实页签、子菜单与设置值；
   - 点击设置项才按需打开右侧详情，技术详情默认折叠；
   - 点击顶部 **生成 / 制作 U 盘**，选择候选和模式，生成到该源独立 `outputs` 目录；同一页第3节可直接写入工具U盘。
4. 右键左侧源记录可删除。只删除本应用管理的快照、菜单、生成输出和模拟状态，不删除原始文件。
5. 在真实固件页点击顶部 **修改记录**，再点 **导入日志文件夹**，选择原工具U盘根目录或历史采集归档目录。

## 界面

- **主区优先**：侧栏收窄至244，检查器只在点击设置项时覆盖显示，不再挤压中央菜单。
- **简洁界面**：侧栏底部已删除“独立源台账”标题、工作区路径和相关冗余按钮，只保留“使用引导”；标题栏删除 `REAL HII / IFR` 标记，只留应用名与“固件菜单结构浏览器”。
- **层级切换动画**：切换页签、进入子菜单、返回上级、搜索定位时，菜单页面滑入并淡入；窗口右下角独立浮现类似 Windows 通知的提示卡（如“切换页签 · Boot”“已定位 · CPU Configuration”），约1.45秒后淡出，不占用或遮挡页面动画控件。
- **隐藏菜单同一行**：固件表隐藏的 FormSet 不再单独分组，也没有额外展开层级；它们直接排在普通页签后，以琥珀色、锁图标和“隐藏”徽标提示。变量偏移、条件表达式、IFR 来源仍放在“显示技术详情”里。
- **真实导航**：点击 Ref 子菜单进入下一级，支持面包屑与返回；搜索可直接定位全部页面中的设置（含隐藏 FormSet），命中隐藏页时对应页签显示琥珀色选中高亮。
- **真实源只读**：界面显示的是 IFR 的固件默认声明，不是当前 NVRAM 值，不写固件或硬件。
- **修改可追溯**：历史批次记录解锁版本、内存补丁偏移、自动回采流程、状态快照及相邻快照间的字段变化；点击“定位”可跳回对应 BIOS 页面，检查器用琥珀色显示该次历史采集值，并明确区分固件 IFR 默认值。

![引导页](docs/screenshots/00-guide-first-run.png)

![使用引导始终返回开始页](docs/screenshots/11-start-page.png)

![开始页直接进入已有源文件库并短暂高亮](docs/screenshots/12-library-highlight.png)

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

## 一键制作工具U盘

真实固件页点击 **生成 / 制作 U 盘**，选好已验证候选、Full或SREP模式后，到第3节：

1. 应用调用冻结的 `HWBootMaker.exe list-drives --json`，只列出Windows报告为可移动的U盘；下拉框选择目标盘，点“刷新U盘”可重新检测。
2. **FAT32 U盘直接制作**：默认勾选“替换旧工具文件（只处理工具已知文件，保留其他文件）”，点 **一键制作工具 U 盘**。引擎生成并写入所选模式套件，逐文件回读校验，成功后显示 `USB KIT READY · … · N 个文件已写入并回读校验` 和U盘卷标。
3. **非FAT32或需要清空时**：先备份U盘数据，再勾选“先格式化为 FAT32（会清空整个U盘）”。点击制作后弹出独立确认框，必须输入目标盘符（如 `E:`）才能继续；取消不会执行任何写入或格式化。格式化固定卷标 `BIOSTOOL`，只允许≤32GiB的可移动盘，系统盘/固定盘一律拒绝。
4. 未验证候选仍须先输入 `UNDERSTAND`；工具U盘同样只写已验证或明确确认的草稿，不会把固件刷写到SPI。

**提权与安全护栏**：Release清单嵌入 `requestedExecutionLevel level="requireAdministrator"`，启动即请求UAC。后台Core在列出盘符和写入前也检查当前令牌；普通权限下按钮禁用并明确提示从发布版EXE重新启动，不会以半权限静默失败。实际写入仍由原先冻结的HWBootMaker引擎校验 `GetDriveType==DRIVE_REMOVABLE`、系统盘、FAT32、精确 `--erase-yes` 与写入回读。应用不自动格式化或写入，必须由用户选择盘并点击制作。

自动化测试环境本身不是管理员：因此UI回归使用条件编译的asInvoker测试副本验证了E:可移动盘枚举、目标信息、按钮禁用、格式化警告和参数构造；Release正式EXE已提取清单确认 `requireAdministrator=True`、不含asInvoker。非管理员写入被Core明确拦截。管理员真机写入/格式化本轮未自动触发；原冻结引擎的普通写入回读路径此前已真机验证，详见 [v1.3.0验证记录](verification/VERIFICATION_v1.3.0.md)。

## 菜单仿真范围

真实1.15导入后实际还原：**8个Setup FormSet（6可见、2隐藏）、210个Form、4460个问题项、8283个选项**。六个默认可见页签 `Main / Advanced / Security / Power / Boot / Exit` 与隐藏的 `Main`、完整 `Advanced` **全部在同一行**；两个隐藏页签用琥珀色锁标和“隐藏”徽标区分，点击即可进入查看，仅静态查看，未执行解锁。

内置 [VirtualDemo_BIOS_1.0.vbios.json](VirtualBIOS/VirtualDemo_BIOS_1.0.vbios.json) 是合成的交互演示，91,718字节，SHA-256 `F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122`。它有5个可见中文页签和一个隐藏演示页签，六者也在同一行，隐藏演示页以琥珀色锁标呈现；虚拟源可修改模拟值并保存在本地台账，真实源不可模拟。虚拟样本不是真实固件，不启动、不刷写、不生成真实 EFI。

![虚拟BIOS模拟](docs/screenshots/03-virtual-power-simulated.png)

## 目录与身份

交付物在分发时只有一个EXE。首次运行后在它旁边生成唯一数据目录：

```text
BIOSMenuStudio.exe                     ← 干净的单文件本体
BIOSMenuStudio_Data\
  Runtime\v1.4.1\                      ← 可重建的运行缓存（内嵌负载SHA-256核对）
  Workspace\                           ← 全部持久数据，请备份此目录
    sources\<recordId>\source\...      原固件快照
    sources\<recordId>\...\artifacts\  解析目录、候选与IFR
    sources\<recordId>\outputs\...     生成的EFI、配置、清单
    sources\<recordId>\history\...     导入日志证据、状态快照、修改历史
    runtime-temp\                       引擎临时目录
    library.json                       独立源台账、模拟选择等状态
```

主程序被明确传入 `--workspace "<EXE目录>\BIOSMenuStudio_Data\Workspace"`，直接不带参数启动的内部程序也默认用自身旁边`Workspace`；代码已移除`LocalAppData`默认路径。运行时资产与用户持久数据都在同一便携文件夹中，没有系统盘固定位置。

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

本单文件发布物：

```text
BIOSMenuStudio.exe           v1.4.1  107,313,152 bytes  (干净单文件)
  SHA-256 E683B0661F02778DDDD0A86C31F3776FFA8B2AD58EA70205420C4F8F6358719D
```

外层启动器自身为原生.NET Framework 4.x可执行文件，内嵌完整WinUI 3自包含运行时（含菜单Core与HWBootMaker生成引擎）。主程序发布EXE仍为 `requireAdministrator`，由启动器在Windows 11通过一次UAC `runas`后启动；启动器本身先判断系统，Windows 10不会进入提权或解压。

## 边界

- 仅对真实 HKFG-XX 官方1.15配方做过完整端到端验证；其它固件会解析候选，但未验证的只能生成警告草稿。
- 菜单是 HII/IFR 静态还原；动态日期/时间等显示为运行时值，条件默认不求值，只作为徽标保留。
- 日志分析只理解原工具已知的 `SREP.log`、启动器诊断、`BIOSSTATE.PAK` v1、`BIOSSTATE` 原始变量目录与 `HWBOOT_KIT.json`。损坏/截断的PAK会报告CRC或格式错误，不生成修改结论；日志未携带版本且存在多个真实源时需先在源文件库选中目标源。通用字段解码仅覆盖当前目录中明确的8/16/32/64位数值、单选项及开关，文本/列表等不猜测。
- 修改记录反映采集到的 NVRAM 已保存变量差异，不推断EC、MSR或当时实际功耗表现，也不证明某项变化一定由解锁工具直接造成。
- 工具U盘格式化会永久清空所选可移动盘；替换模式只处理工具已知文件，不备份U盘内其他数据。写入前请备份并核对盘符；错误候选、错误固件或真实硬件设置风险仍需自行承担。
- 单文件版仅支持Windows 11（内部版本≥22000）。Windows 10只显示“需要补充对应.NET环境”的提示并退出，不创建数据目录、不运行主程序；升级到Windows 11后可直接运行该单文件，无需另装.NET或Windows App Runtime。首次启动在EXE旁创建约228MiB运行缓存及`Workspace`，以后不会再次解压；清除`Runtime`缓存可回收空间，下次会从单EXE重建。

完整验证见 `verification\VERIFICATION_v1.4.1.md`：相邻便携目录实测、单文件嵌入负载哈希、运行时提取与缓存复用、Windows 10仅提示分支、无`Program Files`/`LocalAppData`写入、默认Workspace实测，以及此前的日志分析、U盘制作和原生选择器修复。
