# HWBootMaker v1.0.0 — 华为/Insyde官方BIOS升级程序 → 自动提取表 → 生成SREP配置 → 制作启动U盘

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

## 3. U盘写入安全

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

## 4. 仍未完成/限制

- 工具自身的管理员`--format`端到端分支在本机因非管理员未执行；命令/保护/固定盘拒绝已测。E盘确实在授权备份后完成FAT32格式化（由上文的探测命令意外执行），随后工具正常写入空盘已验证。普通用户使用`--format`时请右键以管理员运行并确认盘符；或先用可靠工具格式化FAT32再选不格式化。
- 其他华为机型没有真机样本验证：能自动分析Insyde H2O固件并列出零标志候选，但不能保证每个机型自动识别正确的Advanced GUID；多候选/未验证必须显式确认。
- `full`采集器变量白名单、解码与自动重启只对当前HKFG平台真机验证；其他机型优先`srep`直启套件。
- 新格式压缩/高级混淆/非Insyde不保证提取成功；工具会报无候选/无法继续，而不是生成危险配置。
- FWAtlas和HWBootMaker均为本地工具；发布包内包含源码、许可、示例manifest、测试和验证日志，按“现状”提供，无担保。
