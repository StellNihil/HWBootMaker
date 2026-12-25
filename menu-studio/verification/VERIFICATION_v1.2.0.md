# BIOS Menu Studio v1.2.0 — 解锁日志分析与历史修改记录验证

## Release 身份

```text
BIOSMenuStudio.exe          292,864 bytes  CC223987373DB4C21C58402A0DE65EC5199828390984D3C9BAE30F543ABD93DB
BIOSMenuStudio.dll          314,368 bytes  3460B10C0038593A6007DD15F52A90C0837A001FC584D12CDBFB4B71A86EA560
BIOSMenuStudio.Core.dll     227,840 bytes  F7C96AB2F7AA14F74C9A11AAAD7CE4DEAE338D404C92AD54D87B8432C9A34564
BIOSMenuStudio.pri        1,380,456 bytes  9ED558A23AFB0EB72DEC9141F44758C39F44B6A5AE064BB877B0DEAB9ABDB6AB
engine\BIOSMenuCore.exe   9,928,496 bytes  617C5E5DAA45E77BB02B72C65BB5ABEFE94680AB0F78C2941AA038C22D1C080C
engine\HWBootMaker.exe    9,942,999 bytes  2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
VirtualDemo_BIOS_1.0        91,718 bytes   F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122
assets\BIOSState\field_map.json  63,778 bytes  24577AD91ED7D2043EBF05B665FB4193B0F1486B354E0098178E0DE717A442EF
```

GUI版本 `1.2.0.0` / `1.2.0-unlock-log-history`，x64 WinUI 3自包含Release。`build_release.ps1`成功，日志 `rebuild_v1.2.0.txt`。字段映射作为嵌入资源编入Core，不依赖原状态读取器目录或Python运行。

## 1. 真实日志归档解析

测试输入是原解锁/采集工具的真实历史归档 `bios-mod\state-reader\captures\`，共9个时间戳目录，从早期手工变量目录到 v3.1-auto 的 `BIOSSTATE.PAK` 和最终带 `HWBOOT_KIT.json` 的批次。只读原件，复制证据至被匹配的固件源受管目录。

Release真实工作区全新导入后 `diagnostics.txt`：

```text
source=HookeG_BIOS_P02-02W-0S3_1.15.exe virtual=False formsets=8
HISTORY_VIEW_OPEN source=HookeG_BIOS_P02-02W-0S3_1.15.exe version=1.15 events=9 snapshots=9 changes=27 unlock_batches=5 stateful_events_with_changes=3 key_cards=5 show_all_visible=True headline=记录到 27 项设置修改 · 5 个批次含内存解锁证据
CAPTURE 13-history-overview.png 2520x1584
HISTORY_SHOW_ALL toggled=true cards=9 content=仅看关键批次（5）
CAPTURE 14-history-all-batches.png 2520x1584
```

| 采集时间(本地) | SREP内存解锁 | 启动器/自动回采 | 状态来源 | 相对上一份快照的菜单字段修改 |
|---|---|---|---|---:|
| 2026-12-25 16:25 | 无日志 | 无日志 | 原始BIOSSTATE | 基线 |
| 17:19 | 无日志 | 无日志 | 原始BIOSSTATE | 22 |
| 17:48 | 无日志 | BioToolLauncher v1.2诊断 | 原始BIOSSTATE | 0 |
| 17:58 | 0.1.4c，Patched×1 @0x2D5DC | BioToolLauncher v1.2诊断 | 原始BIOSSTATE | 2 |
| 19:31 | 无SREP日志 | v2.1-auto，自动回采加载成功 | 原始BIOSSTATE | 3 |
| 19:54 | 0.1.4c | v2.3-auto，自动回采加载成功 | 原始BIOSSTATE | 0 |
| 21:08 | 0.1.4c | v3.0-auto，自动回采加载成功 | PAK CRC32通过，20条载荷 | 0 |
| 21:21 | 0.1.4c | v3.1-auto，自动回采加载成功 | PAK CRC32通过，20条载荷 | 0 |
| 21:36 | 0.1.4c | v3.1-auto，自动回采加载成功 | PAK CRC32通过，20条载荷；HWBOOT_KIT输入哈希精确匹配 | 0 |

合计5个含内存解锁证据的批次、9份快照、3个相对前次有变化的批次、27项已保存NVRAM菜单字段变化。早期原始目录没有PAK CRC是文件格式所限，界面明确显示“原始变量已读取（目录格式无 PAK CRC）”，不会伪称已校验。

SREP日志明确记录为“内存补丁已应用 · 仅当次启动有效”；启动器日志记录BootNext武装/pending marker/只读采集器加载；`HWBOOT_KIT.json`被解析为HWBootMaker版本、Profile、候选GUID及输入哈希。自动匹配优先用输入SHA-256，其次用READER的 `firmware_revision=0x00010015 → BIOS 1.15`；无版本/哈希时才归入当前选中真实源并写入匹配依据。

## 2. 解码与差异核对

真实样本的 `BIOSSTATE.PAK` 是格式v1、20条载荷；整体CRC32及逐条CRC32校验通过，解出18个可用变量、22个MANIFEST条目。

按1.15真实菜单目录的VarStore/GUID、字节偏移、位宽、选项解码，再以嵌入的既有72项性能字段映射增强标签/单位/解释：

```text
vars=18/22 fields=4117 fieldmap=72
OFFICIAL_COMPARE compared=72 missing=0 raw_mismatch=0 label_mismatch=0 display_mismatch=0
```

“compared=72”是把原始变量字节独立解码后的值与既有 `bios_state.json` 的全部72个字段比较：原始数值、标签、解码文本均0差异。其它4,045项只来自真实菜单目录中明确的数值/单选项定义，采用保守的8/16/32/64位解码，不对文本/列表等类型猜测。

核心测试工具输出保留在 `analyzer_final_normal.txt`：

```text
IMPORT added=9 skipped=0 total_events=9 total_changes=27 targets=1 warnings=0 elapsed_ms=1506
事件变更数按时间：0,22,0,2,3,0,0,0,0 = 27
REIMPORT added=0 skipped=9 total_events=9 total_changes=27
EXPECTED ConfigTDP Level1 Power Limit 1 old=60000 new=55000 present=True
FIELD_MAP hits_expected_72=True
```

27项是全部已捕获NVRAM变量中实际发生变化的菜单字段；旧状态读取器只报告其72项性能白名单内的变化，所以其旧差异数量更少。界面措辞是“已保存设置发生变化”，不把每个NVRAM差异都武断归因于SREP直接写入；SREP只记为运行时内存补丁。原始变量变化数按批次为4、0、2、1等，同一变量内多个字段可以变化；没有出现“原始变量字节变了但没有任何映射字段”的未解释批次，也没有报告原始字节未变的字段。

真实验证值示例（字段映射和菜单定位）：

```text
ConfigTDP Level1 Power Limit 1  CpuSetup+0x65  Question 0x17d
  17:19 相对16:25：55625（55.625 W）→ 60000（60.000 W）
  19:31 相对17:58：60000（60.000 W）→ 55000（55.000 W）
Configurable TDP Boot Mode CpuSetup+0x44：Nominal → Level1
ConfigTDP Level1 Turbo Activation Ratio CpuSetup+0x6e：0 → 26（19:31）
ConfigTDP Level2 Turbo Activation Ratio CpuSetup+0x78：0 → 33（19:31）
```

## 3. 修改记录界面与定位

- **修改记录**按钮只为已解析真实源显示；打开后显示总批次、快照、变化数，默认显示关键批次（基线、有变化的批次、无快照的纯日志、最新批次）；切换“显示全部”后9张事件卡全部出现。
- 每张事件卡显示采集时间、原目录、SREP/启动器/工具证据、状态来源与计数、相对时间、具体字段前后值与对应菜单路径。可展开查看全部变化或只查看关键批次，证据副本可由“打开日志证据”打开。
- “定位”会关闭修改记录，载入真实菜单并选中对应问题项；检查器以琥珀色显示“历史采集值 · 对应采集时间 BIOSSTATE快照”，同时说明固件IFR默认声明，避免将默认值误认为实际保存值。

Release真实1.15诊断：

```text
HISTORY_LOCATE_FROM_LOG located=True label=ConfigTDP Level1 Power Limit 1 change=60000（60.000 W）->55000（55.000 W） history_visible=False formset=Advanced hidden_formset=True form=  Config TDP Configurations selected_item=Power Limit 1 question=0x17d var_offset=0x65 inspector_visible=True inspector_caption=历史采集值 · 2026-12-25 19:31 BIOSSTATE 快照 inspector_value=55000（55.000 W） status=已定位修改项：ConfigTDP Level1 Power Limit 1 · 60000（60.000 W） → 55000（55.000 W）
CAPTURE 15-history-located-menu.png 2520x1584
```

截图 `13-history-overview.png` 可见27项修改、5个解锁批次、最新批次的PAK CRC、SREP、自动回采和工具匹配信息，以及19:31卡片的真实前后值与“定位”按钮。`15-history-located-menu.png` 可见定位到真实隐藏页后选中Power Limit 1，右侧显示历史采集值55000及对应快照时间，底栏状态显示字段和变化。`14-history-all-batches.png` 为显示全部批次后的界面。

## 4. 历史持久化、去重与乱序补录

Release在同一全新工作区关闭后重启，再次传入同一归档。重启后的诊断仍为9批、9份快照、27项变化；受管历史文件中的事件仍为9个、证据目录仍为9个、解码快照9份，没有重复追加。139个证据文件逐一重新计算SHA-256并与事件中记录及当前原文件夹核对，**139/139匹配、0缺失**。原始归档目录不被写入，原始固件仍在。

乱序补录由 `analyzer_final_backfill.txt` 验证：

```text
先导入19:31：1批，作为当时基线，变更0
再补入更早17:19：自动重排为17:19(基线) → 19:31；19:31相对17:19直接差异5项
最后导入整归档：新增7批、跳过已有2批；最终9批、27项
最终按时间变更数：16:25:0, 17:19:22, 17:48:0, 17:58:2, 19:31:3, 19:54:0, 21:08:0, 21:21:0, 21:36:0
BACKFILL_RECOMPUTE_OK=True
```

这说明导入顺序不影响最终时间线：补入中间/更早批次会重新计算基线和相邻差异，不会把已有快照当作永不改变的基线。

## 5. Release回归

- 全新真实1.15工作区：退出码0，无 `bms-gui-errors.log`。8 FormSet（6可见/2隐藏）、4460问题、8283选项均保留；隐藏菜单同排、右下通知、引导智能定位及脉冲清除日志保持通过。
- 界面实际生成Full与SREP：Full 9文件（4EFI+3配置+清单+README）、SREP 6文件（1EFI+3配置+清单+README），独立SHA-256重算9/9、6/6匹配。第二次重启后生成回归仍成功。
- 全新虚拟源：首启引导、模拟Performance持久化、删除受管虚拟记录及原始资源仍在、右下通知坐标 `bottom_right=True`、6/6页签同一行、引导高亮后清零，全部通过，退出码0，无错误日志。
- 最终Release截图16张：`docs/screenshots/00`–`15`。历史界面样张为13、14、15；完整诊断与状态见 `release_v120_real_diagnostics.txt`、`release_v120_real_ledger.json`、`release_v120_restart_diagnostics.txt`、`release_v120_virtual_diagnostics.txt`、`release_v120_virtual_ledger.json`、`release_v120_harness_normal.txt`、`release_v120_harness_backfill.txt`。
