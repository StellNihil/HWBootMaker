# BIOS Menu Studio v1.0.0 — 把导入 BIOS 的真实菜单结构还原成图形界面

> [!IMPORTANT]
> **验证范围更正（以仓库根目录 README 为准）**：目前确认通过的仅是**文件浏览器**在 **2023–2026 年的 Insyde BIOS、华为 / 联想双 CPU 平台**固件上的**静态解析验证**；**真机实测尚未进行**。下文关于验证、真机或具体样机结果的描述均为历史开发资料，不构成当前已真机验证的声明。

**这是按澄清后的目标重做的应用：不是固件分析台账，而是打开一份 BIOS，就看到它自己的页签、子菜单、设置项、选项、默认值、帮助和显示条件，并用 Windows 原生 WinUI 3 界面浏览。**

```text
导入的 BIOS / 官方升级 EXE / ZIP
        ↓ 静态解包，不执行输入文件
原始 UEFI 模块中的 HII Form / String 包
        ↓ 真实 IFR 提取 + 语法解析
FormSet（顶层页签） → Form（页面） → Ref（子菜单） → OneOf / CheckBox / Numeric / …
        ↓
BIOS Menu Studio 图形菜单 + 路径检查器 + 全局搜索
```

每个导入源都有独立记录、独立源快照、独立菜单目录和模拟状态。内置一份**合成虚拟 BIOS 演示菜单**，首次启动即可在 Windows 上点击页签、进入子菜单、选择选项，无需真实固件或硬件。

> 本应用是**静态菜单浏览器**。它不启动固件、不模拟 x86/UEFI 指令、不写 NVRAM、SPI、EC 或 U盘。真实固件始终只读；只有明确标注为“虚拟 BIOS”的合成演示源允许在界面内修改模拟值，且不会离开应用台账。

![真实1.15：搜索Hyper-Threading并定位到固件表隐藏的完整Advanced菜单](docs/screenshots/07-real-search-hyper-threading.png)

## 1. 直接启动

Windows 10 1809+ / Windows 11 x64。发布包自包含 .NET 8 与 Windows App SDK 1.8，无需安装 Python、.NET、7-Zip、FWAtlas 或 IFRExtractor。

```text
BIOSMenuStudio.exe                     ← WinUI 3 图形主程序
engine\BIOSMenuCore.exe                ← 冻结的菜单重建后台（FWAtlas + IFR 解析 + IFRExtractor + 7-Zip）
Assets\VirtualBIOS\VirtualDemo_BIOS_1.0.vbios.json
VirtualBIOS\VirtualDemo_BIOS_1.0.vbios.json ← 同一虚拟菜单档案的独立附带副本
docs\screenshots\                      ← Release 自包含版本实际渲染的7张界面截图
verification\                          ← 真实/虚拟诊断、Release台账和后台日志
source\                                ← 后台、Core、WinUI 3、虚拟样本生成器和重建脚本
```

双击根目录 `BIOSMenuStudio.exe`。请保留完整文件夹。

首次启动会自动载入虚拟 BIOS，显示 **主页 / 高级 / 安全 / 启动 / 退出** 五个可见页签，以及单独的 **“固件表标记为隐藏的 FormSet：工程调试（隐藏）”** 演示区。无需导入即可操作。

工作区默认在 `%LOCALAPPDATA%\HWBootMaker\MenuStudio`，不可写时回退到程序旁的 `Workspace\`；侧栏底部显示实际位置。也可 `BIOSMenuStudio.exe --workspace D:\SomeDir`。

## 2. 界面如何对应 BIOS 菜单体系

### 2.1 左侧：每个上传/导入的源各自独立

- “导入 BIOS / 固件”打开 Windows 11 原生文件选择器，支持官方升级 EXE、ZIP、原始固件 `.bin/.fd/.rom` 等，也支持 `.vbios.json` 虚拟菜单档案。文件仅在本地读取。
- “添加虚拟 BIOS 演示”再创建一份独立的合成源记录，可以有多份不同模拟状态。
- 每条记录有唯一记录号、源状态、页签/页面/选项概览。切换记录时，中间菜单、右侧检查器、搜索索引和模拟值都切换为该源自己的数据。

```text
<workspace>\
  library.json
  runtime-temp\
  sources\<recordId>\
    source\<源文件快照>
    catalog\menu_catalog.json             ← 虚拟源（直接附带）
    或 artifacts\
      menu_catalog.json                   ← 真实源结构目录（含来源模块、IFR行号、选项、条件）
      MENU_PATHS.txt                      ← 全部真实菜单路径的可读索引
      ifr_work\fw001\...uefi.ifr.txt      ← 真实提取出的 IFR 文本
      fwatlas\extracted\...               ← FWAtlas 静态解包的固件
      fwatlas\firmware\fw001_modules\     ← 从真实固件提取的原始 UEFI 模块
```

不同来源不会共享菜单或模拟值。重复导入同一文件也各自建立隔离记录。

### 2.2 中央：还原实际 BIOS 风格的菜单页面

对真实1.15，顶栏顺序不是手工写死的，而是由 `H2OFormBrowserDxe` 中连续的 `GUID + u32 可见性标志` 表与 SetupUtility 各 HII FormSet GUID 对照得到：

```text
可见页签（H2OFormBrowser flag=1）：
Main → Advanced(紧凑/默认可见) → Security → Power → Boot → Exit

固件表标记隐藏（flag=0，单独琥珀色分区）：
Main（隐藏替代 FormSet）    Advanced（完整的隐藏大 FormSet）
```

![真实1.15：真实页签、隐藏FormSet分区、Main菜单项](docs/screenshots/05-real-main.png)

- 顶层按钮标题直接使用固件 FormSet 原文；真实的 `EXIT` 显示为 `Exit`，其余保持原名。隐藏 FormSet 不混入正常页签，用锁图标和琥珀色明确标出。
- 点击一个 `Ref` 子菜单立即进入目标 Form。顶部显示当前真实路径面包屑（如 `Advanced › CPU Configuration`）并有真实返回历史；循环引用可正常返回，不会无限展开。
- 设置行左侧的类型标签来自 IFR 操作码：

| 标签 | IFR 类型 | 界面含义 |
|---|---|---|
| 子菜单 | `Ref` | 点击进入目标 FormId |
| 单选 | `OneOf` | 显示固件默认选项；右侧检查器列出全部值 |
| 开关 | `CheckBox` | Disabled / Enabled 固件默认声明 |
| 数值 | `Numeric` | 默认值、最小/最大/步长；虚拟样本可调模拟值 |
| 操作 | `Action` | 固件回调动作；静态界面不执行 |
| 密码 | `Password` | 只显示密码项存在，从不读取或显示真实密码 |
| 日期/时间 | `Date`/`Time` | 固件运行时动态值，标记“固件运行时值” |
| 只读 | `Text` | IFR 的只读文本/信息字段 |
| 文本 | `String` | 字符串变量及默认文本 |
| 分节 | `Subtitle` | 真实 BIOS 页面的分组标题 |

- 真实固件显示值来自 IFR 的**固件默认声明**，不是本机当前 NVRAM 设置；应用绝不把它冒充当前机器值。
- `SuppressIf`、`GrayOutIf`、`DisableIf` 等 VFR 条件作为行上的“条件隐藏 / 条件置灰 / 条件禁用”标签保留。完整结构视图仍展示被条件包裹的项目，以便查找固件里存在但运行时可能不出现的设置。

![真实1.15：Boot页面的真实设置行与条件标签](docs/screenshots/06-real-boot.png)

### 2.3 右侧：菜单路径与 IFR 证据检查器

选中任一设置项后显示：

- 原始 Prompt、Help 文本（真实固件英文内容原样保留）；
- **完整菜单路径**，可一键复制；
- 默认值及值类型；真实源明确标“真实固件保持只读”；
- 选项列表、默认选项标记（真实源控件禁用，只读）；
- `QuestionId`、`VarStoreId`、`VarOffset`、`Size`、`Flags`、范围/步长；
- VFR 条件种类和原始表达式，例如 `GrayOutIf: EqIdVal QuestionId: 0x1549, Value: 0x1`；
- 来源模块、ifr form/string package 编号、物理 IFR 源文本行号、IFR 文件实际位置，可“定位 IFR 提取文本”。

### 2.4 全局搜索：直接找到设置对应的层级路径

检查器顶部的搜索框索引**所有 FormSet 的所有 Form 和条目，包括固件表隐藏的 Form 以及未被 Ref 引用的提取表单**。输入名称、帮助关键字、QuestionId、VarOffset 等即可下拉定位。

Release 实测：搜索 `Hyper-Threading` 直接切到隐藏的完整 `Advanced`，打开 `Advanced › CPU Configuration › Hyper-Threading`，自动选中该行并显示：

```text
OneOf · IFR 行 1353
固件默认 Enabled
可选值 Disabled / Enabled（真实源只读）
QuestionId 0x1417 · VarStoreId 0x3 · VarOffset 0x5 · Size 8 bits · Flags 0x10
显示条件：
  SuppressIf: EqIdVal QuestionId: 0x109D, Value: 0x0
  GrayOutIf:  EqIdVal QuestionId: 0x1549, Value: 0x1
来源：SetupUtility · IFR form package 3 / string package 0 (en-US) · 源文本行 1353
```

截图见本文顶部。

## 3. 虚拟 BIOS：可直接点击的合成 BIOS 菜单

附带文件：[VirtualBIOS/VirtualDemo_BIOS_1.0.vbios.json](VirtualBIOS/VirtualDemo_BIOS_1.0.vbios.json)

| 属性 | 值 |
|---|---|
| 大小 | 91,718 字节 |
| SHA-256 | `F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122` |
| 性质 | **完全合成的菜单演示档案**，不是真实厂商固件，不是可启动/可刷写的 BIOS 镜像 |
| FormSet | 6 个：主页、高级、安全、启动、退出（5个默认可见）+ 工程调试（隐藏） |
| 页面 | 15 个 Form，含 `高级 › 电源与性能`、`高级 › 存储配置 › 启动设备顺序` 等二/三级路径 |
| 设置 | 57 个问题项、60 个选项，包含 OneOf、CheckBox、Numeric、Action、Password、Text、Date、Time、Ref |

演示菜单提供真实 BIOS 常见的交互层次，例如：

- 主页：虚拟机型信息、BIOS/EC 版本、日期/时间、GOP开关；
- 高级：VT-x、VT-d、固件Guard；处理器配置中的 Hyper-Threading、Turbo Mode、活动核心数；电源与性能中的平台模式、PL1/PL2、条件置灰与条件隐藏；图形/存储子菜单及第三层启动顺序；
- 安全：管理员/用户密码占位、Secure Boot、TPM、存储密码子菜单；
- 启动：启动类型、快速/静音启动、USB/PXE，EFI 与传统启动顺序子页；
- 退出：保存/放弃/恢复默认演示 Action；
- 隐藏“工程调试”：展示固件表 flag=0 时的锁定样式。

**虚拟源可交互模拟：**点击“高级”→“电源与性能”→选择“平台性能模式”，右侧出现可用的单选项。选择 `Performance` 后，行读数变为 `Performance` 并出现紫色“模拟值”，检查器显示“恢复此接口的固件默认值”，底部显示“模拟更改 1 项 · 未写入硬件”。此选择保存在该虚拟记录的 `library.json` 中，重启恢复；“重置模拟选择”可一键恢复默认。Numeric 字段同样提供范围受限的 NumberBox 模拟。密码/操作仅展示，不执行任何真实行为。

![虚拟BIOS：选择Performance后仅更新界面模拟值](docs/screenshots/03-virtual-power-simulated.png)

**真实源不可模拟：**Release 视觉/行为自检调用核心写入接口验证 `real_source_simulation_allowed=False`；真实固件的选项控件禁用、设置行不会出现“模拟值”。这确保图形浏览绝不修改真实值。

虚拟样本由 `source\src\VirtualBios\make_virtual_bios_menu.py` 确定性生成，所有机型、字段、选项、隐藏页签均为演示。它不含 x86/UEFI 机器码，不启动虚拟机，不刷写真实设备，也不应作为真实解锁/硬件能力证据。

## 4. 真实官方1.15固件的还原结果

通过 Release 自包含版实际导入 `HookeG_BIOS_P02-02W-0S3_1.15.exe`（5,988,408字节，SHA-256 `4B527E81843E921803D42D8921F48022264D7130703FFB592E2DDD871E90E35D`）：

| 指标 | 实测结果 |
|---|---|
| 固件家族/规模 | Insyde H2O；1个固件候选、30固件卷、484 PE模块 |
| 扫描模块 | 484，其中 13 个含可枚举 HII Form 包（包括其它固件组件） |
| Setup FormSet | **8** 个，全部与 H2OFormBrowser 表8条记录一一匹配 |
| 可见 / 隐藏 | **6 默认可见 / 2 固件表隐藏** |
| 页面 | **210** 个 Form，其中 **204** 个由根菜单 Ref 链引用可达；其余用于搜索/提取保留 |
| 设置项 | **4460** 个问题项 |
| 选项 | **8283** 个 |
| Ref 子菜单入口 | **212**（提取结构计数） |
| 带VFR条件条目 | **4448**（同一项可有多层条件） |
| 提取中间文件 | 58份 IFR 文本（其他 HII 模块的结果也保存在该源 artifacts，只将 Setup/可见性匹配的 FormSet 放入菜单目录） |
| Release导入到可用菜单耗时 | 整进程约18秒（含复制、解包、扫描、IFR、解析、7张截图与退出） |

除8个Setup FormSet外，后台还观察到21个其他HII FormSet（如SecureBootMgrDxe、BootMaintDxe、H2OFormDialogDxe等），它们记录在目录的 `otherFormSets` 供追溯，不混入 Setup 页签。完整 Advanced FormSet `C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC` 本身有187个 Form、4314个问题项、8164个选项，界面可浏览并有锁标识；仅静态展示，未执行 SREP 解锁。

真实英文标签采用对应表单的正确 en-US 字符串包：安装包固件中的完整标签来自 SetupUtility 字符串池；若错误交叉使用其它语言/字符串包会出现 `InvalidId`，后台通过候选质量评分选择正确配对并在目录中记录 form/string package 编号。本机另一 zh-CN 包只有少量字符串，对主设置界面多数为 InvalidId，因此真实固件保留其可用的英文原文，应用自身 UI 为中文。

## 5. 后台技术实现

`engine\BIOSMenuCore.exe`（v1.0.0，9,930,231字节，SHA-256 `CB3B00A0C3B0CF2AC6CA7D36A722D18E1BFC03AB82551676D6925BABADDF4B79`）：

1. 复用 FWAtlas `Analyzer(extract_modules=True, emit_runtime_drafts=False)` 静态解包输入，提取所有原始 PE/TE 模块；不运行厂商 EXE，不刷写。
2. 对提取的每个模块调用 IFRExtractor RS v1.6.1 `list`，找出真实 UEFI HII form/string packages；预置 en-US，缺失时回退可用语言。
3. 对含 HII 的模块用 `lang en-US` 生成全部 form×string 组合，然后按标题/InvalidId/真实Prompt数量评分，选出正确字符串配对；记录物理 IFR 行号。
4. `menu_parser.py` 将 text IFR 解析成树：FormSet → 顶层Forms → Ref目标映射/BFS路径 → 问题项/选项/Default/范围/VarStore/条件表达式嵌套。支持多行Help含引号/newlines，不把帮助续行当opcode。
5. 把 H2OFormBrowser 表 GUID/flag/order 与 FormSet 匹配，给出默认可见性和真实页签顺序。
6. 输出 `menu_catalog.json` 与 `MENU_PATHS.txt`。WinUI仅读取结构化目录，不在界面层猜菜单。

完整真实1.15目录约7.78MB；真实标签、字段、Help、条件都来自实际固件。

## 6. 本次验证

完整证据见 `verification\VERIFICATION.md` 和 release 根目录的验证文本。摘要：

- 官方1.15真实目录：Release 自包含版 `--import` 端到端成功，退出码0，无错误日志；8 FormSet / 6可见 / 2隐藏 / 210 Form / 204可达 / 4460问题 / 8283选项。
- Release 自包含视觉诊断由应用自身 `RenderTargetBitmap` 对同一代码的真实WinUI窗口渲染，7张均 **2520×1584 PNG**：4张虚拟（主页、高级、选择模拟值后的电源页、隐藏FormSet）和3张真实（Main、Boot、通过搜索进入隐藏完整Advanced的Hyper-Threading）。
- 虚拟交互：`平台性能模式 = Performance` 后 `simulated_count=1`；实际 `library.json` 中该记录的模拟字典含运行时键与 `Performance`，重启载入时重新应用；源SHA-256保持不变。
- 真实只读：调用核心模拟写接口被拒绝 `allowed=False`，真实Ledger的 `simulatedSelections` 为空；真实值只来自 IFR 默认声明。
- 搜索：真实目录中 `Hyper-Threading` 命中隐藏 FormSet 的 CPU Configuration，选项2、条件2、默认 Enabled，界面实际切换至该隐藏页签并选中该行。
- 后台冻结EXE单独运行官方1.15成功，产出目录结构与源码版本语义一致；具体Release版运行日志保存在验证目录。

![虚拟BIOS：固定风格真实菜单与隐藏FormSet分区](docs/screenshots/02-virtual-advanced.png)

## 7. 证据/边界

- **真实固件是只读静态结构浏览**：显示的是 IFR 固件默认/可用选项声明，不是当前 NVRAM 实时值。时间、日期、动态文本等没有默认常量时显示“固件运行时值/只读”。
- 条件条目以徽标保留，不会在应用内求值并由条件动态隐藏真实页面。可见性最终由真实固件运行时决定；本应用不执行条件，也不改变条件。
- 固件表隐藏的 FormSet 仅说明 H2OFormBrowser 的 flag 为0；本应用没有刷写、解锁或向真实设备注入任何东西。隐藏完整 Advanced 中显示的选项是提取到的静态内容。
- **虚拟 BIOS 是 UI 演示，不是真机/真固件测试成绩**。它的菜单、值、选项和 Action 都是合成的；输入 `.vbios.json` 时仅由本应用解释，IFRExtractor/固件不加载它。
- 目前端到端实测真实样本为 HKFG-XX 官方1.15。后台面向带 HII/IFR 的 UEFI 固件设计，遇到其它Insyde/华为版本会重新提取；其它厂商若没有可识别的 Setup HII 或使用不支持的压缩/格式会报错，不会伪造菜单。没有对所有机型做兼容性声明。
- 不支持写入/修改真实NVRAM、刷写固件、绕过密码或执行BIOS动作。这些不是未完成的UI按钮，而是静态结构浏览器明确不做的危险操作。

## 8. 重建

工程目录：

```text
menu-studio\
  backend\biosmenu_core.py + menu_parser.py   后台与IFR解析器
  backend\vendor\ifrextractor.exe             IFRExtractor RS v1.6.1（第三方）
  src\VirtualBios\make_virtual_bios_menu.py   虚拟菜单档案生成器
  src\BIOSMenuStudio.Core\                    菜单模型、后台调用、源级台账、模拟持久化
  src\BIOSMenuStudio.Gui\                     WinUI 3 XAML/code-behind
  build_release.ps1                           重建后台和自包含GUI
  tests\                                       诊断日志、台账、编译证据
  docs\screenshots\                            最终Release渲染截图
```

```powershell
# 工作区已有便携.NET 8.0.419 SDK与PyInstaller 6.22.3/pefile；在其它机器需先准备依赖。
.\build_release.ps1
# 输出 menu-studio\dist\BIOSMenuCore.exe 与 menu-studio\publish\win-x64\
```

脚本显式把 XAML 编译器生成的 `BIOSMenuStudio.pri`、XBF、图标补入 publish 目录；否则该 SDK 的 `dotnet publish -o` 会漏掉 PRI，未打包 WinUI 应用会在启动前失败。本工程的发布版已按此修正并通过自包含Release实测。

已验证脚本可完整重建，GUI的exe/dll/pri哈希相同。PyInstaller onefile的PE容器不是逐字节可复现构建；重新打包的后台可执行文件哈希可能与交付原件不同（功能源码相同），发布包以`verification\VERIFICATION.md`列出的、经过全部Release诊断的原件为准。

第三方组件（IFRExtractor RS、FWAtlas/7-Zip、PyInstaller/pefile、.NET/Windows App SDK）的许可与来源见发布包 `licenses\` 与 `THIRD_PARTY_NOTICES.md`。
