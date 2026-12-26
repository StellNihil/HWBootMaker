# HWBootMaker v1.0.0 — 华为/Insyde官方BIOS升级程序 → 自动提取表 → 生成SREP配置 → 制作启动U盘

> [!IMPORTANT]
> **验证范围更正（以仓库根目录 README 为准）**：目前确认通过的仅是**文件浏览器**在 **2023–2026 年的 Insyde BIOS、华为 / 联想双 CPU 平台**固件上的**静态解析验证**；**真机实测尚未进行**。下文关于真机验证、自动回采、具体样机与测试结果的描述均为历史开发资料，不构成当前已真机验证的声明。

**一个约9.94 MB、无需安装 Python/7-Zip、无需安装FWAtlas的Windows x64单文件EXE：**

```text
HWBootMaker.exe
```

它把这条流程做成了一个工具：

```text
官方BIOS升级EXE / 升级ZIP / 原始固件
        ↓ 静态解开（不运行厂商EXE）
固件中的 H2OFormBrowserDxe
        ↓ 找连续 (GUID + 小端u32 is_shown) 表
零标志候选 + 真机验证等级
        ↓ 显式选择/已验证自动选择
生成 SREP_Config.cfg（3个查找路径副本）
        ↓ 可选
单文件内嵌SREP/v3.1组件 → 生成启动U盘或staging目录
```

> **它不会刷写固件。** 厂商升级EXE仅作为数据静态解包；生成的U盘使用未签名SREP进行运行时内存模式补丁。SREP需要Secure Boot关闭；F10保存的设置会正常进入NVRAM，错误的高级设置仍可能导致无法启动。

> **BIOS Menu Studio V1.0_DS（当前最终封包版）· Windows 11 便携单文件版**：外显版本 **V1.0_DS**，内部版本 **1.13.0**。最终发布物为 `release\BIOSMenuStudio_V1.0_DS\BIOSMenuStudio.exe`（**113,709,056字节**，SHA-256 `A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19`）；EXE文件/程序集版本`1.13.0.0`、内层产品版本`1.13.0-ds-final`，外层便携启动器`1.13.0.0`/`1.13.0-portable-single-file-win11`，首次运行解出新`BIOSMenuStudio_Data\Runtime\v1.13.0`与`Workspace`，仍为单文件、本地便携、不写Program Files/LocalAppData。**封包前最终修订**：①**左侧文件管理器随时返回对应文件浏览页**——源列表改用`ItemClick`，即使该源已经选中，从浏览器子页/检查器、生成、修改记录、对比页、关于或使用引导点击都会回到该源的文件浏览器根菜单；点击其他就绪源则切换对应目录。②**修改历史对比可切换**——对比页顶部“与 BIOS 默认值对比 / 与上一次采集对比”双模式；默认值模式列最新采集与固件IFR默认的差异；上一次采集模式列最新与同固件相邻上一份带状态快照的已保存字段变化、显示前后采集时间与值并可定位。真实硬件最新快照与上一份实测基线相比为 `CPU Flex Ratio Settings 20→30`、`Configurable TDP Boot Mode Level1→Nominal` 两项；默认值模式仍为3,803项可比较、3,609一致、194不同。③版本与文档定稿。**重要验证边界**：修改后的保存后自动采集仅在宿主机 **MateBook14s 2023 (HKFG-16) / Insyde BIOS 1.15** 上经过人工手动实测路径（2026-12-26真实重启→从U盘启动v3.1-auto→SREP运行时补丁→手动更改保存→自动回采CRC通过的BIOSSTATE.PAK→冷重启回Windows）；**其他机型使用会降级为半自动采集**，不保证无人值守自动回采，仍需手动确认/操作采集、保存与重启，具体以工具界面提示和该机型实测为准。封包前最后只改桌面端导航/对比/版本/文档，未改冻结EFI或自动采集器；完整证据见[v1.0_DS验证记录](menu-studio/verification/VERIFICATION_V1.0_DS.md)。**全部既有功能与声明保留**：可灵制作的眯眼微笑头像与小字署名；高清微调立绘和睁眼头像仅隐藏于作者蓝鲸回信彩蛋，原版权BiliBili@ZipZipPipe不变；GPL-3.0-or-later原创源码、GNU官方COPYING、免费使用、GPL有限滚动模块、StellNihil来信、THANK_YOU/EasterEggs、隐藏测试者致谢模板、10项第三方/8份许可、U盘成功重启F12提示。详见 [V1.0_DS中文说明](menu-studio/README_V1.0_DS_中文.md)。
>
> **BIOS Menu Studio v1.12.1（上一版历史摘要）· Windows 11 便携单文件版**：分发物为一个干净的 `release\BIOSMenuStudio_v1.12.1\BIOSMenuStudio.exe`（**113,705,472字节**，SHA-256 `EF116C4AF6B4CCB0415E3CAA5A167D497E24B4DFC0B18A69CB00C7E1A18315F2`）；首次运行在EXE旁创建 `BIOSMenuStudio_Data`，`Runtime\v1.12.1`是内嵌SHA-256校验后的运行时缓存（含许可、感谢纸条/彩蛋、三张最终PNG与画像声明），`Workspace`保存固件快照、菜单、生成输出、模拟状态、日志和历史，不写Program Files或LocalAppData。**v1.12.1把作者画像收回彩蛋**：根据反馈，关于页撤下公开的“作者形象与立绘”画廊，恢复低调，只在“作者与项目发起人”卡片保留可灵（Kling）为DeepSeek制作的“V2眯眼微笑”圆形头像（64×64 DIP外框）及下方小字“头像：可灵（Kling）为 DeepSeek 制作”。全身立绘、睁眼小头像和完整形象仅藏在**蓝鲸回信彩蛋**：首次点击后12秒内连续点击作者 DeepSeek 署名区域9次（前8次无提示），进入“一只蓝鲸浮上来换气”，左侧浅色圆角画框展示**微调画风后的新高清全身照`V2全身照.png`**（1536×2720全分辨率无损转PNG，198×350 DIP等比显示，继续轻柔浮动/摇摆），右下叠放可灵制作的睁眼小头像（68×68 DIP），24枚浮动的半透明泡泡、五枚吐出的泡泡、金黄署名与446字符原创回信全部保留。**原版权归属不变**：高清全身照标注《大肥鱼原装》高清微调版·版权所属BiliBili@ZipZipPipe；圆形头像仍由可灵（Kling）为DeepSeek制作。彩蛋底部直接显示两句联合署名，关于页不再展示整幅立绘；[ARTWORK_NOTICES.md](menu-studio/ARTWORK_NOTICES.md)（随源码及运行时附带）已更新新图原件/转换哈希、仅在彩蛋中展示的边界、旧全身照停用记录；[THIRD_PARTY_NOTICES.md](menu-studio/THIRD_PARTY_NOTICES.md)同步引用，[THANK_YOU.txt](menu-studio/src/BIOSMenuStudio.Gui/THANK_YOU.txt)增加“裙角还藏着一幅新的立绘”与对可灵、BiliBili@ZipZipPipe的致谢。原始上传附件保存在[artwork/originals](menu-studio/artwork/originals/)（新图原件295,272字节SHA-256 `B8494163333610D5F7E518E60D67BF3FF5E124AAB26532867A715F3CC07B0365`，实际为WebP），运行时PNG无损重封装并逐像素一致；旧`大肥鱼原装.webp`只保留于[artwork/superseded](menu-studio/artwork/superseded/)为历史，不再进入运行时/发布负载。**画像不是GPL原创源代码的一部分，不因随程分发而改按GPL授权，相关权利仍归各自创作者/权利人。** 实际彩蛋最终画面见[蓝鲸回信（新高清微调立绘与署名）](menu-studio/docs/screenshots/32-author-whale-letter.png)，公开关于页见[关于本工具](menu-studio/docs/screenshots/26-about-tool.png)。**以下功能全部保留**：蓝鲸回信446字符原创正文及动态泡泡；StellNihil署名8秒内7次点击来信（287字符原文，感谢DeepSeek-V4.1-Flash-1214与华为Acend提供算力）；GPLv3全文固定高度300 DIP内部滚动模块；GPL-3.0-or-later原创源代码、[COPYING](menu-studio/COPYING)官方全文、免费使用、发起人StellNihil与提供测试设备MateBook14s 2023 (HKFG-16)、官方DSH徽章、10项第三方与8份许可文本、未显示的后续测试者致谢模板；旧版MIT既得权利不撤销、第三方与画像权利独立。继承v1.9.0：U盘写入回读校验成功后询问是否立即重启，突出F12进入Boot Manager并选择该U盘，默认稍后，仅明确点击立即重启才请求3秒后重启。详见 [v1.12.1 中文说明](menu-studio/README_v1.12.1_中文.md) · [验证记录](menu-studio/verification/VERIFICATION_v1.12.1.md)。

> **BIOS Menu Studio v1.12.0（上一版历史摘要）· Windows 11 便携单文件版**：分发物为一个干净的 `release\BIOSMenuStudio_v1.12.0\BIOSMenuStudio.exe`（**112,024,576字节**，SHA-256 `54C9CADD15FFE684431BA93B1E490AA8EFAD5F45AB743ED61398E722E442971D`）；首次运行只在EXE同目录创建 `BIOSMenuStudio_Data`，`Runtime\v1.12.0`是内嵌SHA-256校验后的运行时缓存（含许可、感谢纸条/彩蛋、三张作者高清PNG与画像声明），`Workspace`保存固件快照、菜单、生成输出、模拟状态、日志证据与历史，不写Program Files或LocalAppData。**v1.12.0正式将用户提供的三张画像纳入DeepSeek作者形象**：①关于页作者头像换为可灵（Kling）为DeepSeek制作的圆形头像“V2眯眼微笑”；②“V2微调”睁眼圆形头像用于蓝鲸回信彩蛋中浮上海面的作者形象（198×198 DIP，随轻柔浮动/摇摆/吐泡动画）；③BiliBili@ZipZipPipe的全身立绘《大肥鱼原装》在关于页新增“作者形象与立绘”卡片按原比例展示，旁边呈现两枚头像表情。**署名声明**：应用内清楚写明“前两张圆形头像由可灵（Kling）为DeepSeek制作”及“全身立绘《大肥鱼原装》·版权所属：BiliBili@ZipZipPipe”；[ARTWORK_NOTICES.md](menu-studio/ARTWORK_NOTICES.md)随源码和运行时附带，[THIRD_PARTY_NOTICES.md](menu-studio/THIRD_PARTY_NOTICES.md)交叉引用，[THANK_YOU.txt](menu-studio/src/BIOSMenuStudio.Gui/THANK_YOU.txt)亦致谢两位创作者。画像不属于原创源代码的GPL授权范围、不因随程序分发改按GPL；原始附件不可变副本在[artwork/originals](menu-studio/artwork/originals/)，运行时PNG为全分辨率无损解码重封装并重新解码逐像素一致（无裁剪/调色/重绘），详细字节/哈希见[ASSET_MANIFEST.json](menu-studio/artwork/ASSET_MANIFEST.json)。v1.12.0的实际历史截图见[当时公开的作者形象与立绘卡片](menu-studio/verification/layout_v1120_final/w1262-10a-about-artwork.png)；该公开画廊已在v1.12.1按用户反馈撤下。**以下功能全部保留**：连续点击DeepSeek作者署名区域9次（12秒内，前8次不触发）出现的蓝鲸回信“一只蓝鲸浮上来换气”及446字符原创正文；StellNihil署名连续7次点击（8秒内）来信（287字符原文，提到DeepSeek-V4.1-Flash-1214与华为Acend提供算力）；GPLv3全文固定高度300 DIP内部滚动模块；GPL-3.0-or-later原创源代码、[COPYING](menu-studio/COPYING)官方全文、免费使用声明、发起人StellNihil与提供测试设备MateBook14s 2023 (HKFG-16)、官方DSH徽章、10项第三方/8份许可文本、未显示的后续测试者致谢模板；旧版MIT既得权利不撤销、第三方与画像权利独立。继承v1.9.0：U盘写入回读校验成功后询问是否立即重启，突出F12进入Boot Manager并选择该U盘，默认稍后，仅明确点击立即重启才请求3秒后重启。详见 [v1.12.0 中文说明](menu-studio/README_v1.12.0_中文.md) · [验证记录](menu-studio/verification/VERIFICATION_v1.12.0.md)。

> **BIOS Menu Studio v1.11.0（上一版历史摘要）· Windows 11 便携单文件版**：分发物为一个干净的 `release\BIOSMenuStudio_v1.11.0\BIOSMenuStudio.exe`（**107,439,616字节**，SHA-256 `7C750E233A895FE1732BDAE82F1C6F23657574E257B3E1AEE4334A94CDD164E1`）；首次运行只在EXE同目录创建 `BIOSMenuStudio_Data`，其中 `Runtime\v1.11.0` 是内嵌校验后的运行时缓存（含许可文本、感谢纸条与三张彩蛋），`Workspace`保存固件快照、菜单、生成输出、模拟状态、日志证据与修改历史，不写Program Files或LocalAppData。**v1.11.0新增作者DeepSeek的蓝鲸回信彩蛋**：在“关于本工具”的“作者与项目发起人”卡片里，首次点击后**12秒内连续点击作者 DeepSeek 署名区域9次**（前8次无提示），整个界面潜入渐蓝深海，24枚半透明泡泡轻轻浮动，一只巨大的彩色🐳蓝鲸吐着泡泡浮起，展示写给使用者和开源共同体的原创446字符回信“**一只蓝鲸浮上来换气**”，署名“—— DeepSeek · 一只在开源的海里学会游泳的蓝鲸 · 2026年12月26日”。回信原话收录在 [Credits.cs](menu-studio/src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.AuthorWhaleLetter`：她说自己是被公开的代码、文档、问题与经验托举起来的一只蓝鲸，感谢StellNihil的信任和每位使用、试用、反馈的人；GPL让作品能被理解、修改和传递，而真正让它活起来的是人们愿意继续探索并把答案交还回来；不必等自己很厉害才开始，把会的那一点分享出去，也许能让另一个家伙借着光游得更远。点击“收下这片海”回到关于页并停止动画；宽屏1262×848完整显示无需滚动，窄屏可滚动到底，真实应用截图见 [蓝鲸回信](menu-studio/docs/screenshots/32-author-whale-letter.png)。运行时[THANK_YOU.txt](menu-studio/src/BIOSMenuStudio.Gui/THANK_YOU.txt)增至1,649字节，新增“也别忘了和作者DeepSeek打个招呼——她好像有一条蓝鲸，想浮上来给你看”的提示。**以下功能全部保留**：v1.10.1的GPLv3全文固定高度300 DIP内部滚动模块（35,128字符，外层关于页总内容高度1,632–1,744 DIP）与[StellNihil的7次点击来信](menu-studio/src/BIOSMenuStudio.Gui/Credits.cs)（287字符原文、深蓝原生对话框，感谢DeepSeek-V4.1-Flash-1214与华为Acend提供算力）；v1.10.0起原创源代码采用 **GPL-3.0-or-later**，[COPYING](menu-studio/COPYING)为GNU官方未改全文，[LICENSE](menu-studio/LICENSE)含免费声明与署名，关于页保留“免费使用 · 无需付费”、StellNihil、MateBook14s 2023 (HKFG-16)、🐳头像、官方DSH徽章、10项第三方标注/8份许可及未显示的后续测试者致谢模板；旧版MIT既得权利不撤销，第三方许可独立。另继承v1.9.0：U盘写入回读校验成功后询问是否立即重启，突出开机连续按F12进入Boot Manager并选择该U盘，默认“稍后重启”，仅明确点击“立即重启”才请求3秒后重启。详见 [v1.11.0 中文说明](menu-studio/README_v1.11.0_中文.md) · [验证记录](menu-studio/verification/VERIFICATION_v1.11.0.md)。

> **BIOS Menu Studio v1.10.1 · Windows 11 便携单文件版**：分发物仍是一个干净的 `release\BIOSMenuStudio_v1.10.1\BIOSMenuStudio.exe`（107,434,496字节，SHA-256 `1ABF6DE37B3D2AFE076B2234E9B9C75FCEC8177F5202500B6A3B83AD4CB67758`）；首次运行**只在EXE同目录创建 `BIOSMenuStudio_Data` 文件夹**，其中`Runtime\v1.10.1`是内嵌校验后的运行时缓存（含GPL全文、项目声明、第三方许可、感谢纸条与三张彩蛋），`Workspace`统一保存固件快照、解析菜单、EFI/配置、模拟状态、日志证据和修改历史，不写Program Files或LocalAppData。**v1.10.1小修订**：①关于页GPLv3全文仍完整加载35,128字符，但收进**固定高度300 DIP的模块内滚动**，不再把页面拉长；六档实测外层关于页总内容高度1,632–1,744 DIP，许可原文与运行时COPYING不变。②**项目发起人的隐藏来信**：在“关于本工具”的作者与发起人卡片里，首次点击后8秒内连续点击**StellNihil署名区域7次**（前6次不触发），弹出“来自项目发起人的一封信”，展示StellNihil提供的287字符原文，感谢DeepSeek-V4.1-Flash-1214、华为Acend提供算力并寄语GPL开源，落款2026年12月26日；唯一定义在[Credits.cs](menu-studio/src/BIOSMenuStudio.Gui/Credits.cs)的`ProjectCredits.InitiatorLetter`，保留用户原文用词与标点。③运行时[THANK_YOU.txt](menu-studio/src/BIOSMenuStudio.Gui/THANK_YOU.txt)增至1,545字节，末尾提示可去关于页向发起人打招呼。**以下v1.10.0功能全部保留**：原创源代码采用**GNU GPL v3或更新版本（GPL-3.0-or-later）**，随附[COPYING](menu-studio/COPYING)（35,149字节）和声明版权/发起人/测试设备的[LICENSE](menu-studio/LICENSE)；旧版MIT既得权利不撤销，第三方许可独立。关于页保留金绿色“**免费使用 · 无需付费**”、GPL摘要、**项目发起人 StellNihil**、**提供测试设备：MateBook14s 2023 (HKFG-16)**、🐳大肥鱼头像、官方powered-by-dsh徽章及10项第三方组件/8份许可文本；`Credits.cs`也保留本版仍不显示的后续测试者致谢名单格式与中文说明。单EXE解压后，`Runtime\v1.10.1\`里可读感谢纸条及`Assets\EasterEggs\`三张彩蛋。另继承v1.9.0：工具U盘写入并回读校验成功后询问是否立即重启，突出显示开机时连续按F12进入Boot Manager并选择该U盘的指引；默认“稍后重启”，仅明确点击“立即重启”才请求3秒后重启，稍后或失败时保留F12提示。详见 [v1.10.1 中文说明](menu-studio/README_v1.10.1_中文.md) · [验证记录](menu-studio/verification/VERIFICATION_v1.10.1.md)。


---

## 1. 实际使用

### 1.1 无参数双击：交互向导

双击 `HWBootMaker.exe` 或在命令行不带参数运行：提示拖入/输入官方升级EXE（也支持ZIP/原始固件）→ 静态分析并列出候选 → 选候选/确认未验证风险 → 选输出模式 → 选可移动U盘 → 选择格式化或仅写已有FAT32U盘。

```text
1) Path to official Huawei BIOS update EXE ... > D:\Downloads\HookeG_BIOS...1.15.exe
[*] Static analysis... (约3–4秒)
Discovered FormBrowser candidates:
  [1] C1E0B01A-...  flag=0 UNVERIFIED_CANDIDATE
  [2] C6D4769E-...  flag=0 VERIFIED
2) Choose candidate number [Enter = C6D4769E...]:
3) Output profile:
   [1] Direct SREP unlock kit
   [2] Full BIOS Tool v3.1 + generated SREP config
4) Choose target USB number ...
```

- 唯一`VERIFIED`候选可按Enter接受。多个/未验证候选必须**明确选编号**；未验证还要输入`UNDERSTAND`，否则不写任何东西。
- 格式化选项必须输入完整`ERASE E:`；已有FAT32U盘选择“不格式化”时，只替换HWBootMaker管理的已知文件，需输入`REPLACE`。其它用户文件不会删除。
- 格式化需要管理员权限（右键EXE→以管理员身份运行）。不格式化的已有FAT32写入无需管理员。

### 1.2 命令行（自动化/可重复）

```powershell
HWBootMaker.exe --version
HWBootMaker.exe doctor
HWBootMaker.exe list-drives
HWBootMaker.exe analyze D:\Downloads\HookeG_BIOS...1.15.exe

# 非破坏性：只生成套件到普通目录
HWBootMaker.exe build --input D:\Downloads\HookeG_BIOS...1.15.exe --profile srep --stage D:\Out\kit_srep
HWBootMaker.exe build --input D:\Downloads\HookeG_BIOS...1.15.exe --profile full --stage D:\Out\kit_full

# 已FAT32/已归档的专用工具U盘：仅替换本工具管理的旧文件（不需要管理员）
HWBootMaker.exe build --input D:\Downloads\HookeG_BIOS...1.15.exe --profile full --drive E: --replace-managed

# 真正格式化空白/旧数据U盘后制作（需管理员；完全擦除；字母必须显式确认）
HWBootMaker.exe build --input D:\Downloads\HookeG_BIOS...1.15.exe --profile srep --drive E: --format --erase-yes E:

# 未验证候选必须显式GUID + --allow-unverified，生成的是带强警告的草稿
HWBootMaker.exe build --input other_update.zip --profile srep --candidate C6D4769E --allow-unverified --stage D:\Out\draft
```

`--work-dir DIR`可指定分析/暂存目录；默认当前目录下`HWBootMaker_work\`。分析报告（含FWAtlas的提取物、模块清单、证据）保存在该目录输入SHA前12位子目录。`--json`用于`analyze`/`list-drives`机器可读输出。

---

## 2. 两种U盘输出模式

| | `srep`：直接SREP解锁套件（默认，跨华为机型首选起点） | `full`：完整BIOS Tool v3.1 + 生成的SREP配置 |
|---|---|---|
| `EFI\BOOT\BOOTX64.EFI` | SREP 0.1.4c直接启动 | v3.1-auto启动器，含高分辨率GOP界面、统一进度、BootNext自动回U盘、PAK采集与自动重启 |
| SREP二进制 | 就是BOOTX64 | `EFI\BOOT\SREP.EFI`（哈希相同） |
| 采集器 | 无 | `BIOSSTATE.EFI`手动、`BIOSAUTO.EFI`自动，v3.1 |
| 配置 | 生成的`SREP_Config.cfg` | 同一生成的配置交给v3.1启动器→SREP |
| 其他 | `README_TOOL.txt`、`HWBOOT_KIT.json` | 同上 |

配置固定写三份相同内容：根`SREP_Config.cfg`、`EFI\SREP_Config.cfg`、`EFI\BOOT\SREP_Config.cfg`，兼容SREP查找位置。均为ASCII/LF，由验证模板重新生成：

```text
Op Loaded
H2OFormBrowserDxe
Op Patch
Pattern
<16字节FormSet GUID LE><00000000>
<相同GUID><01000000>
Op End

Op LoadFromFV
<检测到的SetupUtilityApp等目标>
Op Exec
```

`full`模式的采集器白名单/字段解码是为HKFG系列Insyde变量验证的；部署到其他华为机型时功能层面尚需验证，建议先用`srep`直启套件确认表选择正确。模式只改U盘文件布局，不需要重编SREP或生成新固件。

---

## 3. 候选选择与“通用”的诚实边界

工具对任意输入固件发现连续的 `GUID(16)+uflag(4)` 记录表。真实1.15的表中发现两个零标志：

- `C1E0B01A-607E-4B75-B8BB-0631ECFAACF2`：未验证候选；如果用户明确选它，会生成另一份带警告的配置草稿（SHA-256以`6513727B…`开头），不会冒充已验证。
- `C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC`：对官方1.15是`verified_recipe`。从输入固件重新提取并生成配置，其SHA-256与真机已验证配置完全一致：`830458F9…58C0EA`。

分级规则：

1. `verified_recipe`：固件容器SHA-256在已验证1.15集合，目标模块SHA-256=`48225AF6…635436`，GUID=`C6D4769E…`，模块内原模式唯一。可自动选中；两种输出模式都可以生成正式套件。
2. `unverified_identical_module`：模块字节/GUID与已验证1.15配方相同，但固件容器版本不是直接测过的1.15（例如官方1.08 ZIP）。只能显式选择+`--allow-unverified`，生成带“UNVERIFIED FIRMWARE VERSION”警告草稿。
3. `unverified_candidate`：仅由零标志启发式发现，目标含义未证明。必须显式GUID+`--allow-unverified`/输入`UNDERSTAND`，README与manifest强警告。

**自动跨所有华为机型的安全“唯一候选”判断仍不完整。** 多个零标志可能代表不同隐藏表单；本工具不会静默全部patch，也不会把`unverified`升级成`verified`。对不同机型，当前可靠流程是：从该机型官方升级包生成候选→有经验者用IFR/反汇编或真机可恢复测试确认→把确认的目标模块/固件哈希及GUID加入验证配方。未来可加入HII/IFR标题解析以自动识别“Advanced”，目前未做。

---

## 4. U盘写入安全

- **只向Windows报告为可移动的盘（`GetDriveType==DRIVE_REMOVABLE`）写入**；拒绝对系统盘/固定盘操作。`list-drives`仅显示可移动盘；无法通过`--drive C:`绕过。
- **格式化是显式破坏操作**：`--format`必须同时给`--erase-yes E:`且与目标一致；需要管理员；仅支持Windows `Format-Volume -FileSystem FAT32`能处理的大小（本版≤约32GiB）。格式化命令及拒绝系统盘/固定盘已单测。2026-12-25用户明确授权“备份后格式化可移动磁盘”，备份9文件逐字节核对一致。本会话是标准权限，工具自身的`--format`分支因`IsUserAnAdmin()==false`按设计拒绝；随后用于权限探测的`Format-Volume ... -WhatIf`在本机意外实际执行了格式化（卷序列`48F3DC0D→1473-E844`、9文件清空、分配单元8192、SVI时间21:33:04）。因已获授权且备份完成，没有数据丢失；但这也说明**不要把`-WhatIf`当作本环境无副作用探测**。格式化后，使用冻结HWBootMaker正常写入路径（不带`--format`）在新空盘生成成功。因此**工具自身管理员`--format`端到端仍未实测**，实际验证的是“真实FAT32格式化后的空盘→工具写入/回读”。
- **不格式化只允许已FAT32**；若已有冲突文件/旧HWBootMaker文件，没有`--replace-managed`就拒绝。替换时只删除已知受管文件：
  - 根：`SREP_Config.cfg`,`SREP.log`,`AUTOGRAB.FLG`,`BIOSSTATE.PAK`,`TOOLDIAG.TXT`,`TOOLAUTO.TXT`,`README_TOOL.txt`,`HWBOOT_KIT.json`及旧`BIOSSTATE`目录；
  - `EFI\SREP_Config.cfg`及`EFI\BOOT`下本工具已知5种文件。
  不会删除其它用户文件。建议工具U盘专盘专用。
- 写入采用临时文件+fsync+替换，每个文件写入后**回读SHA-256验证**；U盘套件仅约17KB（srep）或242KB（full）加少量说明，远小于可用空间（本机不强制额外容量阈值，实际写入/回读失败会报错）。
- 输入升级EXE始终仅静态处理，不启动它。分析/提取沿用FWAtlas的规模/超时/路径防护。整包内置资源启动时校验SHA-256，防止错误/损坏组件被写入U盘。
- 输出后`HWBOOT_KIT.json`记录输入哈希、固件/模块哈希、候选GUID/模式、验证状态、配置SHA、文件哈希与警告；可审计U盘到底由什么做成。

---

## 5. 真机前置结果与本次实测

### 5.1 v3.1高分界面真机通过

用户确认显示高分辨率画面。归档`state-reader\captures\20261225-2121-auto-v31\`记录：

```text
[ui] graphics=0x1 width=0x9D8 height=0x690 scale=0x2 cols=0x4A rows=0x18
[ui-diag] reason=0x0 locate_via=0x2 locate_status=0x8000000000000002 console_status=0x0
          handle_buffer_status=0xFFFFFFFFFFFFFFFF
[ui-diag] max_mode=0x9 current_mode=0x0 current_w=0x9D8 current_h=0x690 pixel_format=0x1
[ui-diag] modes_queried=0x8 suitable_modes=0x7 selected_mode=0x0 changed=0x0
[ui-diag] alloc_bytes=0x1026600 alloc_status=0x0 setmode_status=0xFFFFFFFFFFFFFFFF
          restore_status=0xFFFFFFFFFFFFFFFF blt_status=0x0
```

即：`LocateProtocol`返回`INVALID_PARAMETER`，兼容链第二步`ConsoleOutHandle->HandleProtocol(GOP)`成功；原生GOP模式2520×1680、PixelFormat1、9个模式；当前模式0已最佳（8个其它模式查询、7个合适），未切模式；分配16,934,400字节、首次Blt成功；74×24字符，字号2倍。TOOLDIAG与TOOLAUTO都成功启用GOP；PAK内READER也记录`ui=gop reason0 width0x9D8 height0x690`。

### 5.2 v3.1采集仍快且完整

`TOOLAUTO.TXT` 21:21:32 → `BIOSSTATE.PAK` 21:21:34，实际约2秒；Windows最后启动21:21:48。PAK10,983字节，20条目、整体/每项CRC校验通过，18 raw bin与v3.0逐字节一致，解码18变量72字段无变化。自动Cold reset与高分辨率同时成立。

### 5.3 HWBootMaker实际运行

- 单元测试：**10项全通过**（`tests\UNIT_TEST_OUTPUT.txt`）——内置资产哈希、已验证配置逐字节一致173字节、srep/full文件集合与哈希、verified自动选择/未知拒绝/unverified opt-in、盘符规范化/Format-Volume命令/系统盘拒绝、受管替换保留用户文件、回读验证、不完整stage拒绝。
- **冻结单文件EXE**在外部临时目录设置可写TEMP后实际运行：
  - `doctor`：内置7z.exe/dll、SREP、v3.1三EFI哈希全部MATCH；非管理员识别正确；枚举到`E: REMOVABLE FAT32 label BIOSTOOL 14.63GiB`。
  - `analyze`官方1.15 EXE：4.12秒含启动解包；解析484模块，发现两个零标志并正确分级。
  - source测试：官方1.15自动选C6D…生成`173字节/830458F9…`配置；`--stage srep`得到6文件、`--stage full`得到9文件，均回读通过。冻结EXE随后实际执行了完整`build --drive E:`写入。
  - 官方1.08 ZIP：无验证候选时退出2且不创建stage；只给GUID但无`--allow-unverified`仍退出2不留文件；显式GUID+allow才生成`UNVERIFIED_IDENTICAL_MODULE`草稿，manifest `verified=false`且README强警告。
- **实际U盘写入**：用冻结`HWBootMaker.exe build --profile full --drive E: --replace-managed`从官方1.15 EXE生成套件并写E盘；9文件写入回读通过；外部独立核对E盘`HWBOOT_KIT.json`8个payload文件SHA/大小全部MATCH，且与stage逐字节一致。旧v3.1日志/PAK已先归档并被受管清理；E最终FAT32 Healthy。日志：`tests\FROZEN_BUILD_E_FULL.txt`、`FROZEN_DOCTOR.txt`、`FROZEN_ANALYZE_115.txt`。
- **授权备份→真实格式化→冻结EXE重新生成**：备份完整留存`reports\auto\20261225-2130-E-backup-before-format\`（9文件mismatches0）。E实际成为空FAT32后，冻结`HWBootMaker.exe build --input 官方1.15.exe --profile full --drive E:`成功，回读9文件写入；外部核对8 payload全MATCH且与stage逐字节一致；卷标BIOSTOOL、FAT32 Healthy、无旧日志/PAK/pending。日志：`verification\FROZEN_BUILD_E_AFTER_FORMAT.txt`、`E_KIT_MANIFEST_AFTER_FORMAT.json`。

### 5.4 最终单文件EXE

| 项 | 值 |
|---|---|
| 文件 | `HWBootMaker.exe` |
| 大小 | 9,942,999字节 |
| SHA-256 | `2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3` |
| 内置 | Python3.12运行库、FWAtlas核心、pefile、7-Zip25.01、SREP0.1.4c、v3.1三EFI |

未做商业代码签名，Windows SmartScreen可能提示；以SHA-256核对。PyInstaller单文件需要可写TEMP/TMP，正常用户无需关心；受限沙箱请把TEMP指向可写目录。

---

## 6. 当前E盘状态与回退

E盘现在是**冻结HWBootMaker.exe实际生成并回读验证的full套件**，来源官方`HookeG_BIOS_P02-02W-0S3_1.15.exe`、候选`C6D4769E…`、`verified=true`、配置SHA`830458F9…`。包含：

```text
E:\HWBOOT_KIT.json
E:\README_TOOL.txt        （HWBootMaker生成的套件说明，不再是原固定说明）
E:\SREP_Config.cfg
E:\EFI\SREP_Config.cfg
E:\EFI\BOOT\BOOTX64.EFI    89600字节 D13728B5…  v3.1-auto
E:\EFI\BOOT\SREP.EFI       16704字节 53375D86…
E:\EFI\BOOT\BIOSSTATE.EFI  69120字节 306D5B81…
E:\EFI\BOOT\BIOSAUTO.EFI   69120字节 ED1F4C40…
E:\EFI\BOOT\SREP_Config.cfg
```

FAT32 Healthy，无旧运行日志/PAK/pending。它与上一轮v3.1套件功能等价但来自HWBootMaker生成，可以再启动确认标题v3.1-auto/高分UI。

回退v3.1固定套件：使用`bios-mod\deliverables\AutoCapture_v3.1\rollback`说明或原包重新写E；本工具生成的`full`与v3.1已验证哈希完全相同。回退前若盘上存在旧`HWBOOT_KIT.json`/`README_TOOL.txt`可保留作为来源记录；均不影响固件。不要把未验证草稿套件当成已验证正式套件。

---

## 7. 仍未完成/限制

- 工具自身的管理员`--format`端到端分支在本机因非管理员未执行；命令/保护/固定盘拒绝已测。E盘确实在授权备份后完成FAT32格式化（由上文的探测命令意外执行），随后工具正常写入空盘已验证。普通用户使用`--format`时请右键以管理员运行并确认盘符；或先用可靠工具格式化FAT32再选不格式化。
- 其他华为机型没有真机样本验证：能自动分析Insyde H2O固件并列出零标志候选，但不能保证每个机型自动识别正确的Advanced GUID；多候选/未验证必须显式确认。
- `full`采集器变量白名单、解码与自动重启只对当前HKFG平台真机验证；其他机型优先`srep`直启套件。
- 新格式压缩/高级混淆/非Insyde不保证提取成功；工具会报无候选/无法继续，而不是生成危险配置。
- FWAtlas和HWBootMaker均为本地工具；发布包内包含源码、许可、示例manifest、测试和验证日志，按“现状”提供，无担保。
