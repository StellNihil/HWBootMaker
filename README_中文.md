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
