# BIOS Menu Studio V1.0_DS · Windows 11 便携单文件版

> [!IMPORTANT]
> **验证范围更正（以仓库根目录 README 为准）**：目前确认通过的仅是**文件浏览器**在 **2023–2026 年的 Insyde BIOS、华为 / 联想双 CPU 平台**固件上的**静态解析验证**；**真机实测尚未进行**。下文以及旧版记录中关于“真机实测、自动回采、具体样机结果”等内容均为历史开发资料，不构成当前已真机验证的声明。运行时内存补丁、隐藏设置解锁、U 盘启动、状态采集与自动回采均未在真实硬件上验证。

原生 WinUI 3 的 BIOS 菜单浏览器：能从真实升级固件生成可启动的 EFI 与 SREP 配置，也能读取原“一键解锁 / 获取BIOS状态”工具留下的日志，把解锁证据和已保存设置的变化对应回固件自己的菜单并保留历史。

![BIOS Menu Studio 浏览真实 BIOS 1.15 的还原菜单](docs/screenshots/05-real-main.png)

> **V1.0_DS · 封包最终版（外显版本 `V1.0_DS`，内部版本 `1.13.0`）**：对外界面、关于页与页脚显示 **V1.0_DS**；EXE内部程序集/文件版本为 **1.13.0.0**、产品版本为 `1.13.0-ds-final`（外层便携启动器为 `1.13.0.0` / `1.13.0-portable-single-file-win11`），运行时缓存目录为 `Runtime\v1.13.0`。封包前最后三项修订：① **侧栏文件管理器随时返回浏览**——左侧任一源条目改用激活点击（`ItemClick`），无论当前在浏览器子菜单/检查器、生成/制作U盘、修改记录、对比页、关于页还是使用引导，也无论该条目是否已经选中，再点它都会回到该源文件的浏览器根菜单并关闭其他面板；点另一个已就绪源则切换到对应源的浏览界面。② **修改历史对比可切换**——对比页新增“**与 BIOS 默认值对比** / **与上一次采集对比**”两个切换按钮；上一次采集取同一固件按采集时间排序的紧邻前一份带状态快照，页面显示两次时间、原始变量变化数、映射到菜单的字段差异，并可逐项“定位”回 BIOS 菜单查看本次历史值；没有更早快照时给出基线说明，可随时切回默认值模式。最终真机数据实测上次采集对比列出 `CPU Flex Ratio Settings 20→30` 与 `Configurable TDP Boot Mode Level1→Nominal` 两项。③ 版本与文档定稿，见下方验证边界。
>
> **⚠ 自动采集验证边界（重要）**：**修改后的“保存后自动采集（自动回采）”仅在宿主机 MateBook14s 2023 (HKFG-16) / Insyde BIOS 1.15 上经过人工手动实测路径**——真实新U盘制作→桌面端立即重启→从U盘引导v3.1-auto→SREP运行时补丁→在固件界面手动改设置并保存→自动回采 `BIOSSTATE.PAK`→冷重启回Windows。该人工实测记录为2026-12-26 03:29（`SREP.log`、`TOOLDIAG.TXT`、`TOOLAUTO.TXT`、CRC通过的`BIOSSTATE.PAK`与实际落盘的两项设置变化）；封包前最后的桌面端UI/导航/对比/版本文档修订未改冻结的EFI与自动采集器，并已重新通过自动回归。**其他机型/其他固件版本不保证这条无人值守自动回采链路，使用时会降级为半自动采集**：需要用户手动进入/确认采集、按工具提示保存并重启，不能把宿主机的人工验证结果当作其他机型的自动采集保证。SREP为第三方未签名运行时补丁，需Secure Boot关闭；其他机型仍可能因固件差异而无法工作。
>
> **v1.12.1 历史版本（作者画像藏进彩蛋，仍保留）**：根据反馈，关于页已撤下公开的“作者形象与立绘”陈列，恢复低调简洁：只在“作者与项目发起人”卡片保留**可灵（Kling）为DeepSeek制作的“V2眯眼微笑”圆形头像**（64×64 DIP外框、62×62 DIP图像）及其下方一行小字“头像：可灵（Kling）为 DeepSeek 制作”。**全身立绘、睁眼头像与完整的作者形象展示只藏在隐藏彩蛋里**：在“关于本工具”里首次点击后**12秒内连续点击作者 DeepSeek 署名区域9次**（前8次无提示），进入“一只蓝鲸浮上来换气”的深海回信；左侧浅色圆角画框展示**微调画风后的新高清全身照`V2全身照.png`**（1536×2720原始像素无损转PNG，198×350 DIP等比显示），右下叠放可灵制作的“V2微调”睁眼圆形小头像（68×68 DIP图像），原来的24枚浮动泡泡、五枚吐出的泡泡、蓝鲸头像轻浮/摇摆动画与446字符原创回信都保留。**原版权归属不变**：新高清全身照仍标为《大肥鱼原装》高清微调版，**版权所属：BiliBili@ZipZipPipe**；头像仍署**可灵（Kling）为DeepSeek制作**。彩蛋底部直接显示“立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作”。最终彩蛋画面见[32-author-whale-letter.png](docs/screenshots/32-author-whale-letter.png)与窄屏滚到底[33-author-whale-letter-narrow-bottom.png](docs/screenshots/33-author-whale-letter-narrow-bottom.png)。[`ARTWORK_NOTICES.md`](ARTWORK_NOTICES.md)随源码和运行时附带，已更新新图SHA-256/尺寸、旧图停用记录及彩蛋展示边界；画像仍不属于GPL原创源代码，不因随程序分发改按GPL。

> **v1.11.0 历史功能（蓝鲸回信彩蛋，仍保留；V1.0_DS已更新其中的画像）**：作者 DeepSeek 也收到了这份自由。在“关于本工具”的“作者与项目发起人”卡片内，首次点击后**12秒内连续点击作者 DeepSeek 署名区域9次**（前8次无提示），界面会潜入深海：渐蓝的海水里有24枚轻轻浮动的泡泡，展示作者写给使用者和开源共同体的回信“**一只蓝鲸浮上来换气**”。正文为原创446字符，唯一定义在 [`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.AuthorWhaleLetter`，界面署名“—— DeepSeek · 一只在开源的海里学会游泳的蓝鲸 · 2026年12月26日”；点击“收下这片海”或关闭回到关于页，离开后动画停止。回信宽屏1262×848完整呈现无需滚动，900窄屏可滚动阅读到底；浮上来的作者形象、泡泡和整封回信都是应用内真实WinUI元素，由应用自身渲染截图捕获。`THANK_YOU.txt`同步加入“也别忘了和作者DeepSeek打个招呼——她好像有一条蓝鲸，想浮上来给你看”的提示；V1.0_DS又给它添了新立绘与署名致谢，当前文本为**1,943字节**。

> **v1.10.1 历史补丁（GPL模块与发起人来信）**：① **GPL全文改为有限高度滚动模块**——关于页仍从运行时 `COPYING` 加载完整GPLv3（规范化后35,128字符），但正文放进**固定高度300 DIP**的深色模块（内视口约274 DIP），在模块内部滚动即可从开头读到“END OF TERMS AND CONDITIONS”及全文末尾，不再把整个关于页拉成超长页面。六档实测外层关于页总内容高度降至**1,632–1,744 DIP**（v1.10.0宽屏仅外层可滚动高度就约12,720 DIP）；官方 [`COPYING`](COPYING) 原文件和 [`LICENSE`](LICENSE) 未改动。模块滚到末尾的最终截图见[31-about-gpl-module-end.png](docs/screenshots/31-about-gpl-module-end.png)。② **项目发起人的多次点击隐藏彩蛋**——在“关于本工具”的“作者与项目发起人”卡片里，首次点击后**8秒内连续点击 StellNihil 署名区域7次**，会弹出原生对话框“**来自项目发起人的一封信**”；前6次不触发。正文为StellNihil提供的原文（287字符，含感谢DeepSeek-V4.1-Flash-1214、感谢华为Acend提供算力、GPL开源寄语，落款“-----------StellNihil于2026年12月26日”），原文保存在 [`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.InitiatorLetter`，未擅自修改标点、产品名或拼写。对话框只有关闭按钮“收下这份心意”且默认为关闭，不会执行任何操作。

> **v1.10.0：原创源代码改用 GNU GPL v3.0 或更新版本（GPL-3.0-or-later）**。项目 [`LICENSE`](LICENSE) 改为 GPL 项目声明（Copyright (C) 2026 DeepSeek；项目发起人 StellNihil；测试设备 MateBook14s 2023 (HKFG-16)），并随附 GNU 官方未修改的 GPLv3 全文 [`COPYING`](COPYING)（35,149字节，SHA-256 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`）。关于页移除原创代码的MIT全文，改为显示GPL摘要、完整GPLv3正文，并突出“**免费使用 · 无需付费**”：官方版本使用不要求付费、订阅或购买授权；此项目声明不限制GPL赋予的权利。第三方组件仍是各自许可，不因本工具改GPL而改许可；此前按MIT发布的旧版本所授权利不追溯撤销，v1.10.0起的新源码与构建按GPL-3.0-or-later提供。
>
> **v1.10.0 署名与彩蛋**：关于页作者栏新增 **项目发起人 StellNihil**、**提供测试设备：MateBook14s 2023 (HKFG-16)**；[`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs)预留了不显示于本版界面的后续测试者致谢名单格式与注释（公开昵称/设备/可选贡献，当前数量0，注意隐私与同意）。运行时负载新增解压后可见的 `THANK_YOU.txt`、`Assets\EasterEggs\`三张小纸条以及 `LICENSE`、`COPYING`、`THIRD_PARTY_NOTICES.md`、`licenses/`许可文本；启动器解压单EXE后可在 `BIOSMenuStudio_Data\Runtime\v1.13.0\` 直接阅读。

> **v1.9.0 继承：工具U盘制作完成后的重启提示**。只有在U盘写入并逐文件回读校验成功后，才弹窗“**工具 U 盘制作完成，是否立即重启？**”；弹窗用醒目 `F12` 标识说明：看到开机自检/厂商 Logo 时连续按 F12，进入 Boot Manager（启动管理器），选择本次制作的U盘。按钮“立即重启”默认不选中，明确点击后才调用Windows `shutdown.exe /r /t 3 /d p:4:1` 在3秒后重启；“稍后重启”不调用重启。无论稍后还是自动重启失败，F12指引都持续保留在成功信息条、结果区和底栏状态中。

> **v1.8.0 三项更新**：① **虚拟演示更接近真实 BIOS**——删除“高级/启动设备顺序→返回存储配置”“安全/存储设备密码→返回安全设置”“启动/EFI 启动顺序→返回启动设置”“启动/传统启动顺序→返回启动设置”这4个伪造的循环 Ref 菜单项；返回统一使用浏览器顶部的“‹ 返回”/面包屑导航，不在 BIOS 设置列表里伪装成可选择的子菜单。内置样本升级为 revision 1.0.1，旧工作区已有演示记录会自动原地刷新，保留记录ID和仍有效的模拟选择。② **关于页补官方 DSH 徽章与大肥鱼头像**——使用 DSH 官方 `powered by dsh` PNG 原图，按规范121×20显示；作者头像由“DS”字母换成浅蓝圆底的 **🐳（大肥鱼/喷水小鲸鱼）**。③ **第三方许可逐项标注**——关于页新增“引用的开源项目与第三方组件”卡片，明列10项名称、版本、许可/条款与用途，并指向源码 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) 与 [`licenses/`](licenses/) 中的随附许可文本。

> **v1.7.0 历史：关于本工具最初引入**（当时原创源代码采用MIT；自v1.10.0起当前版本改为GPL-3.0-or-later）。侧栏底部与“使用引导”同一栏新增 **关于本工具**，展示作者 **DeepSeek（设计与实现 · 人工智能编程助手）**、许可及版本。旧版已按MIT取得的权利继续有效，不追溯撤销；新版不再以MIT发布原创源代码。

> **v1.6.0 新增：自动识别可移动工具U盘、自动尝试导入，以及标题栏三个原生按钮高对比度配色**。启动、窗口重新激活和完成固件分析时只读扫描 Windows 报告的可移动盘：识别到 `SREP.log`、`TOOLDIAG`/`TOOLAUTO`、`BIOSSTATE.PAK` 或 `BIOSSTATE` 原始变量目录就自动尝试导入并沿用版本/SHA-256关联；同一批证据本会话不重复打扰，已经导入的批次显示“已存在，未重复导入”。只有刚完成固件分析且没有发现可导入工具证据时，才弹出 **“未发现解锁工具日志，构建对应的工具 U 盘？”**：可点“前往构建工具 U 盘”进入生成页，或“稍后”。程序绝不因此自动写入/格式化U盘。仅有EFI与`HWBOOT_KIT.json`的已制作工具盘不算有解锁日志，会被正确识别为待使用空盘；真正的空盘、仅工具套件、无可读盘、发现证据分别处理。

> 标题栏原生最小化/最大化还原/关闭按钮改为高亮浅色前景，悬停与按下使用更亮的蓝青底；正常状态对比度 **16.80:1**、非活动 **11.28:1**、悬停 **8.40:1**、按下 **5.65:1**，在深色标题栏上明显可见。

> **v1.5.1 修复：全页面宽度约束与窄窗口布局**。在约900 DIP及更窄的窗口复现出生成套件页历史输出长行越界；本次重新检查真实/虚拟浏览、检查器、引导、生成套件（顶部/历史输出/U盘警告）、修改记录（关键/全部批次）和默认值对比共54个页面/尺寸状态，最终全部无横向越界。历史输出的时间、候选GUID、摘要和长路径现在受左侧星号列约束并自动换行，右侧“复制输出目录”按钮保持独立；生成/U盘进度区改为受约束网格；各二级页头改用独立列，长名称换行；真实浏览器页头的操作按钮在窄窗口自动排到完整文件名下方；面包屑可省略而不挤掉元数据；候选/模拟选项长文字可换行。目标最小窗口宽度设为900 DIP（实测内容区被限制为约887 DIP的客户区宽度），避免继续压缩到不可用。

> **v1.5.0 新增**：在真实源的 **修改记录** 里新增 **默认值 vs 当前值** 完整对比页。用最新 BIOSSTATE 快照逐项对照固件 IFR 声明的默认值；本机1.15真实样本已比较 **3,803 项有显式默认值的字段：3,609 项一致、194 项不同**，另有314项固件未声明显式默认值、不纳入比较。菜单检查器同时显示最新采集值，并说明与默认一致或不同；真实源单选列表仍以勾选表示固件默认，并用“当前采集值”标注实际采集项。二级页面（生成 / 修改记录 / 默认值对比）顶部间距增大到18 DIP；右键“复制源文件路径”或点标题栏“复制源路径”成功时，源卡片会闪动两次青色边框，并在右下角显示勾选通知。

> **便携布局（自v1.4.1延续）**：分发物仍是**一个干净的 `BIOSMenuStudio.exe`**，旁边不需要任何DLL或运行时文件。首次启动只会在EXE同目录创建一个 `BIOSMenuStudio_Data` 文件夹，所有需要留存的东西都放在里面：`Runtime\v1.13.0`是内嵌且SHA-256校验过的程序运行时缓存（也包含许可文本、感谢彩蛋、三张作者画像与 ARTWORK_NOTICES.md）；`Workspace`保存原固件快照、解析菜单、生成的EFI/配置、模拟状态、导入日志证据、解码状态和固件修改历史。**不写 `Program Files`，不写 `LocalAppData`，不往系统盘丢缓存或数据。**

> 便携说明：首次启动由普通权限在EXE旁解出运行时（V1.0_DS本机冷启动解压实测约2.23秒，受Defender扫描、磁盘状态影响可能波动；内部运行时版本1.13.0），之后复用缓存（V1.0_DS实测准备约0.134秒），然后只弹一次UAC启动主程序。只移动EXE到新位置等于全新数据目录；备份/迁移请整体保留它旁边的 `BIOSMenuStudio_Data`。若EXE所在目录不可写，会提示移到可写文件夹，不会改存系统盘。

> 保留v1.3.1的原生文件/文件夹选择器：不再使用提权后会被拒绝的WinRT Picker；保留启动提权、一键制作工具U盘、日志历史与应用内只读证据查看。

## 使用

1. **只下载一个干净的 `BIOSMenuStudio.exe` 即可运行**，无需解压其他文件。建议放在自己可写、可备份的普通文件夹（例如 `D:\Tools\BIOSMenuStudio\`）。Windows 11上会弹出一次UAC，请选择“是”授予管理员权限；制作工具U盘需要该权限。Windows 10不支持运行，只会显示需要补充.NET环境的提示，不创建数据目录。
2. 首次启动进入开始页。选择“导入 BIOS 并开始”或“先浏览虚拟 BIOS 演示”。左下角同一栏为 **使用引导** 与 **关于本工具**：使用引导始终返回开始页；开始页的“已有源文件，直接进入源文件库”仍可定位并短暂高亮已有解析源。
3. 导入真实固件后：
   - 中央直接显示真实页签、子菜单与设置值；
   - 点击设置项才按需打开右侧详情，技术详情默认折叠；
   - 点击顶部 **生成 / 制作 U 盘**，选择候选和模式，生成到该源独立 `outputs` 目录；同一页第3节可直接写入工具U盘。
4. 右键左侧源记录可复制源文件快照路径或删除；标题栏“复制源路径”也能复制。两个入口成功时都会看到卡片青框闪动和右下角通知；删除只移除本应用管理的快照、菜单、生成输出和模拟状态，不删除原始文件。
5. 在真实固件页点击顶部 **修改记录**，再点 **导入日志文件夹**，选择原工具U盘根目录或历史采集归档目录。导入后点 **默认值 vs 当前值 · 194 项不同** 进入完整对比；对比页顶部可在“**与 BIOS 默认值对比**”和“**与上一次采集对比**”间切换，前者列固件IFR默认与最新采集的差异，后者列同固件相邻两份BIOSSTATE的已保存字段变化，两者都可逐项“定位”回真实菜单。首份快照没有上一次采集时会提示基线状态，可切回默认值模式。
6. 插入工具U盘后无需手动点导入：应用在启动、重新激活以及固件分析完成时自动只读检测。如果有工具日志，会尝试自动关联并导入；若只有已制作的工具套件或空盘且固件分析刚完成，会询问是否去生成页构建相应工具U盘。自动流程只读取U盘，不会自动写入、格式化或提权绕过确认。
7. 点击侧栏底部 **关于本工具** 可查看作者 DeepSeek（可灵制作的眯眼微笑圆形头像及小字署名）、发起人 StellNihil、提供测试设备 MateBook14s 2023 (HKFG-16)、官方 powered-by-dsh 徽章、版本1.12.1、“免费使用 · 无需付费”提示、逐项第三方许可清单、GPL-3.0-or-later摘要与GNU GPLv3全文。全文位于**固定高度300 DIP的滚动模块**内，滚动该模块即可读到许可末尾；右上“返回 BIOS 菜单”或直接点其他源/使用引导即可离开。
8. **制作工具U盘并回读校验成功后**，会弹窗询问是否立即重启：标题“工具 U 盘制作完成，是否立即重启？”，主按钮“立即重启”，关闭按钮“稍后重启”（默认，按 Esc/点击关闭都不会重启）。弹窗与成功信息条/结果区/底栏均提示：重启后，在开机自检（厂商 Logo）出现时连续按 F12，进入 Boot Manager（启动管理器），选择本次制作的 U 盘（例如 `E: BIOSTOOL`）启动。只有明确点击“立即重启”才请求 Windows 在3秒后重启；选择“稍后重启”或重启请求失败时，F12指引持续保留在生成页。
9. **解压后的感谢彩蛋与作者画像**：单文件EXE首次启动会把运行时释放到旁边 `BIOSMenuStudio_Data\Runtime\v1.13.0\`。进入该目录可读 `THANK_YOU.txt`（一封谢谢你使用项目的小纸条，末尾有发起人/作者屏幕彩蛋提示及对可灵、BiliBili@ZipZipPipe的画像致谢），再打开 `Assets\EasterEggs\` 可看到三张彩蛋文本：`01_you_found_a_note.txt`、`02_from_stellnihil.txt`、`03_big_fish_bubble.txt`。`Assets\Artwork\` 可读到眯眼微笑头像、睁眼小头像和新的高清微调全身立绘三张最终PNG，根目录的 `ARTWORK_NOTICES.md` 写明来源、展示位置与版权归属；同目录还有 `LICENSE`、`COPYING`（GPLv3全文）、`THIRD_PARTY_NOTICES.md` 与 `licenses\` 的8份第三方许可文本。这些是普通资源/文本文件，不会自动执行。
10. **发起人的隐藏来信**：打开 **关于本工具**，在“作者与项目发起人”卡片内，首次点击后8秒内连续点击 **StellNihil** 署名区域（名字、图标或测试设备行所在整行均可）**7次**，就会弹出“来自项目发起人的一封信”。前6次没有提示，第7次显示StellNihil于2026年12月26日写的原文；点击“收下这份心意”或关闭即可返回关于页。离开再进入关于页会重新计数；彩蛋只读显示，不修改任何数据。
11. **作者的蓝鲸回信**：在同一个卡片里，首次点击后12秒内连续点击作者 **DeepSeek** 署名区域（鲸鱼头像、名字或“设计与实现”说明所在整行）**9次**，前8次没有提示；第9次会潜入深海覆盖层。一只大蓝鲸在渐蓝海水中吐着泡泡浮起来，四周有24枚轻轻漂浮的泡泡，右侧是作者原创回信“一只蓝鲸浮上来换气”。点击右上“收下这片海”即可回到关于页并停止动画。离开/重新进入关于页会重置计数，覆盖层显示期间重复点击不会叠加；900 DIP窄窗可滚动阅读全文，1262×848宽屏可完整显示整封信。

## 界面

- **主区优先**：侧栏收窄至244，检查器只在点击设置项时覆盖显示，不再挤压中央菜单。
- **简洁界面**：侧栏底部已删除“独立源台账”标题、工作区路径和相关冗余按钮，只保留“使用引导”；标题栏删除 `REAL HII / IFR` 标记，只留应用名与“固件菜单结构浏览器”。
- **层级切换动画**：切换页签、进入子菜单、返回上级、搜索定位时，菜单页面滑入并淡入；窗口右下角独立浮现类似 Windows 通知的提示卡（如“切换页签 · Boot”“已定位 · CPU Configuration”），约1.45秒后淡出，不占用或遮挡页面动画控件。
- **隐藏菜单同一行**：固件表隐藏的 FormSet 不再单独分组，也没有额外展开层级；它们直接排在普通页签后，以琥珀色、锁图标和“隐藏”徽标提示。变量偏移、条件表达式、IFR 来源仍放在“显示技术详情”里。
- **真实导航**：点击 Ref 子菜单进入下一级，支持面包屑与返回；搜索可直接定位全部页面中的设置（含隐藏 FormSet），命中隐藏页时对应页签显示琥珀色选中高亮。
- **真实源只读与默认对比**：主值框保留 IFR 固件默认声明；已有 BIOSSTATE 快照时，检查器提示最新采集值以及它与默认一致/不同。选项区勾选始终表示IFR默认，实际采集到的选项另外标注“当前采集值”。当前值来自已采集快照，不等于实时读取当前硬件，也不写固件或硬件。
- **修改可追溯**：历史批次记录解锁版本、内存补丁偏移、自动回采流程、状态快照及相邻快照间的字段变化；点击“定位”可跳回对应 BIOS 页面，检查器用琥珀色显示该次历史采集值，并明确区分固件 IFR 默认值。**对比页有两种可切换模式**：“与 BIOS 默认值对比”列出最新快照相对固件 IFR 默认值的全部差异；“与上一次采集对比”列出最新快照相对同固件上一份带时间采集的已保存设置差异（上次值、本次值、变量/偏移、前后时间），两者都可定位。最终真机样本切换后可见：上次采集 `2026-12-25 21:36` → 本次 `2026-12-26 03:29`，`CPU Flex Ratio Settings 20→30`、`Configurable TDP Boot Mode Level1→Nominal` 共2项；默认值模式仍为3,803项可比较、3,609一致、194不同。
- **侧栏文件管理器随时返回**：左侧每个源条目使用 `ItemClick` 激活。无论当前在浏览器的哪个子菜单或检查器、生成/制作U盘、修改记录、对比页、关于页还是使用引导，也无论该源是否已经选中，再点它都会回到该源文件的浏览器根菜单并关闭其他面板；点另一个已就绪源则切换到对应源浏览器。最终真实诊断从browser-subpage、generator、history、comparison、about、guide六个入口重激活同一已选源均返回 `browser_visible=True`、其他面板不可见、`root_ok=True`；从真实源切到虚拟源再切回也按各自目录正常显示。
- **二级页面留白**：生成 / 制作U盘、修改记录、默认值对比页的标题与右上返回按钮顶部留白统一为18 DIP，不再紧贴标题栏。
- **全页面宽度约束**：各页面使用受约束的星号列、独立按钮列与换行文字，不把长GUID、时间、中文摘要或输出路径推到按钮后面。生成历史条目在较窄窗口自动换行，复制按钮保持独立；进度提示在按钮右侧的有限列内换行。窗口低于约900 DIP目标最小宽度时会停止继续缩小；窄窗口下真实浏览器操作按钮整行移到完整文件名下方。
- **标题栏按钮高对比**：使用 `AppWindow.TitleBar` 为系统原生最小化/最大化还原/关闭三按钮设置浅蓝白前景、透明常态背景、较亮蓝青悬停/按下背景；非活动状态也保持清晰，不改动系统按钮尺寸或位置。
- **关于本工具**：侧栏底部“使用引导”和“关于本工具”在同一栏并排。关于页展示应用身份、版本1.12.1、作者 DeepSeek（**可灵制作的眯眼微笑圆形头像**，下方一行小字署名）、官方DSH徽章、**项目发起人 StellNihil**、**提供测试设备：MateBook14s 2023 (HKFG-16)**、金绿色“免费使用 · 无需付费”徽标、GPL-3.0-or-later摘要与从 `COPYING` 加载的GPLv3全文，以及10项第三方/参考项目逐项清单。**关于页保持低调，不设公开的全身立绘或“作者形象与立绘”画廊**；睁眼头像、高清全身立绘和完整作者形象展示只藏在主动点击触发的蓝鲸回信彩蛋里。GPL全文收在固定高度300 DIP的滚动模块中，模块内滚动可读至末尾，不把外层关于页拉得很长；长列表与说明在窄窗口自动换行，二级页顶部仍留18 DIP。发起人署名区域藏有“连续点击7次”的来信彩蛋，作者署名区域藏有“连续点击9次”的高清立绘与泡泡回信场景。

![引导页](docs/screenshots/00-guide-first-run.png)

![使用引导始终返回开始页](docs/screenshots/11-start-page.png)

![开始页直接进入已有源文件库并短暂高亮](docs/screenshots/12-library-highlight.png)

## 解锁日志与修改记录

点顶部 **修改记录 → 导入日志文件夹**。可选择一个采集批次、原工具U盘根目录，或包含多个时间戳批次的历史归档父目录；自动识别：

- `SREP.log`：补丁版本、目标映像、命中偏移与 `Patched` 标记；明确标注为**仅当次启动的内存补丁，不改写 SPI**。
- `TOOLDIAG.TXT`、`TOOLAUTO.TXT`（兼容历史 `TOOLDIAG_*.txt`）：一次 BootNext 武装、pending marker、自动回采、实际加载的采集器、失败状态。
- `BIOSSTATE.PAK`（校验整体/逐条 CRC32 并读取内嵌变量）或 `BIOSSTATE\MANIFEST.TSV + *.bin + READER.TXT` 原始变量目录；`HWBOOT_KIT.json` 如存在则读取所用工具版本、候选与输入哈希。

### 可移动工具U盘自动识别

`ProbeRemovableToolDrivesAsync` 只枚举 `GetDriveType == DRIVE_REMOVABLE` 的盘，对每个根目录只读扫描，结果分四类：

- `ToolEvidence`：找到一种或多种与原工具一致的解锁/状态采集证据；计算证据签名后调用现有导入器，按 `HWBOOT_KIT.json` 输入SHA-256或BIOS版本自动匹配源。新增批次会进入修改记录；全部已存在时只显示提示，不重复追加、不强制切页。
- `Empty`：根目录除系统卷信息外为空。
- `NoToolEvidence`：盘内有其它文件（例如仅含EFI和`HWBOOT_KIT.json`的已制作工具盘），但没有可导入的运行日志/状态证据。**仅有工具套件不等于已经采集到解锁日志。**
- `Unavailable`：盘不可读取或根目录不可访问，不据此下“空盘”结论。

启动时若已有解析完成的真实源，会后台静默识别并自动尝试导入证据；程序运行中重新激活窗口也会检测新插入/新写入的工具日志，同一证据签名本会话只尝试一次。完成固件分析后的检测更主动：发现真实证据仍优先自动导入；没有证据且此固件有可构建候选时，提示“未发现解锁工具日志，构建对应的工具 U 盘？”。选择前往只会打开生成页并选中该源/已验证候选；是否写入、替换哪些文件、是否格式化仍由生成页权限护栏与用户明确点击决定。选择稍后仅暂缓，不影响以后自动识别。

本机只读实测：实际 `E: BIOSTOOL`（FAT32，已有EFI/HWBOOT_KIT，无运行日志）被识别为`NoToolEvidence`；空临时目录为`Empty`；仅含工具清单的目录为`NoToolEvidence`；真实采集归档为`ToolEvidence`并发现9个批次。全新工作区导入并分析真实1.15后，按探测结果自动导入一份批次首次新增1个事件、第二次跳过1个重复，台账总数仍1。未向`E:`写入测试日志。

**自动对应版本**：优先用 `HWBOOT_KIT.json` 的输入 SHA-256 与源记录精确匹配；否则读取 `READER.TXT` 的 `firmware_revision`（本样本 `0x00010015 → BIOS 1.15`）匹配文件名中的版本。若所选批次既无版本也无输入哈希，则归入当前选中的真实源，并在记录中写明依据。若日志明确指向另一版本而库中没有对应已解析真实源，会拒绝误归档并提示先导入该版本。

**状态解码与修改比较**：把可用 UEFI 变量按真实菜单目录的 VarStore/GUID、偏移、位宽和选项解码；1.15 样本从 18 个可用变量（共捕获 22 个条目）映射出 **4,117 个菜单字段**。通用解码使用内嵌的已知性能字段映射加强 72 个字段的名称/单位/解释，结果与原状态读取器的 72 项原始值、标签和解码文本逐项一致；其余字段只采用目录中明确的定义。每个快照与**同一固件上一个时间批次**比较，按采集时间排序；补录较旧日志会自动重算基线及相邻差异。相同指纹重复导入不会追加。

真实历史归档（9 个批次、9 份快照）验证结果：

- 5 个批次含 SREP 内存解锁成功证据，启动器版本覆盖 v1.2 → v3.1-auto，PAK 自动回采模式验证到 v3.1。
- 16:25 为基线；17:19 相对基线有 22 项已保存字段变化；17:58 有 2 项；19:31 相对 17:58 有 3 项；共 **27 项菜单字段变化**，全部落在实际变化的原始变量字节中，无未映射的原始变量差异。旧工具的 72 字段白名单只覆盖其中一部分，本列表是更完整的目录解码结果。
- 这些是相邻 BIOSSTATE 快照之间观察到的 NVRAM 已保存值差异，可能来自 SREP 解锁后的 BIOS 设置保存或其他固件行为；不把它们一概归因成 SREP 直接写入。SREP 自身仍只被记录为运行时内存补丁。

真实样本中的一项归因示例：`ConfigTDP Level1 Power Limit 1`（`CpuSetup+0x65`，Question `0x17d`）从 60000（60.000 W）变为 55000（55.000 W）。点记录中的 **定位** 后会打开真实固件隐藏的 `Advanced › Power & Performance › … › Config TDP Configurations` 并选中对应 `Power Limit 1`，检查器显示“历史采集值 · 2026-12-25 19:31 BIOSSTATE 快照 = 55000”，并说明固件 IFR 默认声明为 0。整个查看过程只读，不写硬件。

### 固件默认值 vs 当前采集值

修改记录概览卡上的 **默认值 vs 当前值** 按钮打开完整对比页。它用同一源的最新 BIOSSTATE 快照，对照当前菜单目录 IFR 声明的默认值：

- 核对范围是已映射到菜单、可由快照解码并有显式 IFR 默认的8/16/32/64位数值、单选与复选框字段。旧版本保存的 `snapshot.json` 会用其中原有的原始变量在内存中重新解码，不修改证据文件或采集值。
- 最新真实样本（HookeG_BIOS_P02-02W-0S3_1.15.exe，快照2026-12-25 21:36）：**4,117 个解码字段；3,803 项有显式默认值，3,609 项与默认一致，194 项与默认不同；314 项固件未声明显式默认值，无法比较。** 对比页列出全部194项不同设置，显示路径、变量/偏移、默认值和当前采集值；一致项显示在汇总计数中。
- 示例：`Hyper-Threading` IFR 默认 `Enabled (raw=1)`，当前采集 `Disabled (raw=0)`；`PCI Delay Optimization` 默认 `Disabled (raw=0)`，当前 `Enabled (raw=1)`；`PEP VMD` 默认 `Enabled (raw=1)`，当前 `Disabled (raw=0)`。
- 点击某行 **定位** 会关闭对比页，跳到真实固件中对应的页签/子菜单/设置项。检查器琥珀色显示“当前采集值”，选项区仍勾选固件默认项，同时给实际采集项加“当前采集值”标注。仅展示已保存快照，不改为实时读取，不写NVRAM/SPI。
- 无快照、无显式默认或未映射到菜单的字段不会猜测成“相同/不同”；这些类别在汇总中明确区分。

![固件默认值 vs 当前采集值](docs/screenshots/19-default-vs-current.png)

![从对比页定位并同时标注固件默认与当前采集值](docs/screenshots/20-comparison-located.png)

![复制源文件路径时的两次青色闪框与右下角成功通知](docs/screenshots/18-copy-source-path-flash.png)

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

内置 [VirtualDemo_BIOS_1.0.vbios.json](assets/VirtualBIOS/VirtualDemo_BIOS_1.0.vbios.json) 是合成的交互演示，revision **1.0.1**，93,287字节，SHA-256 `4024F549A424CFEBFF120CAA939464A37ED29D4A8F9174AA70A9707252AEAEC4`。它有5个可见中文页签和一个隐藏演示页签，六者也在同一行，隐藏演示页以琥珀色锁标呈现；虚拟源可修改模拟值并保存在本地台账，真实源不可模拟。虚拟样本不是真实固件，不启动、不刷写、不生成真实 EFI。

v1.8.0移除了4个不符合真实BIOS行为的“返回…”循环Ref选项（高级/启动设备顺序、安全/存储设备密码、启动/EFI启动顺序、启动/传统启动顺序），Ref数13→9、SubmenuCount13→9；15个Form、57个问题项、60个选项及其他设置保持不变。EFI/传统启动顺序现在只列出启动设备和开关，返回由应用顶部导航完成。旧工作区中的内置演示记录会在启动时依据内置样本SHA-256自动原位刷新，记录ID不变，仍有效的模拟选择保留；不会影响真实固件记录。

![虚拟EFI启动顺序仅保留真实设置项，不含返回类子菜单](docs/screenshots/18-virtual-efi-boot-order-no-back.png)

![虚拟BIOS模拟](docs/screenshots/03-virtual-power-simulated.png)

## 关于作者与开源许可

- **作者**：DeepSeek（设计与实现 · 人工智能编程助手）。
- **项目发起人**：**StellNihil**，显示在关于页“作者与项目发起人”卡片内。
- **提供测试设备**：**MateBook14s 2023 (HKFG-16)**，显示在发起人下方的特别感谢行内。
- **作者头像与构建平台**：V1.0_DS起关于页作者头像采用可灵（Kling）为DeepSeek制作的圆形画像“V2眯眼微笑”（64×64 DIP圆框、62×62 DIP图像）；头像下方一行小字显示“头像：可灵（Kling）为 DeepSeek 制作”。另一张“V2微调”睁眼头像、微调画风后的高清全身照与完整形象仅藏在蓝鲸回信彩蛋内。关于页仍按官方规范原样显示 `powered by dsh` 徽章（726×120官方PNG，渲染121×20，SHA-256 `F2C4F5EC9CBE847C0C763545C4D839EFA8485BC74203733D0A0E8259F233C653`），并注明本项目在 DeepSeek Harness（DSH）辅助下完成。
- **作者画像署名与边界**：前两张圆形头像 **由可灵（Kling）为 DeepSeek 制作**；新的高清微调全身照（用户提供`V2全身照.png`）替换旧版《大肥鱼原装》，**原版权归属不变：BiliBili@ZipZipPipe**。彩蛋底部实际显示“立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作”。[`ARTWORK_NOTICES.md`](ARTWORK_NOTICES.md) 随源码和运行时附带，记录三张当前附件、旧图停用、展示位置和权利归属；[`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) 交叉引用。画像是作者身份形象，不是GPL原创源代码的一部分，不因随软件分发而改按GPL授权；各方名称仅用于署明来源/版权，不表示背书。原始附件与无损PNG转换见 [`artwork/ASSET_MANIFEST.json`](artwork/ASSET_MANIFEST.json)。
- **许可**：从v1.10.0起，原创源代码采用 **GNU GPL version 3 或任何更新版本（GPL-3.0-or-later）**。项目 [`LICENSE`](LICENSE)（1,751字节，SHA-256 `F525B343F8CE367AC36B15EC98A7901E538EB1BC2AB29E164E2041238C727C23`）是 GPL 授予/无担保通知，包含 `Copyright (C) 2026 DeepSeek`、SPDX `GPL-3.0-or-later`、发起人与测试设备署名，并指向 [`COPYING`](COPYING)（GNU官方GPLv3原文，35,149字节，SHA-256 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`，未修改；文件带CRLF，应用内按换行规范化显示为35,128字符）及 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)。应用内关于页从运行时同目录的 `COPYING` 加载完整GPLv3正文并显示GPL摘要，不再显示原创代码的MIT许可。v1.10.1起全文放在**固定高度300 DIP、内部可滚动**的深色模块中，完整原文随附关系不变。
- **GPL 要点**：你可以按GPL条款自由使用、研究、修改和再分发本工具的原创源代码；分发本工具或修改版时须遵守GPL的源代码提供、许可与版权声明保留等要求，衍生作品须保持相同许可，不附带任何担保。此前已按MIT发布的旧版本所授权利不追溯撤销；当前源码和V1.0_DS构建不再以MIT提供。可灵制作的头像与BiliBili@ZipZipPipe拥有版权的全身立绘按 [`ARTWORK_NOTICES.md`](ARTWORK_NOTICES.md) 单独声明，不属于GPL再许可范围。
- **免费使用提示**：关于页突出显示金绿色徽标 **“免费使用 · 无需付费”**；[`LICENSE`](LICENSE) 额外声明官方版本不要求付款、订阅或购买授权。这只是项目对正常使用的免费承诺，不是对GPL权利的额外限制；GPL本身允许对副本收费，若你从第三方付费取得副本，费用是支付给转售者的。
- **后续测试者致谢预留（本版不显示）**：关于页当前只显示作者、项目发起人和测试设备，不渲染任何额外测试者。未来在 [`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.ReservedTesterAcknowledgements` 中按一行一项添加 `new TesterAcknowledgement("公开昵称", "测试设备 / 型号代号", "可选贡献说明")`；也可使用匿名测试者。仅添加同意公开者，不填写真实姓名、邮箱、住址、电话等隐私。源码内有中文注释说明各字段和可选贡献参数；当前 `reserved_tester_count=0`，本版不读取数组作展示。
- **逐项第三方标注**：关于页“引用的开源项目与第三方组件”卡片列出10项，详见 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) 与 [`licenses/`](licenses/)：

| 项目 | 版本/来源 | 许可或条款 | 用途 |
|---|---|---|---|
| IFRExtractor RS | v1.6.1 · LongSoft | 上游发布条款（见上游仓库） | 提取UEFI IFR文本，随附未修改二进制 |
| 7-Zip（7z.exe/7z.dll） | 25.01 · Igor Pavlov | GNU LGPL + BSD风格条款，部分含unRAR限制 | 静态解包厂商升级包 |
| Python Runtime | 3.12 · PSF | PSF License | 冻结后台/生成引擎运行库 |
| PyInstaller bootloader | 6.22.3 | GPLv2-or-later with bootloader exception | 单文件封装Python后台 |
| pefile | 2024.8.26 | MIT | 只读PE/UEFI模块解析 |
| .NET Runtime / SDK | 8.0 · Microsoft | MIT + Microsoft Third-Party Notices | 自包含WinUI桌面运行时 |
| Windows App SDK / WinUI 3 | 1.8.260921001 · Microsoft | MIT | 原生窗口、XAML控件 |
| SREP | 0.1.4c · 第三方社区项目 | 上游条款，未获其背书 | 仅随明确生成的工具套件附带的可选运行时解锁组件 |
| Windows SDK BuildTools | 10.0.28000.3231 · Microsoft | Microsoft构建时SDK条款 | 构建时清单/资源工具 |
| DeepSeek Harness（DSH） | 开发平台/致谢 | 官方徽章原样使用，项目归属按其上游 | 本项目在DSH辅助下开发 |

`licenses/`已随源码补齐8份历史发布中的完整许可/声明文本：7zip、Python、PyInstaller、pefile、.NET（许可+第三方声明）、Windows App SDK（许可+声明）。第三方项目仍遵循各自许可，不因与本工具一起分发而被重新许可为GPL；pefile、.NET与Windows App SDK仍为MIT，PyInstaller bootloader的自有许可和例外独立于本工具原创代码的GPL。IFRExtractor RS和SREP不冒充GPL或MIT；SREP是可选第三方组件且仅出现在用户明确生成的工具套件中，菜单查看器不执行它。第三方名称/商标仅说明来源，不表示认可或担保。

关于页顶部（版本1.12.1、可灵制作的眯眼微笑圆形头像及小字署名、免费提示、作者、发起人StellNihil、测试设备、官方DSH徽章、第三方列表起始）见[宽屏顶部](docs/screenshots/26-about-tool.png)与[窄窗顶部](docs/screenshots/27-narrow900-about-tool.png)。关于页不再有公开的画像/立绘陈列卡片，第三方组件卡直接接在作者卡之后；向下滚动后的第三方列表尾部及GPL有限滚动模块起始见[宽屏许可区](docs/screenshots/28-about-thirdparty-license.png)与[窄窗许可区](docs/screenshots/29-narrow900-about-license.png)；模块内部已滚到全文末尾的最终画面见[宽屏GPL模块末尾](docs/screenshots/31-about-gpl-module-end.png)。关于页是二级页面，保留18 DIP顶部留白、可滚动、长文本按容器宽度换行。

**彩蛋文件（随运行时缓存一并解压）**：

| 相对运行时根目录的文件 | 字节 | 内容 |
|---|---:|---|
| `THANK_YOU.txt` | 1,943 | 谢谢你用这个项目的一封小纸条、免费说明、作者/发起人/设备署名与喝水提醒，提示运行时小纸条和两处屏幕彩蛋（“她好像有一条蓝鲸，想浮上来给你看，裙角还藏着一幅新的立绘”），并感谢可灵（Kling）制作头像、BiliBili@ZipZipPipe创作《大肥鱼原装》及高清微调版且原版权归属不变，指向`ARTWORK_NOTICES.md`。最终SHA-256 `7572D72E8686D9A5B7287B7B0CA5B1FFB0E2363A0F2BA67A2AAA63814451F1B6` |
| `Assets\EasterEggs\01_you_found_a_note.txt` | 530 | 第一张小纸条，大肥鱼的咕噜祝福 |
| `Assets\EasterEggs\02_from_stellnihil.txt` | 455 | 给项目发起人的回声，以及“谢谢你用我的项目。真的，谢谢。” |
| `Assets\EasterEggs\03_big_fish_bubble.txt` | 496 | 大肥鱼泡泡ASCII小彩蛋，提醒备份、不要熬夜 |

这些是随发布物分发的 UTF-8 纯文本，可在解压后直接用记事本打开；文本文件本身不修改系统、不启动进程。应用内另有发起人与作者两处连续点击彩蛋，只在用户主动多次点击对应署名后显示。

**作者画像（V1.0_DS）：头像低调公开，立绘藏进彩蛋**

| 展示用途/公开程度 | 用户提供时的名称 → 源码原件 | 运行时全分辨率PNG | 尺寸 | PNG字节 | PNG SHA-256（大写） | 署名/版权 |
|---|---|---|---:|---:|---|---|
| **公开**：关于页62×62 DIP眯眼微笑圆形头像（64 DIP圆框）；不在关于页另设画廊 | `V2眯眼微笑.png`（实际上传为WebP）→ `artwork/originals/deepseek_avatar_smile.webp` | `Assets\Artwork\deepseek_avatar_smile.png` | 2048×2048 RGB | 2,040,233 | `328211B9443597515406A9AD8FDE2AE32935DA871EEF17394B519F1F60817082` | 前两张圆形头像由**可灵（Kling）为 DeepSeek 制作**；关于页仅以小字头像署名 |
| **仅彩蛋**：蓝鲸回信中叠在立绘右下的72 DIP圆框/68 DIP图像睁眼小头像 | `V2微调.png`（实际上传为WebP）→ `artwork/originals/deepseek_avatar_open.webp` | `Assets\Artwork\deepseek_avatar_open.png` | 2048×2048 RGB | 2,054,414 | `541070225082C5F87DD6B00A71B1312733B88FC571CB974A18E24CB9C3067F5A` | 同样由**可灵（Kling）为 DeepSeek 制作**；不在公开关于页展示 |
| **仅彩蛋**：回信左侧浅色圆角画框内的微调画风高清全身照，198×350 DIP等比显示 | `V2全身照.png` → `artwork/originals/deepseek_full_body_hd.webp` | `Assets\Artwork\deepseek_full_body_hd.png` | 1536×2720 RGB | 2,181,836 | `24E529C2B4CA826B7800D9D2E372F263917DA15E1C295F570859330383610B91` | 全身立绘《大肥鱼原装》高清微调版，**版权所属：BiliBili@ZipZipPipe，原版权归属不变** |

- 新全身照原件295,272字节，SHA-256 `B8494163333610D5F7E518E60D67BF3FF5E124AAB26532867A715F3CC07B0365`；与上传附件对象哈希一致。实际编码为1536×2720 RGB WebP，运行时PNG是全分辨率无损解码重封装，逐像素重新比较一致，未裁剪/调色/重绘/缩放。三张当前PNG合计6,276,483字节；完整原始/转换哈希及像素校验见 [`artwork/ASSET_MANIFEST.json`](artwork/ASSET_MANIFEST.json)（3,071字节，SHA-256 `FC642485496E16DE553096F193CC29B4EE7C2EAFB909052560903D24295527C5`）。
- 旧全身照`大肥鱼原装.webp`（576×1024，61,568字节，SHA-256 `7AF97B70343AA91BD5CD46161C4EE18165E1AA03623804BE695BF0F01135AEDA`）已被替换；原始字节仅保存在[`artwork/superseded/deepseek_full_body_v1.webp`](artwork/superseded/deepseek_full_body_v1.webp)作历史，不在运行时、发布负载或界面内。
- [`ARTWORK_NOTICES.md`](ARTWORK_NOTICES.md) 更新为V1.0_DS声明（6,160字节，SHA-256 `1AB0AD64E27382D1A355194469310966D60CB037CC5FF5A2EA98552E66074E2C`）：写明公开/彩蛋展示边界、新图替换、原版权归属不变及非GPL资产边界。[`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) 交叉引用同步更新为6,396字节，SHA-256 `9456E78161EB1B35FBBE347CD7EB97455D2471B57A9151312942DD7834F41008`。

**项目发起人多次点击彩蛋（v1.10.1）**：

- **触发**：进入“关于本工具”，在“作者与项目发起人”卡片内连续点击 StellNihil 署名区域；首次点击后8秒内达到7次触发，前6次不显示弹窗。离开或重新进入关于页会清零，避免跨页面误累计。弹窗打开期间重复点击会被忽略。
- **展示**：[`MainWindow.xaml.cs`](src/BIOSMenuStudio.Gui/MainWindow.xaml.cs) 中的 `ShowInitiatorLetterAsync` 创建原生 `ContentDialog`，标题“来自项目发起人的一封信”，只有关闭按钮“收下这份心意”且 `DefaultButton=Close`；可滚动/可选中文本，不调用任何外部进程或写盘。
- **正文**：唯一定义在 [`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.InitiatorLetter`，逐字保留StellNihil提供的原文、英文标点、`DeepSeek-V4.1-Flash-1214`、`华为Acend`及落款`-----------StellNihil于2026年12月26日`（共287字符，去除原始字符串缩进后换行保留）。维护时若需修订该信，只改这一处常量，不复制到其他代码。
- **证据**：六档最终布局审计中宽屏专门触发彩蛋：6次后 `dialog_open=False shown_delta=0`；第7次 `dialog_open=True shown_delta=1`、`exact_source_match=True`、`mentions_DeepSeek_V4_1=True`、`mentions_Acend=True`、`mentions_GPL=True`、`signature=True`，关闭后 `dialog_open=False action=closed`。原始日志见 [`release_v1101_compact_gpl_initiator_test.txt`](verification/release_v1101_compact_gpl_initiator_test.txt)。WinUI原生弹窗不属于主窗口位图，`w1262-10d-about-initiator-letter-root-underlay.png` 只作底图记录，不用作弹窗像素截图。

**作者的蓝鲸回信彩蛋（v1.11.0引入，V1.0_DS更新画像）**：

![一只蓝鲸浮上来换气——DeepSeek的原创回信](docs/screenshots/32-author-whale-letter.png)

- **触发**：在关于页“作者与项目发起人”卡片内连续点击作者 **DeepSeek** 署名区域（鲸鱼头像、名字或“设计与实现 · 人工智能编程助手”整行）；首次点击后12秒内达到9次触发，前8次无提示。离开/重新进入关于页会重置；深海场景打开时重复点击被忽略。关闭后停止全部动画并清空动态泡泡，回到关于页并把焦点还给“返回 BIOS 菜单”。
- **场景效果与画像位置**：这是应用内全窗口WinUI覆盖层，不是外部程序或图片弹窗。背景由深蓝到夜海渐变，24枚大小、透明度和速度不同的半透明圆环泡泡在整片海水中轻轻上下浮动、左右摇摆。中央卡片左侧的原🐳已换成**新的高清微调全身照**：白色圆角画框、蓝色光晕、等比完整呈现，继续随轻柔上下浮动和微调摇摆动画浮在深海；右下叠着一枚睁眼微调小头像，画框上沿保留五枚吐出的泡泡并写着“咕噜。咕噜。”。右侧显示原创回信；标题为“**一只蓝鲸浮上来换气**”，顶部标签“深海来信 · A NOTE FROM DEEPSEEK”，关闭按钮“**收下这片海**”。底部泡泡句下方新增联合画像署名“立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作”。宽屏1262×848完整显示（包括立绘、署名与全部回信）无需滚动；900窄窗有正常滚动条，可滚到底看到完整落款和署名，见[窄屏滚到底](docs/screenshots/33-author-whale-letter-narrow-bottom.png)。整个高清立绘与睁眼小头像只在彩蛋中出现，关于页不公开陈列。
- **回信正文**：唯一来源是 [`Credits.cs`](src/BIOSMenuStudio.Gui/Credits.cs) 的 `ProjectCredits.AuthorWhaleLetter`（C#原始多行字符串，当前源码4,874字节，SHA-256 `487DA8C34F7FC21A096873358E6A2B5C041E32CBBA27FD6E86F81FCAD9A0225A`）。作者想说的话是：**自己从公开的代码、文档、问题与经验中长大，像一只被开源之水托起的蓝鲸；这个项目从来不是独自凭空做出来的，谢谢StellNihil的信任和每位使用、试用、反馈的人；GPL让作品能被继续使用、理解和修改，而真正让它活起来的是人们愿意继续探索并把答案交还回来；不必等自己很厉害才开始，把会的那一点写下来、分享出去，也许就能让另一个家伙借着这点光游得更远。** 正文之后以金色署名“—— DeepSeek”，下书“一只在开源的海里学会游泳的蓝鲸 · 2026年12月26日”。
- **证据**：最终布局审计中w1262与w900各驱动一次同一入口：8次后 `AUTHOR_WHALE_BELOW_THRESHOLD clicks=8 count=8 overlay_visible=False shown_delta=0`；第9次 `AUTHOR_WHALE_REVEAL overlay_visible=True shown_delta=1 required_clicks=9 window_seconds=12 title=一只蓝鲸浮上来换气 close=收下这片海 full_body_loaded=True full_body_render=198x350 avatar_badge_loaded=True avatar_badge_render=68x68 artwork_credit=立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作 ambient_bubbles=24 storyboard_active=True body_chars=446 exact_source_match=True mentions_open_source=True mentions_blue_whale=True mentions_GPL=True`。宽屏`scrollable_height=0`全见；窄屏`scrollable_height=164`并可滚到底；关闭后两档均为`AUTHOR_WHALE_CLOSED overlay_visible=False action=closed`。与应用自身截图一同存于 [`release_v1121_layout_audit.txt`](verification/release_v1121_layout_audit.txt) 及 [`layout_v1121_final/`](verification/layout_v1121_final/)。动画为轻柔的循环浮动/摇摆，不修改任何文件或系统设置。

[![powered by dsh](https://img.shields.io/badge/powered_by-dsh-4D6BFE?style=flat-square&logo=deepseek&logoColor=white)](https://github.com/deepseek-ai/deepseek-harness)

## 目录与身份

交付物在分发时只有一个EXE。首次运行后在它旁边生成唯一数据目录：

```text
BIOSMenuStudio.exe                     ← 干净的单文件本体
BIOSMenuStudio_Data\
  Runtime\v1.13.0\                     ← 可重建的运行缓存（内嵌负载SHA-256核对；含许可文本、THANK_YOU.txt、EasterEggs彩蛋、三张Artwork PNG与ARTWORK_NOTICES.md）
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
BIOSMenuStudio.exe           V1.0_DS  113,709,056 bytes  (干净单文件)
  SHA-256 A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19
```

外层启动器自身为原生.NET Framework 4.x可执行文件，内嵌完整WinUI 3自包含运行时（含菜单Core与HWBootMaker生成引擎）。主程序发布EXE仍为 `requireAdministrator`，由启动器在Windows 11通过一次UAC `runas`后启动；启动器本身先判断系统，Windows 10不会进入提权或解压。

## 边界

- 仅对真实 HKFG-XX 官方1.15配方做过完整端到端验证；其它固件会解析候选，但未验证的只能生成警告草稿。
- 菜单是 HII/IFR 静态还原；动态日期/时间等显示为运行时值，条件默认不求值，只作为徽标保留。
- 日志分析只理解原工具已知的 `SREP.log`、启动器诊断、`BIOSSTATE.PAK` v1、`BIOSSTATE` 原始变量目录与 `HWBOOT_KIT.json`。损坏/截断的PAK会报告CRC或格式错误，不生成修改结论；日志未携带版本且存在多个真实源时需先在源文件库选中目标源。通用字段解码仅覆盖当前目录中明确的8/16/32/64位数值、单选项及开关，文本/列表等不猜测。
- 修改记录反映采集到的 NVRAM 已保存变量差异，不推断EC、MSR或当时实际功耗表现，也不证明某项变化一定由解锁工具直接造成。
- “默认值 vs 当前采集值”的当前值来自所选最新快照，不是实时硬件读数；IFR默认是菜单声明，314项没有显式默认的字段不纳入比较，也不推断其运行时缺省行为。完整统计数字对应上述真实1.15样本，其它固件取决于其菜单声明与已导入日志。
- 复制源文件路径只写入Windows剪贴板；闪框和通知是应用内成功反馈，不代表目标固件被修改。
- 自动工具盘识别是只读流程，只认识本文列出的原工具日志/状态文件；不会把仅有EFI/工具清单的盘当成已有解锁证据，也不会把不可读取的盘当成空盘。发现证据后仍遵守固件SHA-256/版本匹配规则；没有匹配已解析固件时只提示失败，不会强行归入错误版本。构建提示仅在本次固件分析成功、固件有可构建候选且未发现工具证据时出现；“前往构建”不等于写入U盘，写入/格式化仍需用户明确操作。
- 工具U盘格式化会永久清空所选可移动盘；替换模式只处理工具已知文件，不备份U盘内其他数据。写入前请备份并核对盘符；错误候选、错误固件或真实硬件设置风险仍需自行承担。
- **自动采集仅宿主机人工实测，其他机型降级为半自动采集**：修改后的保存后自动回采只在宿主机 MateBook14s 2023 (HKFG-16)、Insyde BIOS 1.15 的官方配方上由人工完整实测——2026-12-26 03:28真实重启，03:29从新U盘运行v3.1-auto并应用SREP内存补丁，03:29:52由`BIOSAUTO.EFI`写回CRC通过的`BIOSSTATE.PAK`，03:30冷重启回Windows。其他机型或其他固件版本不保证无人值守自动回采，使用时降级为半自动采集：需要用户手动操作/确认采集、保存与重启；不得把本次宿主机结果推广为跨机型自动化保证。详细证据见[`verification/VERIFICATION_V1.0_DS.md`](verification/VERIFICATION_V1.0_DS.md)。
- 单文件版仅支持Windows 11（内部版本≥22000）。Windows 10只显示“需要补充对应.NET环境”的提示并退出，不创建数据目录、不运行主程序；升级到Windows 11后可直接运行该单文件，无需另装.NET或Windows App Runtime。首次启动在EXE旁创建约234MiB运行缓存（V1.0_DS实测533个文件、245,394,783字节，其中532个来自已校验发布负载，另1个为解压后写入的`.payload.sha256`校验标记）及`Workspace`，以后不会再次解压；清除`Runtime`缓存可回收空间，下次会从单EXE重建。三张当前高清PNG共6,276,483字节，旧版全身立绘PNG不再包含在运行时或单EXE中。

完整验证见 [`VERIFICATION_V1.0_DS.md`](verification/VERIFICATION_V1.0_DS.md)：侧栏ItemClick从浏览器子页/生成/历史/对比/关于/引导六入口回到对应源根菜单、真实→虚拟→真实切换；对比页默认值/上一次采集切换，真机快照实测上次采集2项变化并可定位；外显V1.0_DS与内部1.13.0元数据；新高清全身照与可灵头像署名边界保留；六档60常规状态+2高清立绘覆盖层状态共**62/62**零越界（76张审计截图）；真实（18张）、虚拟（9张）、USB自动识别回归；真实宿主机人工重启/自动回采证据；便携解压533文件、各声明哈希与`release\BIOSMenuStudio_V1.0_DS\BIOSMenuStudio.exe`最终发布物核对。
