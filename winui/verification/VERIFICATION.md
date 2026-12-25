# HWBootMaker 源件工作台 v1.1.0 验证记录

日期：2026-12-25（Asia/Shanghai）。应用自包含 Windows x64，原生 WinUI 3 / Windows App SDK 1.8；底层冻结 CLI v1.0.0 哈希未变。

## 1. 构建产物身份

```text
GUI apphost   HWBootMaker.exe       292,864 bytes
  SHA-256 8A0E62FF11B3FF4190777F768352BA81BE63A861E6E869DF8F193CE7343B95DA
GUI assembly  HWBootMaker.dll       240,128 bytes
  SHA-256 46D21ABB06EEC251FCF17D6F135C818041510648B5305565807A7C9808AD1B12
Core library  HWBootMaker.Core.dll   69,632 bytes
  SHA-256 3E150292C42E993629E16114C9709FEC0DF51503610B9520F13F60E4359227D7
XAML resource HWBootMaker.pri     1,376,888 bytes
  SHA-256 8F6F9EF45FC66A1D291FD8664736BA3C70BDD54593DF6F6ADBE694C3328EF76A
Frozen CLI    engine\HWBootMaker.exe 9,942,999 bytes
  SHA-256 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
Virtual BIOS  VirtualDemo_H2O_A117.fd 524,288 bytes
  SHA-256 867D2787EA2C6297070B390508C21D41A5EF62838651CA4F09E0CF99E5B58BA4
```

Debug/Release x64 由 .NET SDK 8.0.419 便携工具链+KSP包构建。最终发布为自包含文件夹。

## 2. 虚拟 BIOS 由真实冻结引擎解析

生成器只使用标准库，合成 FV/FFS/PE 容器。运行：

```powershell
HWBootMaker.exe analyze VirtualDemo_H2O_A117.fd --json --work-dir ...
```

结果：退出码0，`family=Insyde H2O`、`confidence=strong`、`score=50`、`pe_modules=4`、`all_firmware_volumes=1`、无错误。launch target=`SetupUtilityApp`，`H2OFormBrowserDxe` 大小1024字节，表在 `.data`，文件偏移576，8条记录，两个零标志候选：

| GUID | 状态 | verified | 草稿SHA-256 |
|---|---|---:|---|
| `A1170001-2B3C-4D5E-8F60-111111111111` | `unverified_candidate` | false | `39C8B7D1826F1C652E96C57BB5AD0BA173154A474E5150BAD225072FEE61AF67` |
| `A1170002-2B3C-4D5E-8F60-222222222222` | `unverified_candidate` | false | `C6A18387E4C72DCDD9A0B999B7CAE126066E6CF27D463A9EF1C136A02118F582` |

每个候选生成173字节 `.cfg.draft` + `DRAFT_WARNING.txt`；不存在任何 `verified` 输出目录。原始引擎输出保存在 `VIRTUAL_ANALYZE.txt`。

## 3. Core 自动烟测（真实调用冻结引擎）

`HWBootMaker.CoreSmoke` Release 运行结果见 `CORE_SMOKE_OUTPUT.txt`，全部通过：

- 首次初始化自动添加一个虚拟记录，状态 pending→ready；独立快照存在；SHA-256与合成样本一致。
- 虚拟样本识别为Insyde H2O strong、4模块、1卷、2候选；两个候选都未验证且配置草稿/文本真实可读；PATHS.txt与Artifacts生成。
- 明确调用 Core 暂存虚拟候选抛出 `EngineException`，测试目录中无虚拟套件。
- 通过真实导入路径导入官方1.15 EXE：独立记录/快照/分析目录；SHA与原EXE一致；分析3秒级；484模块、2候选，唯一已验证GUID C6D…、配置SHA `830458F9…58C0EA`。
- 真实源解出 `extracted/root/UEFI_FW.bin`（21,986,496字节）并实际存在；原EXE没有被修改。
- 用 Core 对该真实源执行 Full 暂存：9文件，所有文件实际存在、清单回读匹配，配置哈希与配方一致。
- 重新打开同一工作区：记录数不增加、不重新种子演示、两记录仍ready、真实候选和路径仍在、library.json含两记录。

## 4. 原生 WinUI 3 界面实测

通过桌面自动化的窗口截图与 UI Automation 观察，应用窗口实际为最大化 2520×1584。Debug构建与发布Release同源代码；界面实测使用Debug构建（发布路径的桌面访问审批超时，Release另做进程/文件烟测，见第5节）。

1. **首屏/虚拟样本**：自动生成1个虚拟记录，名称 `VirtualDemo_H2O_A117.fd`，512.0 KiB，状态“仅演示·禁止制作”，显示紫色警示。四张指标卡实际值：Insyde H2O、4/1、H2OFormBrowserDxe、SetupUtilityApp；候选2、已验证0。路径页显示12条去重可定位路径；候选页两个虚构GUID均标“未验证候选”，详情有真实配置文本；制作输出页只有演示说明、草稿路径及“禁止制作”，没有可用StageButton。
2. **原生导入**：点击Import后 `PickerHost.exe` 出现Windows“打开”对话框；填入真实官方EXE路径并确认。应用在约3.5秒内返回，新记录与虚拟记录并列。UI显示：原始来源路径、独立记录ID、状态“已验证配方”、源大小5.71MiB、SHA `4B527E81843E9218…E35D`、分析耗时3.44秒、模块/固件卷484/30、38条去重路径。
3. **逐源对应**：台账中虚拟记录 `r0039dcc1839` 与真实记录 `ra188128e943` 的 recordDirectory/analysisWorkDir互不相同。真实记录快照位于自己的 `sources\ra188128e943\source\HookeG_BIOS_P02-02W-0S3_1.15.exe`；分析固件位于自己的 `analysis\4b527e81843e\extracted\root\UEFI_FW.bin`。原官方EXE仍存在且SHA不变。
4. **路径搜索**：对真实源在筛选框输入 `draft`，PathCountText实际更新为“显示 2 / 38 条路径（筛选：draft）”，列表保留 `runtime_drafts/H2OFormBrowserDxe_C1E0B01A/…cfg.draft`及其警告等条目。清空筛选恢复38条。
5. **候选详情**：真实源默认选中C6已验证候选，绿色提示“已验证配方·仅对精确匹配的固件/模块/GUID”。候选表显示200,320字节模块、模块SHA `48225AF6…035436`、GUID、启动目标SetupUtilityApp、`.data 0x2d5dc`、表偏移185760。UI Automation读取到ConfigPreviewBox实际值 `Op Loaded / H2OFormBrowserDxe / Op Patch / Pattern / 9E76…00000000 / 9E76…01000000 / Op End / Op LoadFromFV / SetupUtilityApp / Op Exec`（以磁盘配置文本为准）， disposition为“已验证实际生成配置”。
6. **界面暂存**：在真实源制作输出页选 `Full · v3.1 高分辨率工具链` 并触发StageButton。应用重新调用冻结CLI，界面出现“暂存套件已生成并逐文件回读 · Full · v3.1 工具链 · 9个文件 · 已验证配方套件”，引擎日志实际显示于StageLogBox，构建历史计数1。输出在真实记录自己的 `kits\20261225-221408_full_C6D4769E_4fef\`。
7. **独立磁盘核对**：PowerShell重新计算暂存目录9个文件，9/9 MATCH（见第1节四个EFI与配置哈希），配置及manifest均 verified_recipe C6…；虚拟记录builds=0。
8. **重启恢复**：关闭并重新启动应用，直接恢复已有虚拟记录为ready（分析时间未变），未重复生成演示记录；后续导入仍是独立记录。

截图：`../docs/screenshots/` 共6张；发布根目录也平铺便于查看。含虚拟样本路径页/禁止制作页、真实候选、路径筛选、暂存成功与日志页。

## 5. Release自包含发布版烟测

发布二进制在 release 根目录 `HWBootMaker.exe`，并带 `engine\HWBootMaker.exe`、Assets及独立VirtualBIOS。

首次直接启动时发现 `dotnet publish -o` 没复制应用 `HWBootMaker.pri`（Release bin中有）。缺少时进程以 `0xC000027B` 退出。已从同次Release构建产物补入 `HWBootMaker.pri`、`App.xbf`、`MainWindow.xbf`、`Assets\app.ico`，并写入 `build_release.ps1` 防复现；之后：

```text
无参数启动发布版：process alive=True, responding=True,
title=HWBootMaker 源件工作台, hwnd非零。
自动首次种子：library.json schema=1, seeded=True, records=1,
virtual status=ready, SHA867D…8BA4, modules=4, fvs=1, candidates=2,
both unverified, drafts exist=True, elapsed=0.032s。
无错误日志。
```

再以发布版原生参数 `--import D:\...\HookeG_BIOS_P02-02W-0S3_1.15.exe` 启动：

```text
等待5.7秒时进程alive/responding，records_ready=True。
ledger schema=1 seeded=True records=2。
ra949222523e | imported | ready | 5,988,408 bytes | candidates=2
r26212247a86 | virtual  | ready |   524,288 bytes | candidates=2
真实SHA 4B527E81843E921803D42D8921F48022264D7130703FFB592E2DDD871E90E35D
family Insyde H2O; 484 modules; 30 firmware volumes; elapsed=3.406s;
containers=24; artifacts=11; extracted UEFI_FW exists=True;
candidates: C1 unverified_candidate; C6 verified_recipe;
PATHS.txt exists=True; record dirs independent; snapshot inside own record dir=True。
CloseMainWindow graceful exit code 0; stdout/stderr empty; no error log。
```

这证明发布二进制自包含运行时、UI窗口消息循环、内置引擎定位、原生导入参数、独立台账、路径生成在Release中实际工作。测试工作区已从发布目录移除，首次由用户启动时会重新建立干净记录；其台账和真实路径快照另存于 `RELEASE_SMOKE_ledger.json` 与 `RELEASE_SMOKE_PATHS.txt`（其中绝对路径指向已移除的测试目录，仅作证据）。

## 6. 边界

没有把虚拟BIOS作为真机或真实固件证据；没有新增刷写或U盘写入行为；没有在本次GUI实测中格式化/写入E盘。已验证配方范围仍是精确HKFG-XX 1.15；其它源只能作为未验证草稿并由用户明确确认。
