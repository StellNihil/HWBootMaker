<div align="center">

# HWBootMaker · BIOS Menu Studio

**把固件里的 BIOS 设置菜单，变成看得懂、搜得到、可追溯的界面。**

面向华为 / Insyde H2O 固件的本地工具箱：静态解析官方 BIOS 升级包 → 还原 HII/IFR 菜单 → 对照解锁与状态采集记录 → 生成可启动的 EFI / SREP 配置 → 制作工具 U 盘。

**免费分享，禁止商用，请遵循 GPL 协议，共建开放的社区环境。**

[![最新版本](https://img.shields.io/badge/release-V1.0__DS-2f81f7?style=flat-square)](https://github.com/StellNihil/HWBootMaker/releases/tag/V1.0_DS)
![平台](https://img.shields.io/badge/platform-Windows%2011%20x64-0078d4?style=flat-square)
[![许可](https://img.shields.io/badge/license-GPL--3.0--or--later-blue?style=flat-square)](menu-studio/COPYING)

[下载最新版](https://github.com/StellNihil/HWBootMaker/releases/tag/V1.0_DS) · [核心功能](#核心功能) · [快速开始](#下载与快速开始) · [安全边界](#安全边界) · [仓库结构](#仓库结构)

</div>

![BIOS Menu Studio 浏览真实 BIOS 1.15 的还原菜单](menu-studio/docs/screenshots/05-real-main.png)

> **当前主线：BIOS Menu Studio V1.0_DS**（内部版本 `1.13.0`）
> 原生 WinUI 3 桌面应用，以单个 `BIOSMenuStudio.exe` 分发，仅支持 Windows 11 x64。仓库同时保留其底层生成引擎 **HWBootMaker v1.0.0** 与早期 WinUI 3 版本的源码和文档。

> **解析验证补充声明**：在原有真机验证记录之外，本工具的文件浏览器现已确认在 **2023–2026 年的 Insyde BIOS、华为 / 联想双 CPU 平台**固件上通过**解析验证**。该新增范围仅限**文件层面的固件解析与菜单浏览**，**不包含真机实测**；原有 HKFG-XX 真机实测记录保持原样。

> [!WARNING]
> 本项目涉及 BIOS 底层设置与未签名的运行时补丁。它**不会刷写固件**，但错误使用仍可能导致电脑无法启动。使用前请务必阅读[安全边界](#安全边界)与[完整说明](menu-studio/README_V1.0_DS_中文.md)。

## 核心功能

- **固件菜单浏览器**：导入官方 BIOS 升级 EXE、ZIP 或原始固件，静态解包后还原 HII/IFR 的页签、子菜单、设置项与选项。支持逐级导航、右键查看设置详情和搜索全部页面；固件里隐藏的 FormSet 会以琥珀色「隐藏」徽标标出。读取的是固件静态结构与已导入的快照，不是实时硬件读数。
- **解锁日志与修改记录**：导入原工具留下的 `SREP.log`、`TOOLDIAG.TXT` / `TOOLAUTO.TXT`、带 CRC 校验的 `BIOSSTATE.PAK`、`BIOSSTATE` 原始变量目录与 `HWBOOT_KIT.json`，把内存补丁证据、采集批次和已保存变量差异对应回真实菜单项。支持「**与 BIOS 默认值对比**」和「**与上一次采集对比**」两种模式，差异可一键定位回 BIOS 页面；原始日志与快照以只读证据形式保存。
- **可移动工具 U 盘自动识别**：启动、窗口重新激活或固件分析完成后，只读扫描 Windows 报告的可移动盘。发现工具日志时自动尝试导入并匹配固件版本；自动流程**不会**自动写入、格式化或提权绕过确认。
- **生成 EFI 与 SREP 配置**：按验证等级选择候选。已验证配方可直接生成；未验证候选必须明确确认，且只会生成带强警告的草稿，不会冒充已验证。每次输出都逐文件回读 SHA-256，并保留独立历史记录。
- **一键制作工具 U 盘**：在应用内选择目标可移动盘，已有 FAT32 盘只替换工具管理的已知文件；需要清空时才会请求格式化为 FAT32，并要求输入盘符二次确认。写入、回读校验成功后提示按 F12 进入 Boot Manager，默认「稍后重启」，不会擅自重启。
- **虚拟 BIOS 演示**：内置合成的可交互样本，可以安全体验浏览、搜索与模拟修改，无需真实固件；虚拟源不能生成真实套件。
- **本地、便携、可审计**：单文件 EXE，数据只保存在它旁边的 `BIOSMenuStudio_Data` 文件夹；不写 `Program Files`，不写 `LocalAppData`。输出、候选、配置与日志证据都有哈希或清单可追溯。

### 两种生成模式

| 模式 | 输出内容（已验证的真实 1.15 配方） | 说明 |
|---|---|---|
| **Full · v3.1** | 4 个 EFI、3 份相同的 SREP 配置、README 与清单，共 9 个文件 | 带高分辨率 v3.1 启动器、`SREP.EFI`、`BIOSSTATE.EFI` 与 `BIOSAUTO.EFI` 采集器；变量解码与自动回采仅在 HKFG 平台真机验证 |
| **SREP · 直启** | SREP 作为 `BOOTX64.EFI`、3 份配置、README 与清单，共 6 个文件 | 更简洁的直启套件，其他华为机型建议先从这个模式开始验证 |

## 下载与快速开始

最新成品在 [Releases · V1.0_DS](https://github.com/StellNihil/HWBootMaker/releases/tag/V1.0_DS)：

| 项目 | 当前发布值 |
|---|---|
| 发布附件 | [BIOSMenuStudio.exe](https://github.com/StellNihil/HWBootMaker/releases/download/V1.0_DS/BIOSMenuStudio.exe) |
| 版本 | `V1.0_DS`（内部版本 `1.13.0`） |
| 大小 | 113,709,056 字节（约 108.4 MB） |
| SHA-256 | `A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19` |
| 系统要求 | Windows 11 x64（内部版本 ≥ 22000）；Windows 10 不受支持 |

1. 下载 `BIOSMenuStudio.exe`，放到你自己可写、可备份的普通文件夹（例如 `D:\Tools\BIOSMenuStudio\`），不要放进 `Program Files`。
2. 双击运行。Windows 11 会请求一次管理员权限（UAC），制作工具 U 盘需要该权限；不需要另外安装 .NET 或 Windows App Runtime。
3. 首次启动会在 EXE 旁边创建 `BIOSMenuStudio_Data\`：
   - `Runtime\v1.13.0\`：已校验、可重建的运行时缓存（首次约 234 MiB）；
   - `Workspace\`：固件快照、解析菜单、生成输出、导入的日志证据和修改历史。
4. 开始页可以选「**导入 BIOS 并开始**」，也可以先选「**先浏览虚拟 BIOS 演示**」熟悉界面。导入真实固件后，在顶部打开「修改记录」导入日志，或打开「生成 / 制作 U 盘」。

> 移动 EXE 到新位置等于启用全新的数据目录。备份或迁移时，请把 EXE 和旁边的 `BIOSMenuStudio_Data` 一起保留。

## 界面截图

| 解锁日志与修改记录 | BIOS 默认值 vs 当前采集值 |
|---|---|
| ![解锁日志与修改记录](menu-studio/docs/screenshots/13-history-overview.png) | ![默认值 vs 当前采集值](menu-studio/docs/screenshots/19-default-vs-current.png) |
| **虚拟 BIOS 演示** | **与上一次采集对比** |
| ![虚拟 BIOS 演示](menu-studio/docs/screenshots/01-virtual-main.png) | ![与上一次采集对比](menu-studio/docs/screenshots/21-previous-vs-current.png) |

## 实测与验证

以下结果来自开发者的**单个真机样本**：MateBook 14s 2023（HKFG-16）/ Insyde BIOS 1.15 / 官方 `HookeG_BIOS_P02-02W-0S3_1.15.exe`。它们说明当前的验证程度，不代表其他机型、其他固件版本也会得到相同结果。

| 项目 | 实测结果（仅该样本） |
|---|---|
| 真实固件菜单还原 | 8 个 Setup FormSet（6 个可见、2 个隐藏）、210 个 Form、4,460 个问题项、8,283 个选项 |
| 状态快照解码 | 从 18 个可用变量映射出 4,117 个菜单字段 |
| BIOS 默认值 vs 当前快照 | 3,803 项有显式默认值：3,609 项一致、194 项不同；另有 314 项未声明显式默认值，不纳入比较 |
| 生成套件 | Full 9 个文件、SREP 直启 6 个文件，逐文件 SHA-256 校验通过 |
| 真机自动回采 | 在宿主机完成过「新 U 盘 → 重启 → v3.1-auto → SREP → 手动修改并保存 → 自动回采 CRC 通过的 `BIOSSTATE.PAK` → 冷重启回 Windows」的人工实测 |

完整的界面回归、真机证据和声明边界见 [V1.0_DS 验证记录](menu-studio/verification/VERIFICATION_V1.0_DS.md)。

## 安全边界

- **不刷写固件**：输入的厂商升级 EXE 只作为数据静态解包，不执行；不调用刷写器，不写 BIOS/SPI/EC/NVRAM，也不自动重启。生成的套件使用第三方未签名 **SREP** 在启动时做运行时内存补丁，需要关闭 Secure Boot；在固件界面保存的设置会由固件正常写入 NVRAM，错误的高级设置仍可能导致无法启动。
- **验证仅限单一平台**：只有官方 BIOS 1.15 的 HKFG-XX 已验证配方经过完整端到端验证。其他固件可以解析并列出候选，但未验证的只能作为带警告的草稿；`full` 模式的变量白名单、字段解码与无人值守自动回采只验证到本机所在平台，其他机型会降级为半自动采集，需要手动确认。**不要假设换一台电脑也会得到相同结果。**
- **U 盘操作有破坏性**：应用只允许向 Windows 报告的可移动盘写入，系统盘与固定盘一律拒绝。格式化会永久清空整块 U 盘，必须先备份并核对盘符；替换模式只处理工具已知的受管文件，不会替你备份其他文件。工具不会自动写入或格式化。
- **「当前值」是历史快照**：默认值来自固件 IFR 声明，当前值来自你导入的最新 `BIOSSTATE` 快照，不是实时硬件读数。修改历史反映采集到的 NVRAM 已保存变量差异，不能证明某项变化一定由 SREP 直接造成，也不推断整机性能、功耗或稳定性。
- **未签名组件与无担保**：EXE 与内置 EFI 组件未做商业代码签名，Windows SmartScreen 可能给出提示，请以文件大小和 SHA-256 核对。项目按「现状」提供，不附带任何明示或暗示的担保；请只在你拥有或获授权的设备上操作，并自行承担因错误设置或固件不匹配带来的风险。

## 仓库结构

```text
HWBootMaker/
├─ menu-studio/                  # 当前主线：BIOS Menu Studio V1.0_DS
│  ├─ src/                       # C# / WinUI 3：Core、Gui、Launcher
│  ├─ backend/                   # Python 后端：固件分析与菜单解析
│  ├─ assets/                    # 内置虚拟 BIOS 与字段映射
│  ├─ docs/screenshots/          # 界面截图
│  ├─ verification/              # 各版本的验证记录（Markdown / TXT / JSON）
│  ├─ artwork/ licenses/         # 画像与第三方许可
│  ├─ README_V1.0_DS_中文.md     # 当前版完整说明
│  ├─ COPYING / LICENSE          # GPLv3 全文与项目许可声明
│  └─ build_release.ps1          # 发布构建入口
├─ src/hwbootmaker/              # HWBootMaker v1.0.0 引擎（Python CLI）
├─ packaging/                    # 引擎打包资源：SREP、v3.1、7-Zip
├─ winui/                        # 较早的 HWBootMaker WinUI 3 v1.1.0 源码与文档
├─ README_中文.md                # HWBootMaker v1.0.0 引擎详细说明
├─ THIRD_PARTY_NOTICES.md        # 根项目的第三方说明
└─ README.md                     # 本文件
```

为了让仓库保持轻量，这里只追踪**源码、文档、许可和必要的小体积构建资源**。`bin/`、`obj/`、`publish/` 等编译产物，历史 `release/`、`.buildtools/` 工具链缓存、测试用的真实固件镜像与采集工作区，以及体积较大的验证截图都通过 `.gitignore` 留在本机。发布页当前提供的成品是 `BIOSMenuStudio.exe`；`HWBootMaker.exe` v1.0.0 的源码与打包资源在仓库内，作为 Menu Studio 的冻结生成引擎。

**公开版本脱敏说明**：公开仓库已将构建脚本、测试辅助代码和历史验证日志里的本机用户目录与工作区路径替换为占位符或可配置的环境变量；少数原本展示本机路径的截图已替换为「已移除」占位图。源码、界面和数据结论不受影响。

**想参与开发？** 现有构建脚本 `menu-studio/build_release.ps1` 与 `build_singlefile.ps1` 面向开发者的本机工作区，依赖 Windows x64、.NET 8 SDK、Python 3.12 / PyInstaller，以及同级的 FWAtlas 源码与依赖缓存；干净 clone 不是可以直接独立重编译的包。只使用成品请直接下载 Releases。

## 文档导航

| 想了解 | 请看 |
|---|---|
| 当前版全部功能、操作步骤与边界 | [BIOS Menu Studio V1.0_DS 完整中文说明](menu-studio/README_V1.0_DS_中文.md) |
| V1.0_DS 的界面回归与真机验证证据 | [VERIFICATION_V1.0_DS.md](menu-studio/verification/VERIFICATION_V1.0_DS.md) |
| HWBootMaker v1.0.0 CLI 的用法、候选分级与 U 盘安全 | [HWBootMaker 引擎说明](README_中文.md) |
| 早期 WinUI 3 版（HWBootMaker v1.1.0） | [winui/README_中文.md](winui/README_中文.md) |
| 第三方组件清单与逐项许可 | [menu-studio/THIRD_PARTY_NOTICES.md](menu-studio/THIRD_PARTY_NOTICES.md)、[licenses/](menu-studio/licenses/) |
| 头像与立绘的来源、版权和展示范围 | [menu-studio/ARTWORK_NOTICES.md](menu-studio/ARTWORK_NOTICES.md) |
| 根项目的第三方说明 | [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) |

## 许可与致谢

`menu-studio` 的原创源代码自 v1.10.0 起采用 **GNU GPL v3 或更新版本（GPL-3.0-or-later）**，GNU 官方未修改全文见 [COPYING](menu-studio/COPYING)，版权、发起人与免费使用声明见 [LICENSE](menu-studio/LICENSE)。此前按 MIT 发布的旧版本所授权利不追溯撤销。

> **许可边界说明**：“免费分享、禁止商用”是项目发起人的社区倡议，不构成对 GPL-3.0-or-later 的修改或额外限制。GPL 本身允许商业使用，但必须遵守其相应条款；已按 GPL 发布的版本不能撤回其授权。第三方组件与画像仍按各自的许可处理。

画像与第三方组件不因源码采用 GPL 而改按 GPL 授权：两枚圆形头像由**可灵（Kling）**为 DeepSeek 制作；全身立绘《大肥鱼原装》高清微调版的版权归 **BiliBili@ZipZipPipe**，详见 [画像声明](menu-studio/ARTWORK_NOTICES.md)。7-Zip、IFRExtractor、SREP 等第三方组件遵循各自的许可，完整清单与文本见 [menu-studio/THIRD_PARTY_NOTICES.md](menu-studio/THIRD_PARTY_NOTICES.md) 与 [licenses/](menu-studio/licenses/)。

**设计与实现**：DeepSeek（人工智能编程助手） · **项目发起人**：StellNihil · **测试设备**：MateBook 14s 2023（HKFG-16）

<div align="center">

[![powered by dsh](https://img.shields.io/badge/powered_by-dsh-4D6BFE?style=flat-square&logo=deepseek&logoColor=white)](https://github.com/deepseek-ai/deepseek-harness)

<sub>在「关于本工具」里，也许还藏着一点小惊喜。</sub>

</div>
