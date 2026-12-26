# BIOS Menu Studio v1.1.2

> **追加测试**：已在 2022–2026 年款的华为 / 联想官方 BIOS 更新包上实测，固件浏览解析功能可以正常使用；Intel、AMD 双平台均可解析并浏览固件结构，但尚未进行真机测试。目前真实的全功能平台测试仅在 HKFG-XX 平台确认完成。

原生 WinUI 3 的 BIOS 菜单浏览器，同时能从真实升级固件生成可启动的 EFI 与 SREP 配置。

![真实1.15生成Full套件](docs/screenshots/09-generated-full-efi-config.png)

## 使用

1. 解压后运行 `BIOSMenuStudio.exe`，保留整个文件夹。
2. 首次启动进入简短引导。选择“导入 BIOS 并开始”或“先浏览虚拟 BIOS 演示”。之后点左下角 **使用引导**：已有解析完成的源时，不再跳回启动页，而是留在/进入源文件库，选中当前源并把已有解析源短暂高亮；没有可用源时才重新显示引导。
3. 导入真实固件后：
   - 中央直接显示真实页签、子菜单与设置值；
   - 点击设置项才按需打开右侧详情，技术详情默认折叠；
   - 点击顶部 **生成 EFI / 配置**，选择候选和模式，生成到该源独立 `outputs` 目录。
4. 右键左侧源记录可删除。只删除本应用管理的快照、菜单、生成输出和模拟状态，不删除原始文件。

## 界面

- **主区优先**：侧栏收窄至244，检查器只在点击设置项时覆盖显示，不再挤压中央菜单。
- **层级切换动画**：切换页签、进入子菜单、返回上级、搜索定位时，菜单页面滑入并淡入；窗口右下角独立浮现类似 Windows 通知的提示卡（如“切换页签 · Boot”“已定位 · CPU Configuration”），约1.45秒后淡出，不占用或遮挡页面动画控件。
- **隐藏菜单同一行**：固件表隐藏的 FormSet 不再单独分组，也没有额外展开层级；它们直接排在普通页签后，以琥珀色、锁图标和“隐藏”徽标提示。变量偏移、条件表达式、IFR 来源仍放在“显示技术详情”里。
- **真实导航**：点击 Ref 子菜单进入下一级，支持面包屑与返回；搜索可直接定位全部页面中的设置（含隐藏 FormSet），命中隐藏页时对应页签显示琥珀色选中高亮。
- **真实源只读**：界面显示的是 IFR 的固件默认声明，不是当前 NVRAM 值，不写固件或硬件。

![引导页](docs/screenshots/00-guide-first-run.png)

![已有解析源时使用引导直接定位并高亮](docs/screenshots/11-guide-existing-source-highlight.png)

## 生成 EFI 与配置

导入后解析器会列出可生成的 SREP 候选及验证等级。真实1.15：

| 候选 | 状态 | 结果 |
|---|---|---|
| `C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC` | 已验证配方 | 默认选中，可生成正式套件 |
| `C1E0B01A-607E-4B75-B8BB-0631ECFAACF2` | 未验证候选 | 默认不生成；必须输入 `UNDERSTAND`，仅草稿 |

两种模式：

- **Full · v3.1**：`BOOTX64.EFI`（高分辨率启动器）、`SREP.EFI`、`BIOSSTATE.EFI`、`BIOSAUTO.EFI`、3份相同的 `SREP_Config.cfg`、README、清单；共9个文件。
- **SREP · 直启**：`EFI\BOOT\BOOTX64.EFI`=`SREP.EFI`、3份配置、README、清单；共6个文件。

结果显示真实输出目录、每个文件的类型/大小/SHA 前缀，并可“打开输出文件夹”。历史输出按源、按批次独立保存。生成调用冻结的 HWBootMaker v1.0.0 引擎，逐文件回读 SHA-256；不刷写 BIOS，不自动写U盘。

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
```

本发布包：

```text
BIOSMenuStudio.exe           v1.1.2  292,864 bytes
  SHA-256 535F8744D40BFB4AB3B738DA8E8356CBA73864325C480BC667C6A19142BEAA62
BIOSMenuStudio.dll                   290,304 bytes
  SHA-256 A335EA984C233C8F0234E9EC4E8B12F11640C72FD3A4F970C684A93FCF4A334E
BIOSMenuStudio.Core.dll               89,088 bytes
  SHA-256 7BBED42C3F4559996A2159A71F4465C6A83A039BE94CF95CD60D2A02F91E0B96
engine\BIOSMenuCore.exe      菜单重建后台
  SHA-256 06449A6BA970BD4E83AFBF56C3BD3C2E0E31B5E6C7DA0BCA9B34571324E1E0B2
engine\HWBootMaker.exe       冻结EFI/配置生成引擎 v1.0.0
  SHA-256 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

## 边界

- 仅对真实 HKFG-XX 官方1.15配方做过完整端到端验证；其它固件会解析候选，但未验证的只能生成警告草稿。
- 菜单是 HII/IFR 静态还原；动态日期/时间等显示为运行时值，条件默认不求值，只作为徽标保留。
- GUI 不提供格式化/写入U盘。生成的套件目录可交给既有 HWBootMaker 流程；错误候选、错误固件或真实硬件设置风险仍需自行承担。

完整 Release 诊断、生成文件哈希、删除、首次引导、智能高亮、通知坐标和内联页签测试见 `verification\VERIFICATION_v1.1.2.md`。源码在 `source\`，重建脚本 `source\build_release.ps1`。
