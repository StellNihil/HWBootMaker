# BIOS Menu Studio v1.1.0 — Release 验证

## 构建身份

```text
BIOSMenuStudio.exe       292,864 bytes  9A7C1F9BC29895C914B1B886C8A28ADDD28ACDB8EDCFA087FCA2B96ADCA5001D
BIOSMenuStudio.dll       276,992 bytes  D37EFA52D59372AFCB4DAB1373A50F06E368DC16E1F96C3336B992C015180CEE
BIOSMenuStudio.Core.dll   88,576 bytes  379086624BD331C57EA91C31C359ED2FCCDE296300AEF49096B9EF4A6DC0956E
BIOSMenuStudio.pri      1,377,664 bytes 5C3C6EA80EAB0805D6E00D97603E39AAC8F4C8C85F92615E572EB31F327429BA
engine\BIOSMenuCore.exe  9,930,047 bytes 13E52D717EBFAC502775C63DCE94EA343B2010D9ECF015D605086A350909DA04
engine\HWBootMaker.exe  9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
VirtualDemo_BIOS_1.0     91,718 bytes    F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122
```

构建脚本 `build_release.ps1` 成功；GUI是x64 Release自包含 .NET8/WinUI3。PyInstaller容器重新打包时哈希可能变化，发布ZIP使用以上已测试原件。

## Release虚拟源诊断（独立空工作区）

`release_v11_virtual_diagnostics.txt` / `release_v11_virtual_ledger.json`：

```text
FIRST_RUN_GUIDE_VISIBLE=true guide_completed_before=False
CAPTURE 00-guide-first-run.png 2520x1584
GUIDE_DISMISSED_VIA_VIRTUAL_DEMO guide_completed_after=True selected_virtual=True
CAPTURE 01-virtual-main.png / 02-virtual-advanced.png
virtual_sim_mode=Performance simulated_count=1 inspector_tech_collapsed=True
CAPTURE 03-virtual-power-simulated.png
hidden_tab_auto_expanded=True inspector_closed_for_navigation=True
CAPTURE 04-virtual-hidden-formset.png
DELETE_MANAGED_RECORD removed_from_library=True managed_dir_removed=True source_asset_still_exists=True
GUIDE_COMPLETED_FINAL=True
DIAGNOSTICS_OK
exit_code=0 stderr="" error_log=False
```

截图检查：首次启动引导全屏、三步短文案无重叠；此后中央主区占满除244宽侧栏外的全部宽度。检查器仅点击设置项后覆盖显示，默认不显示技术元数据/条件/来源，有“显示技术详情”按钮。隐藏FormSet默认不显示，展开或搜索跳入时才出现。虚拟模拟Performance持久化在ledger，虚拟输出数0。

## Release真实1.15诊断（新工作区）

`release_v11_real_diagnostics.txt` / `release_v11_real_ledger.json`。Release进程以 `--import` 导入官方1.15 EXE，端到端退出0，无错误日志，耗时约29秒（包含解析、两次实际生成和全部截图）。

菜单：

```text
real=HookeG_BIOS_P02-02W-0S3_1.15.exe
formsets=8 visible=6 hidden=2 questions=4460 options=8283
search_hit=Advanced › CPU Configuration › Hyper-Threading hidden_formset=True options=2 conditions=2 default=Enabled
real_source_simulation_allowed=False
```

真实生成的候选：

```text
C1E0B01A-607E-4B75-B8BB-0631ECFAACF2 = unverified_candidate
C6D4769E-7F48-4D2A-98E9-87ADCCF35CCC = verified_recipe  ← 默认选中
UNVERIFIED_WITHOUT_CONFIRMATION_REJECTED=True output_count_still=0
```

GUI Full v3.1 生成：

```text
FULL_GENERATED=True files=9 efis=4 cfgs=3 verified=True
EFI/BOOT/BIOSAUTO.EFI   69120  ED1F4C40D18E09A318C47C4610D5468FA7B7F854AEC7941FBBD5825C2C337C69
EFI/BOOT/BIOSSTATE.EFI  69120  306D5B811E55465114B63B4F1A9B0C333C575E7EA0BE05DDBC684FECF0EEED53
EFI/BOOT/BOOTX64.EFI    89600  D13728B53C3813E3CB3CA0763CAC3DBAB3753D6241C81DE07A5FEC85BD01D00B
EFI/BOOT/SREP.EFI       16704  53375D86BAAAB12E4D472F89E848D9958A2492B66019158E878392FE42F7DCD6
EFI/BOOT/SREP_Config.cfg  173  830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA
EFI/SREP_Config.cfg        173  830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA
SREP_Config.cfg            173  830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA
HWBOOT_KIT.json           3834  B1476403DC9022AB29C3B05552984F5FC2D03975CFB6E5226F4A05D6B2243DCA
README_TOOL.txt           2237  4B9EF72875A96635549EFA6DFE10005830E95C0AD8106D4DD42A3B81D385A6E2
```

GUI SREP直启生成：

```text
SREP_GENERATED=True files=6 efis=1 cfgs=3 verified=True outputs_total=2
EFI/BOOT/BOOTX64.EFI   16704 SHA256 53375D86...F7DCD6
三份 SREP_Config.cfg       各173字节 SHA256 830458F9...58C0EA
HWBOOT_KIT.json         2904 + README_TOOL.txt 1754
```

独立 PowerShell 在GUI进程退出后重新计算 ledger 中每个输出文件：Full 9/9 MATCH，SREP 6/6 MATCH。生成目录位于该真实记录自己的：

```text
sources\<recordId>\outputs\20261225-230254_full_C6D4769E_4231\
sources\<recordId>\outputs\20261225-230259_srep_C6D4769E_6d90\
```

（截图与ledger保留当次运行的实际路径；发布ZIP复制后用户新工作区会生成新的时间戳目录。）

## 最终截图

从Release自包含进程自身XAML渲染，2520×1584：

- `00-guide-first-run.png`：首次引导，短三步无重叠。
- `01/02/03/04`：虚拟主页、高级、模拟Performance、隐藏演示FormSet。
- `05/06/07`：真实Main、Boot、搜索进入隐藏完整Advanced的Hyper-Threading；中央主区宽、检查器按需覆盖、技术详情默认收起。
- `08-generator-options.png`：生成选项，中央单列无重叠；验证/未验证候选清楚区分。
- `09-generated-full-efi-config.png`：Full实际生成结果与逐文件回显。
- `10-generated-srep-history.png`：SREP生成及该源两条输出历史。

## 修复对应用户问题

1. 右键侧栏源记录 → 删除此源记录，确认后删除受管目录；原始文件不动。Release诊断已验证目录和库记录移除。
2. 中央主区优先：侧栏304→244，检查器372固定列→按需356覆盖层；主菜单不再被常驻面板挤压。
3. 技术信息默认隐藏：SHA/路径/规模从普通页头移除，隐藏FormSet默认收起，变量偏移/条件/IFR来源放进“显示技术详情”。
4. 首次启动显示引导页，完成后写入 `guideCompleted=true`；侧栏“使用引导”可再次打开。
5. 恢复完整的“解析→候选→生成EFI/SREP配置”链路，真实产物已落盘并核验。
