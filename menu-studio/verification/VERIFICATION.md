# BIOS Menu Studio v1.0.0 — 验证记录

日期：2026-12-25（Asia/Shanghai）。验证目标为纠正后的“真实 BIOS 菜单结构图形浏览器”，不是此前固件分析工作台。

## 1. 构建产物身份

```text
BIOSMenuStudio.exe (Release apphost)    292,864 bytes
  SHA-256 5E868989F8B336DC1723AA9EC3D4D7AF52FDA21FC1747049DA6E9CB0EF1FC192
BIOSMenuStudio.dll                      250,880 bytes
  SHA-256 53864F109D81E1E74DD704D7A9A6C74BC80B67D10B0F76AB9E349B33A16FEA68
BIOSMenuStudio.Core.dll                  71,168 bytes
  SHA-256 4AF7301C72A0EBF0A171ED1AE485620EC943066916DF1B1F4B62979A0F932711
BIOSMenuStudio.pri                    1,369,480 bytes
  SHA-256 9CC5D9DC5BF2A73C5DF4EAA8AF7982194FC3C9E2CF8A9EC9784B1014242C0DD7
engine\BIOSMenuCore.exe               9,930,231 bytes
  SHA-256 CB3B00A0C3B0CF2AC6CA7D36A722D18E1BFC03AB82551676D6925BABADDF4B79
VirtualDemo_BIOS_1.0.vbios.json          91,718 bytes
  SHA-256 F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122
```

GUI：.NET SDK 8.0.419，Microsoft.WindowsAppSDK 1.8.260921001，Microsoft.Windows.SDK.BuildTools 10.0.28000.3231，x64 Release self-contained。

后台：PyInstaller 6.22.3 onefile，内置 FWAtlas源码、解析器、IFRExtractor RS v1.6.1、7z.exe/dll、pefile/Python运行时。

重建脚本 `build_release.ps1` 随后完整执行成功：GUI的exe/dll/pri再次构建得到相同SHA-256。PyInstaller onefile的 PE 容器包含非确定性元数据，第二次构建的 `BIOSMenuCore.exe` 为 9,929,705 bytes / SHA-256 `F702B7FA38496D3BBF0141B265CDC2E8FC44BCE8353D5BFFBB6BDC95F21887E7`，功能源码相同但二进制哈希不同；发布ZIP保留并交付的是本文件顶部列出的、已经过全部Release诊断的 CB3B… 原件。其它人重跑打包脚本得到的后台容器哈希不保证逐字节一致。

## 2. IFR解析器验证（真实1.15文本）

使用已从真实 SetupUtility 模块提取的 HII IFR 文本验证各真实 FormSet，统计与原始操作码一致：

| FormSet | H2OFormBrowser flag | forms | questions | options | 结构特征 |
|---|---:|---:|---:|---:|---|
| Main / 包2+字符串0 | 1 | 2（1可达） | 10 | 0 | RTC Time/Date + 平台信息只读Text |
| Advanced紧凑 / 包1+0 | 1 | 1 | 38 | 34 | OneOf17、Numeric19、Action2 |
| Main隐藏替代 / 包4+4 | 0 | 1 | 4 | 0 | System Memory/Totals等 |
| Advanced完整 / 包3+0 | 0 | **187（185可达）** | **4314** | **8164** | Ref200、Subtitle621、Text446、OneOf2384、CheckBox118、Numeric1786、String23、Action3 |
| Security / 包6+4 | 1 | 4（2可达） | 43 | 33 | Password、OneOf、Action、Ref等 |
| Power / 包0+0 | 1 | 1 | 9 | 11 | 电源/电池演示真实页面 |
| Boot / 包5+4 | 1 | 13（12可达） | 33 | 41 | 根页面具EFI/Legacy等Ref；多级启动顺序 |
| Exit / 包7+4 | 1 | 1 | 9 | 0 | Load Default/Save and Exit等7个Action + 2个内部Numeric |

完整 Advanced 中验证：

- `Hyper-Threading`：OneOf，默认Enabled，选项Disabled0/Enabled1；条件包含 `SuppressIf EqIdVal QuestionId:0x109D,Value:0x0` 与 `GrayOutIf EqIdVal QuestionId:0x1549,Value:0x1`。
- `Configurable TDP Boot Mode`：OneOf默认Nominal；内层选项Level1/Level2自身置于SuppressIf条件，解析器保存在选项conditions。
- `Power Limit 1` Numeric在`View/Configure Turbo Options`中存在条件表达式多行And/Or；解析器条件种类统计为SuppressIf/GrayOutIf/DisableIf。
- Help多行、内嵌引号未导致菜单层级丢失；按物理IFR行号定位回文本。

## 3. 后台端到端（源码与冻结）

源码后台：`python backend\biosmenu_core.py extract --input 官方1.15.exe --out ...`，wall 24.1秒，退出0。

冻结 `BIOSMenuCore.exe`（独立CLI，设置可写TEMP后）运行同一输入，wall 14.5秒，退出0。日志保存于 `frozen_real115_extract.log`：

```text
[menu] Input: HookeG_BIOS_P02-02W-0S3_1.15.exe (5988408 bytes)
[menu] Static unpack + raw UEFI module inventory (FWAtlas)...
HII: E023X7/BootManagerDxe/BootMaintDxe/DeviceManagerDxe/DriverHealthManagerDxe/SecureBootMgrDxe/
     H2OFormDialogDxe/Ip4Dxe/Ip6Dxe/SetupUtility/FrontPageDxe/H2OUveConfigUtilDxe/RtkUndiDxe.efi
[menu] DONE: 8 FormSet(s), 210 Form(s), 4460 question(s), scanned 484 modules
```

冻结产物 `menu_catalog.json` 7,783,956 bytes（本次运行数值）；`MENU_PATHS.txt` 333,074 bytes；真实提取IFR文本58份。目录中的时间戳/绝对输出路径不同会使文件哈希随运行变，但语义统计与解析结果一致。

## 4. WinUI 3实际界面验证

桌面工具审批对新的应用身份超时，因此未使用CUA驱动GUI；改用应用内置的诊断流程在**真实 Release 自包含二进制**中执行真实导航与交互，并用 WinUI `RenderTargetBitmap.RenderAsync(RootGrid)` 将应用自身XAML树渲染成PNG。每次截图都来自 Release 进程实际窗口状态，退出码0，stdout/stderr为空，无错误日志。

Release虚拟样本单独工作区：

```text
source=VirtualDemo_BIOS_1.0.vbios.json virtual=True formsets=6
CAPTURE 01-virtual-main.png 2520x1584
CAPTURE 02-virtual-advanced.png 2520x1584
virtual_sim_mode=Performance simulated_count=1
CAPTURE 03-virtual-power-simulated.png 2520x1584
CAPTURE 04-virtual-hidden-formset.png 2520x1584
DIAGNOSTICS_OK
exit_code=0
```

实际截图观察：5个可见页签全部完整显示；隐藏工程调试在单独琥珀色锁定条；高级根有Ref子菜单；进入电源与性能后，平台性能模式默认Balanced，模拟选Performance后行内显示紫色模拟值，右侧四个单选项选中Performance，出现恢复默认按钮，底部“模拟更改1项·未写入硬件”。退出后 `release_virtual_ledger.json` 包含：

```text
virtual_id=r7310c7af6f9 sim_entries=1
D3A00002-1A2B-4C3D-8E4F-000000000002|0x120|1 : Performance
```

同一运行还实际选择隐藏表单页面，HIDDEN FORM徽标、琥珀色标签、标题“工程调试（隐藏）”、FormId0x500、3问题/2选项正确显示。

Release真实1.15单独工作区：新工作区自动先种子虚拟样本，随后 `--import` 真实EXE。后台耗时13秒级，整Release进程到全部7张图、退出共18秒。

```text
source=HookeG_BIOS_P02-02W-0S3_1.15.exe virtual=False formsets=8
real=HookeG_BIOS_P02-02W-0S3_1.15.exe formsets=8 visible=6 hidden=2 questions=4460 options=8283
CAPTURE 05-real-main.png 2520x1584
CAPTURE 06-real-boot.png 2520x1584
search_hit=Advanced › CPU Configuration › Hyper-Threading hidden_formset=True options=2 conditions=2 default=Enabled
CAPTURE 07-real-search-hyper-threading.png 2520x1584
real_source_simulation_allowed=False
DIAGNOSTICS_OK
exit_code=0
```

实际截图观察：

- 真实页签完整显示 `Main Advanced Security Power Boot Exit` 六个；
- 下方单独琥珀色隐藏区有锁标识的 `Main` 和 `Advanced`；
- Main页显示RTC/Time Setting/Date Setting及条件置灰徽标；右侧为真实IFR来源与物理路径；
- Boot页显示真实OneOf行、固件默认Disable/Enable、条件置灰/条件隐藏徽标及子菜单入口；
- 搜索命中隐藏在C6D完整Advanced的CPU Configuration。界面实际切到隐藏Advanced页签、面包屑 `Advanced › CPU Configuration`，实际滚动至并选中Hyper-Threading行；右侧显示OneOf、默认Enabled、Disabled/Enabled两个只读单选项、QuestionId0x1417、VarStoreId0x3、VarOffset0x5、Size8bits、Flags0x10及VFR显示条件标题。真实源模拟写入被拒绝，Ledger中imported记录的simulatedSelections为空。

Release真实Ledger摘要：Family Insyde H2O；FirmwareVolumes30；PeModules/ModulesScanned484；HiiModuleCount13；FormSetCount8；Visible6；Hidden2；FormCount210；Reachable204；Question4460；Option8283；Submenu212；ConditionalItems4448；OtherFormSets21；Elapsed12.875s。

7张PNG均为2520×1584真实UI渲染；哈希在发布清单与截图目录可复算。截图文件保留于 `docs/screenshots` 和发布根目录平铺副本。

## 5. 边界

真实固件的值为IFR默认声明，不是本机NVRAM当前值；真实源只读。虚拟源可交互，但整个菜单档案为合成的演示数据，不加载真实固件，不作为任何硬件/解锁/刷写证据。没有在本次测试中写E盘、写NVRAM或执行固件。其它真实BIOS兼容性未逐一验证。
