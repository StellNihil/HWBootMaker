# HWBootMaker 源件工作台 v1.1.0 — 原生 WinUI 3 图形界面

> **公开版本说明**：本页历史截图会显示本机路径，已替换为「已移除」占位图；功能与验证文字保留原样。

> [!IMPORTANT]
> **验证范围更正（以仓库根目录 README 为准）**：目前确认通过的仅是**文件浏览器**在 **2023–2026 年的 Insyde BIOS、华为 / 联想双 CPU 平台**固件上的**静态解析验证**；**真机实测尚未进行**。下文关于真机验证、自动回采、具体样机与测试结果的描述均为历史开发资料，不构成当前已真机验证的声明。

HWBootMaker 现在有一个**原生 WinUI 3（Windows App SDK 1.8）桌面界面**，用来按源文件管理整个静态分析过程：导入官方 BIOS 升级包 → 看它在哪个固件里被解包 → `H2OFormBrowserDxe` 在哪里 → 哪些 GUID 是零标志候选 → 引擎实际生成的 SREP 配置是什么 → 为此源暂存的套件在哪里。

图形程序是 `HWBootMaker.exe`（发布根目录），底层仍调用此前真机验证过的冻结单文件 CLI：`engine\HWBootMaker.exe`。**底层 CLI 一个字节都没有改**，SHA-256 仍是 `2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3`。

> **范围说明**：图形界面首版提供源件台账、静态分析、路径定位、候选/配置查看、分析报告和**暂存套件**。真正格式化/写入可移动U盘仍由冻结 CLI 完成；界面不会在你点击“生成暂存套件”时修改任何U盘。虚拟 BIOS 永远不允许制作输出。

## 1. 直接运行

Windows 10 1809+ / Windows 11 x64，无需安装 .NET、Windows App SDK、Python、7-Zip 或 FWAtlas；发布包是自包含的，完整文件夹一起保留，不要只复制根目录的 exe。

```text
HWBootMaker.exe                          ← 原生 WinUI 3 图形程序
engine\HWBootMaker.exe                   ← 冻结的 CLI v1.0.0 分析/制作引擎
Assets\VirtualBIOS\VirtualDemo_H2O_A117.fd
VirtualBIOS\VirtualDemo_H2O_A117.fd      ← 同一个虚拟 BIOS 的独立附带副本
docs\screenshots\                        ← 本次真实界面截图
verification\                            ← 核心测试、发布版烟测、界面实测记录
```

双击根目录 `HWBootMaker.exe`。首次启动会自动把附带的虚拟 BIOS 复制为该应用的第一条源记录，调用冻结引擎分析约 **0.03 秒**，并在界面打开它的提取路径。无需真实U盘或真实 BIOS。

![虚拟BIOS提取路径](docs/screenshots/01-虚拟BIOS-提取路径.png)

## 2. 界面怎么用

### 2.1 源文件库：每次导入是一个独立记录

- **导入源文件**：打开 Windows 11 原生文件选择器，选择官方 BIOS 升级 `.exe`、`.zip`、`.fd`、`.bin`、`.rom`、`.cap`、`.wph` 或其它文件。文件只在本地读取/复制，不上传网络，也不执行厂商 EXE。
- **添加虚拟 BIOS 演示**：再添加一份独立的合成样本记录。
- 每个源有唯一记录 ID，如 `ra188128e943`；即使重复导入同一文件，也会有自己的快照、分析目录和暂存输出。左侧显示名称、大小、状态与 SHA 前缀。

每次导入都会先建立一个**只读来源引用**和一个**受管源快照**：

```text
<workspace>\sources\<recordId>\
  source\<原文件名>                       ← 独立源快照，后续分析/制作使用此副本
  analysis\<原文件SHA前12位>\
    report.json  REPORT.md                ← 结构化/可读分析报告
    extracted\...  pe_resources\...       ← 静态解包得到的真实文件
    firmware\fw001_modules.tsv            ← 模块名/类型/GUID/大小/SHA/FV偏移/文件偏移
    firmware\fw001_fvs.json               ← 固件卷/FFS结构树
    runtime_verified\...                  ← 仅精确匹配已验证配方时生成的配置与附带SREP
    runtime_drafts\...                    ← 未验证候选的配置草稿和警告
  PATHS.txt                               ← 本记录全部真实路径的可读清单
  kits\<时间>_<profile>_<GUID前缀>_<随机>\ ← 此源经界面制作的暂存套件
```

工作区默认在 `%LOCALAPPDATA%\HWBootMaker\WinUI3`，侧栏底部会显示实际路径并提供“打开工作区”。如果该位置被重定向或权限锁定，应用会退到程序旁的 `Workspace\` 便携目录。也可以用 `HWBootMaker.exe --workspace D:\SomeDir` 指定。

台账是 `library.json`，保存每个源的来源、快照、哈希、候选、路径和制作历史。重新打开应用会恢复记录，不会把已经分析好的记录再次当作首次运行。

### 2.2 提取路径：直接看到并打开每个实体文件

选中一个源后，“提取路径”页展示：

1. 原始来源（只读引用）与本记录独立源快照；
2. 本记录的受管目录；
3. 识别出的固件镜像（例如官方安装包里的 `extracted/root/UEFI_FW.bin`）及其实际解包路径；
4. `PATHS.txt` 台账、`report.json`、`REPORT.md`、模块清单、固件卷树；
5. 每个候选实际生成的配置或草稿路径；
6. 所有静态解包的其它实体文件（例如安装器资源）。

每条路径都是该记录目录下**实际存在**的文件/目录，而不是只显示一个示意字符串。“复制”复制完整 Windows 路径；“定位”在资源管理器中选中该文件。右上搜索框可按类别、名称或完整路径筛选。

官方1.15 EXE 导入后界面显示 **38 条去重路径**；筛选 `draft` 后只剩 **2 条**草稿路径。中间蓝色信息带会说明提取链，例如：

```text
原始升级包 → 解包固件 → H2OFormBrowserDxe → 候选配置
484 / 30   （484 个静态 PE/TE 模块，30 个固件卷）
```

### 2.3 候选与配置：区分已验证与启发式草稿

候选列表只列出引擎在 `H2OFormBrowserDxe` 类模块的 `.data` 段里找到的零可见性标志记录。选中候选后显示：

- GUID、状态标识、模块名/大小/家族、启动目标推测；
- 目标模块 SHA-256、模块内文件偏移与 RVA、表起始偏移、表记录数、模式出现次数；
- SREP 字节模式：绿色为查找的零标志 20 字节记录，黄色为把末尾标志置一的替换记录；
- **引擎实际写出到磁盘的配置文本**，以及它的路径、状态和 SHA-256。

状态含义不是界面自行推断，而是来自引擎报告：

| 状态 | 含义 | 可否直接暂存 |
|---|---|---|
| `verified_recipe` | 固件容器、模块哈希、GUID 均精确匹配已在 HKFG-XX 1.15 真机验证的配方 | 可；默认推荐 |
| `unverified_identical_module` | 模块字节相同，但固件容器不是直接验证过的版本 | 必须显式确认 |
| `unverified_candidate` | 只是 H2OFormBrowser 风格表中的零标志启发式发现 | 必须显式确认，带警告草稿 |

真实官方1.15 EXE 在界面中显示两个候选：

```text
C1E0B01A-607E-4B75-B8BB-0631ECFAACF2  unverified_candidate
C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC  verified_recipe
```

默认选中已验证的 `C6D4769E…`，配置预览来自实际的 `SREP_Config.cfg`：

```text
Op Loaded
H2OFormBrowserDxe
Op Patch
Pattern
9E76D4C6487F2A4D98E987ADCCF35CCC00000000
9E76D4C6487F2A4D98E987ADCCF35CCC01000000
Op End

Op LoadFromFV
SetupUtilityApp
Op Exec
```

配置 SHA-256：`830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA`。

![真实1.15已验证候选](docs/screenshots/03-真实1.15-已验证候选.png)

### 2.4 制作输出：只暂存到本记录，未有U盘写入按钮

在“制作输出”页：

1. 当前源、当前候选必须可构建；
2. 选 `SREP 直启解锁（推荐跨机型）` 或 `Full · v3.1 高分辨率工具链`；
3. 点击 **生成暂存套件**。界面调用冻结引擎重新静态分析，将套件生成到本记录的 `kits\...` 下并逐文件核对 manifest 中每个 SHA-256；
4. 成功后显示退出日志、文件数、套件路径，并写入本记录的“制作输出”历史。

已验证候选无需额外确认。未验证候选会先弹出风险对话框，必须输入 `UNDERSTAND` 才会在暂存目录生成带 `UNVERIFIED` 警告的草稿；取消不会写文件。即便确认，也不会由图形界面写入U盘。

本次实测在真实1.15源上选择 `Full` 并点击生成：**9 个文件全部回读匹配**，包括 4 个EFI、3 份相同配置、生成的 README、manifest。冻结引擎输出的核心文件哈希与以前真机验证套件一致：

```text
BOOTX64.EFI     D13728B53C3813E3CB3CA0763CAC3DBAB3753D6241C81DE07A5FEC85BD01D00B
SREP.EFI        53375D86BAAAB12E4D472F89E848D9958A2492B66019158E878392FE42F7DCD6
BIOSSTATE.EFI   306D5B811E55465114B63B4F1A9B0C333C575E7EA0BE05DDBC684FECF0EEED53
BIOSAUTO.EFI    ED1F4C40D18E09A318C47C4610D5468FA7B7F854AEC7941FBBD5825C2C337C69
SREP_Config.cfg 830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA
```

![真实1.15暂存成功](docs/screenshots/05-真实1.15-暂存成功.png)

### 2.5 分析报告

“分析报告”页显示引擎实际写出的 `REPORT.md`，可复制全文或在资源管理器定位报告文件；页面同时显示 FWAtlas 版本、时间、模式、耗时。

## 3. 附带的虚拟 BIOS 是什么

**它是一个合成的、可被同一套静态解析器读取的演示 UEFI 固件卷，不是真实厂商固件、不是可执行的 UEFI、不是可启动的虚拟机 BIOS，也不能刷写。**

独立文件：[VirtualBIOS/VirtualDemo_H2O_A117.fd](VirtualBIOS/VirtualDemo_H2O_A117.fd)

| 属性 | 值 |
|---|---|
| 大小 | 524,288 字节（512 KiB） |
| SHA-256 | `867D2787EA2C6297070B390508C21D41A5EF62838651CA4F09E0CF99E5B58BA4` |
| 结构 | 1 个带有效头校验的合成 UEFI Firmware Volume，4 个 FFS 文件 |
| 合成模块名 | `H2OFormBrowserDxe`、`SetupUtilityApp`、`H2ODemoCore`、`H2ODemoPolicy` |
| PE 内容 | 极小合成 PE32+ 容器，仅含数据和标记，无实际 BIOS 代码 |
| 合成 FormSet 表 | 8 条连续 `GUID + u32 可见性标志`；6 条标志1，2 条标志0 |
| 虚构零标志 GUID | `A1170001-2B3C-4D5E-8F60-111111111111`、`A1170002-2B3C-4D5E-8F60-222222222222` |
| 引擎结果 | 家族识别 `Insyde H2O` / strong；4 模块、1 FV、2 候选；两者都是 `unverified_candidate`、`verified=false` |
| 实际产物 | 每份候选生成 `SREP_Config.cfg.draft`（173 字节）和 `DRAFT_WARNING.txt`，位于该记录 `analysis\...\runtime_drafts\` |

它为什么不是“假界面数据”：冻结版 `HWBootMaker.exe analyze` 真正解析了该 `.fd`，生成真实的 `report.json`、`fw001_modules.tsv`、`fw001_fvs.json` 与两份草稿。因此可以用来观察：

```text
VirtualDemo_H2O_A117.fd（记录自己的源快照）
  → UEFI FV（fw001）
    → fw001_modules.tsv / fw001_fvs.json
      → H2OFormBrowserDxe 的 8 条记录表 @ .data+0x40
        → A1170001… / A1170002… 两个虚构零标志候选
          → 各自 runtime_drafts/H2OFormBrowserDxe_A117000x/SREP_Config.cfg.draft
```

界面与台账对该记录始终显示“内置虚拟 BIOS / 仅演示·禁止制作”和紫色警示；`StageAsync` 在核心层直接拒绝虚拟源，不只是把按钮置灰。它不会产生 `kits`，也不会被当作已验证配方。

![虚拟BIOS禁止制作](docs/screenshots/02-虚拟BIOS-禁止制作.png)

生成器源码及规则在 `source\VirtualBios\make_virtual_bios.py`。它只使用 Python 标准库，输出是确定性的；在 Windows 宿主上直接运行：

```powershell
python make_virtual_bios.py --out D:\Demo\VirtualDemo_H2O_A117.fd --manifest D:\Demo\manifest.json
```

真实解析结果、候选 SHA 和草稿的验证记录见 `verification\VIRTUAL_ANALYZE.txt` 与 `verification\CORE_SMOKE_OUTPUT.txt`。

## 4. 本次实际验证

详细记录在 `verification\VERIFICATION.md`。摘要：

| 验证 | 结果 |
|---|---|
| 便携 .NET SDK 8.0.419 构建 Debug/Release x64 WinUI 3 | 成功，0 编译错误 |
| 核心自包含烟测：虚拟样本、真实1.15、两源隔离、full暂存、重启恢复 | 全部通过 |
| 原生界面启动 | 2520×1584 最大化窗口，自绘标题栏、源列表、4 个页签均实际渲染 |
| 首次启动 | 自动生成虚拟记录与独立快照；冻结引擎约0.032秒完成；12 条去重路径；2 未验证草稿实际可读 |
| 界面点“导入源文件” | Windows 11 原生 PickerHost 文件选择器；选入官方1.15 EXE 后界面显示独立记录、3.44 秒、484模块、30卷、2候选中唯一已验证 |
| 路径台账与筛选 | 38 条去重真实路径；筛选 `draft` 后 2 条；原始 EXE 未被修改，哈希仍 `4B527E81843E9218…` |
| 候选详情 | 已验证候选默认选中；UI Automation 读取到实际配置文本和 `verified_recipe` 状态 |
| Full暂存 | 界面点击后生成9文件；独立 PowerShell 重算SHA，9/9 `MATCH`；配置 SHA `830458F9…58C0EA`；虚拟记录 `builds=0` |
| 发布版本身（Release自包含） | 无参数启动无错误日志；自动种子状态 `ready`；带 `--import` 自动导入真实1.15后5.7秒内变为 `ready`：2记录、484模块、C6已验证；正常关窗退出码0 |
| 发布版包完整性 | 构建时发现 `dotnet publish` 没复制应用 PRI，已补入 `HWBootMaker.pri`、XBF、图标；重建脚本自动处理，修复后发布版启动烟测通过 |

界面测试截图来自同一源代码的 Debug 构建；Release 发布版随后以真实进程和台账产物进行了独立烟测，没有使用界面自动化读取 Release 窗口（桌面工具对发布路径的访问审批超时）。

## 5. 从源码重建

开发环境：.NET SDK 8.0.419 + Microsoft.WindowsAppSDK 1.8.260921001 + Microsoft.Windows.SDK.BuildTools 10.0.28000.3231，x64。工程目录：

```text
winui\
  src\HWBootMaker.Core\      模型、进程调用、报告映射、逐源工作区
  src\HWBootMaker.Gui\       XAML、code-behind、Win32窗口/图标、原生Picker
  src\VirtualBios\           合成虚拟BIOS生成器
  tests\HWBootMaker.CoreSmoke\ 核心自动烟测（真实调用冻结引擎）
  build_release.ps1         自包含发布脚本
```

```powershell
# 工作区已有工程内便携SDK；在其它机器上只需安装/指定 .NET 8 SDK
.\build_release.ps1
# 输出 winui\publish\win-x64\ ，再按发布包结构组装 engine\、文档与验证目录
```

工程内便携 SDK 位于工作区 `HWBootMaker\.buildtools\`，不随发布包分发。运行核心烟测：

```powershell
$env:HWBM_ENGINE = 'D:\workspace\HWBootMaker\dist\HWBootMaker.exe'
& .\.buildtools\dotnet\dotnet.exe run --project .\tests\HWBootMaker.CoreSmoke\HWBootMaker.CoreSmoke.csproj -c Release -- <新测试目录> .\assets\VirtualBIOS\VirtualDemo_H2O_A117.fd D:\workspace\bios-mod\original\HookeG_BIOS_P02-02W-0S3_1.15.exe
```

## 6. 边界与后续

- 图形界面**不是刷固件工具**，不运行厂商升级EXE，不访问SPI/EC；静态分析本身只读。
- 只有精确匹配的 HKFG-XX 1.15 配方是 `verified_recipe`。其他机型/版本仍是未验证草稿，不能把能解析理解为可以通用解锁。
- 虚拟 BIOS 是合成的解析演示卷，**不是真机验证证据，也不是可启动的虚拟机器固件**；把它写入真实U盘没有意义，应用会拒绝制作。
- 界面暂存成功不等同于新硬件真机验证。已验证的是界面/台账/引擎生成出的组件与哈希；底层CLI的真实U盘成功证据仍见上层项目验证记录。
- 当前图形界面不提供删除记录、U盘写入或格式化按钮。源与套件保留在本地工作区，可按路径手工管理；U盘操作使用 `engine\HWBootMaker.exe` 并核对目标盘符。
