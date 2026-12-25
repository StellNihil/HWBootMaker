# BIOS Menu Studio V1.0_DS（内部版本 1.13.0）— 封包前最终修订与真机证据

封包日期：2026-12-26（Asia/Shanghai）。**外显版本：`V1.0_DS`；内部修订版本：`1.13.0`（程序集/文件版本 `1.13.0.0`）。** 最终单文件：`release\BIOSMenuStudio_V1.0_DS\BIOSMenuStudio.exe`，**113,709,056字节**，SHA-256 `A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19`。本版在v1.12.1之上完成侧栏返回、历史对比双模式和版本/文档定稿，保留GPL、免费使用、可灵/Kling头像、BiliBili@ZipZipPipe彩蛋立绘署名、GPL有限滚动模块、StellNihil来信、蓝鲸回信、U盘完成重启提示等全部功能。

## 1. 最终修订①：点击侧栏文件条目始终回到对应源浏览根页

**实现**：`MainWindow.xaml`的`SourceList`改用 `IsItemClickEnabled="True" ItemClick="SourceList_ItemClick"`，不再依赖`SelectionChanged`（已选中条目再点不会触发选择变化）。`SourceList_ItemClick`调用`ActivateSourceFromSidebarAsync(record)`：确认记录属于当前工作区后把`SelectedItem`设为该记录并执行`DisplayRecordAsync(record)`；后者关闭使用引导/生成/历史/对比/关于，隐藏检查器，重置导航栈和当前表单，重新载入该源菜单并显示根页。新记录点击也经同一入口切换来源。

**最终真实工作区诊断**（[`release_V1.0_DS_release_features_test.txt`](release_V1.0_DS_release_features_test.txt)、[`release_V1.0_DS_real_diagnostics.txt`](release_V1.0_DS_real_diagnostics.txt)；为V1.0_DS封包测试的隔离副本含10个采集事件，其中已导入真机最新PAK）：

```text
SIDEBAR_FILE_RETURNS entry=browser-subpage already_selected=True source_same=True browser_visible=True header_visible=True guide_visible=False generator_visible=False history_visible=False comparison_visible=False about_visible=False inspector_visible=False root_formset=Main root_form=Main root_ok=True
SIDEBAR_FILE_RETURNS entry=generator already_selected=True ... browser_visible=True ... generator_visible=False ... root_ok=True
SIDEBAR_FILE_RETURNS entry=history already_selected=True ... browser_visible=True ... history_visible=False ... root_ok=True
SIDEBAR_FILE_RETURNS entry=comparison already_selected=True ... browser_visible=True ... comparison_visible=False ... root_ok=True
SIDEBAR_FILE_RETURNS entry=about already_selected=True ... browser_visible=True ... about_visible=False ... root_ok=True
SIDEBAR_FILE_RETURNS entry=guide already_selected=True ... browser_visible=True ... guide_visible=False ... root_ok=True
SIDEBAR_FILE_SWITCH target=VirtualDemo_BIOS_1.0.vbios.json selected_same=True source_same=True browser_visible=True virtual=True formsets=6
SIDEBAR_FILE_SWITCH_BACK target=HookeG_BIOS_P02-02W-0S3_1.15.exe selected_same=True source_same=True browser_visible=True virtual=False
```

六个入口均为**已经选中**的同一条真实源记录：browser子页（先切到Boot页签）、generator、history、comparison、about、guide；每次重激活后`browser_visible=True`，其它面板与检查器全部不可见，回到可见首FormSet `Main`/根Form `Main`，`nav_depth=0`（`root_ok=True`）。真实源→虚拟源→真实源切换也各自显示正确目录（8/6 FormSet）。诊断调用的是`ItemClick`最终等待的同一`ActivateSourceFromSidebarAsync`入口；XAML的`ItemClick`绑定由编译生成的事件接线确认，不是只改测试路径。

## 2. 最终修订②：修改历史对比可切换“BIOS默认值 / 上一次采集”

**界面**：对比页原有默认值比较保留。新增两个`ToggleButton`：`与 BIOS 默认值对比`、`与上一次采集对比`。标题与脚注动态切换：

- 默认模式：标题“固件默认值 vs 当前采集值”；取最新快照所有映射字段与IFR声明默认比较，列出不同的194项；脚注说明默认值来自当前固件目录IFR、当前值来自最新快照。
- 上一次采集模式：标题“上一次采集 vs 本次采集”；取同一源按采集时间紧邻的上一份有状态快照，列出`UnlockHistoryEvent.Changes`的全部已保存字段差异，每行显示**上一次（时间）旧值**与**本次（时间）新值**、菜单路径、变量+偏移、是否隐藏页；可点“定位”，检查器显示本次历史采集时间和值。若最新快照是第一份基线，则提示“这是当前第一份可比较的状态快照…已作为基线保存”并可切回默认值；如果相邻采集无变化，也显示“没有变化”的空态。
- 切换与返回：`ComparisonModeToggle_Click`设置模式并重绘；`RefreshLatestCapturedState`在各源重新载入时回到默认模式。默认值模式原有194项差异、Hyper-Threading定位继续正常。

**最终真机快照上的日志**（实际USB的PAK已归档进隔离工作区；[`release_V1.0_DS_actual_import_analysis.txt`](release_V1.0_DS_actual_import_analysis.txt)）：

```text
HISTORY_VIEW_OPEN ... events=10 snapshots=10 changes=29 unlock_batches=6 ... headline=记录到 29 项设置修改 · 6 个批次含内存解锁证据
HISTORY_EVENT captured=2026-12-26 03:29 srep=True srep_version=0.1.4c flow=collector_launched launcher=BioToolLauncher v3.1-auto state=True vars=18/22 fields=4117 fieldmap=72 baseline=False changed_vars=1 changes=2 previous=2026-12-25 21:36 match=HWBOOT_KIT.json 输入 SHA-256 精确匹配 · HookeG_BIOS_P02-02W-0S3_1.15.exe
HISTORY_COMPARE_OPEN comparison_visible=True history_visible=False snapshot=2026-12-26 03:29 compared=3803 same=3609 different=194 unavailable=314 rows=194 ... headline=已比较 3,803 项：3,609 项与默认一致，194 项与默认不同
COMPARISON_PREVIOUS_MODE title=上一次采集 vs 本次采集 mode=True default_checked=False previous_checked=True latest=2026-12-26 03:29 previous=2026-12-25 21:36 has_previous=True raw_changed_vars=1 rows=2 empty_visible=False headline=与上一次采集 2026-12-25 21:36 相比，发现 2 项设置变化
PREVIOUS_COMPARISON_LOCATE located=True label=CPU Flex Ratio Settings change=20->30 previous=2026-12-25 21:36 observed=2026-12-26 03:29 comparison_visible=False inspector_visible=True inspector_caption=历史采集值 · 2026-12-26 03:29 BIOSSTATE 快照 inspector_value=30 status=已定位：CPU Flex Ratio Settings · 20 → 30
COMPARISON_DEFAULT_MODE_RESTORED title=固件默认值 vs 当前采集值 mode=False default_checked=True previous_checked=False rows=194
COMPARISON_LOCATE located=True ... label=Hyper-Threading change=Enabled (raw=1)->Disabled (raw=0) ... inspector_value=Disabled (raw=0)
```

上一采集模式的两项完整行（[`docs/screenshots/21-previous-vs-current.png`](../docs/screenshots/21-previous-vs-current.png)已目视确认）：

| 设置项 | 上一次采集2026-12-25 21:36 | 本次采集2026-12-26 03:29 |
|---|---|---|
| CPU Flex Ratio Settings（Advanced › CPU Configuration，CpuSetup+0x1） | 20 | **30** |
| Configurable TDP Boot Mode（Advanced › Power & Performance › … › Config TDP Configurations，CpuSetup+0x44） | Level1 (raw=1) | **Nominal (raw=0)** |

真实用户确认这两项是他在解锁界面有意修改，用于验证补丁/保存/回采在多版本修改后仍有效；CPU Flex改回Nominal确实使ratio回到30。与上一份真实基线逐变量比较，只有`CpuSetup`原始字节发生3处变化（`0x1:14→1E`、`0x2:14→1E`、`0x44:01→00`）；`Setup`、`SaSetup`、`PchSetup`等其余18个成功读取变量的原始字节全部一致。默认值比较中的194项不同是已存在的平台NVRAM配置相对IFR默认的差异，不是本次新增；本次新增的实际设置变化就是上表2项。定位截图[`docs/screenshots/22-previous-comparison-located.png`](../docs/screenshots/22-previous-comparison-located.png)显示隐藏Advanced页中的`CPU Flex Ratio Settings`，检查器显示历史采集值30及“2026-12-25 21:36为20，本次保存后为30”，只读不写固件。

## 3. 版本记录与外显/内部身份

| 对象 | 实际值 |
|---|---|
| 对外展示名/版本 | **V1.0_DS**（关于页版本徽标“版本 V1.0_DS”，页脚“BIOS MENU STUDIO · V1.0_DS”，README/封包名同）。 |
| 内部修订版本 | **1.13.0**：GUI `Version=1.13.0`、`FileVersion=1.13.0.0`、`InformationalVersion/ProductVersion=1.13.0-ds-final`；Launcher `AssemblyVersion/FileVersion=1.13.0.0`、`ProductVersion=1.13.0-portable-single-file-win11`；运行时缓存路径`BIOSMenuStudio_Data\Runtime\v1.13.0`。 |
| 构建脚本 | `build_singlefile.ps1`默认内部Version `1.13.0`，新增`ExternalVersion`使发布目录/校验侧车使用外显名`BIOSMenuStudio_V1.0_DS`；`build_release.ps1`传`-Version '1.13.0' -ExternalVersion 'V1.0_DS'`。旧`release\BIOSMenuStudio_v1.12.1`与更早发布物保留历史，不混作最终交付。 |
| 最终文件 | `release\BIOSMenuStudio_V1.0_DS\BIOSMenuStudio.exe`；发布目录只1个EXE；`release\BIOSMenuStudio_V1.0_DS.sha256`内容`a49e44731b4da462955cacbce1277487da557c1d194f9c08c3a373bd97867f19  BIOSMenuStudio.exe`，与实际一致。 |

最终构建（[`release_V1.0_DS_build.txt`](release_V1.0_DS_build.txt)、[`release_V1.0_DS_gui_build.txt`](release_V1.0_DS_gui_build.txt)）：

| 对象 | 字节 | SHA-256 |
|---|---:|---|
| **最终 `BIOSMenuStudio_V1.0_DS\BIOSMenuStudio.exe`** | **113,709,056** | **`A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19`** |
| 负载 `build\singlefile\BIOSMenuStudioPayload.zip` | 113,683,626 | `DF4D5E4A1C89D76CACBE78CB950BB1318EC95A170E3652CD8C11F67762793DCA` |
| 负载内GUI `BIOSMenuStudio.exe` | 293,376 | `F6FCCE7AD98079300388ACFB83FF61B52823FCEE9AFC3B853125C291436AA5E4` |
| 负载内 `BIOSMenuStudio.dll` | 431,616 | `A499510A7A5230E728020F27494B6AC42682113530B1B8AA5FF7C340C16DD6FE` |
| 负载内 `BIOSMenuStudio.pri` | 1,401,584 | `BD9A30DCDB92DF1FFA3FFE7BA940518896D8026DDD85430B066BB3C1C2DD4AD2` |
| 负载内 `BIOSMenuStudio.Core.dll` | 249,344 | `8D27D72DBFA6244DE2F51951AE390740E76458F4F32B75BDBB81519358851407` |
| `tests\LauncherTest.exe`（条件编译验证副本，非交付物） | 113,695,744 | `738D8CF64450943E280761AF5A848E02673C6BF45C64A9F1415BAB5DD9C2E6DB` |

- 实际产品版本读数：内层`FileVersion=1.13.0.0`、`ProductVersion=1.13.0-ds-final`；外层`FileVersion=1.13.0.0`、`ProductVersion=1.13.0-portable-single-file-win11`。外显V1.0_DS由GUI界面/README/发布物命名记录，不由`FileVersion`伪装为`1.0`。
- 最终清单：外层`asInvoker`、无`requireAdministrator`；内层`requireAdministrator=True`、无`asInvoker`。[`release_V1.0_DS_launcher_manifest.xml`](release_V1.0_DS_launcher_manifest.xml)、[`release_V1.0_DS_inner_manifest.xml`](release_V1.0_DS_inner_manifest.xml)。
- 便携启动器：Windows10提示模式退出86且不创建数据目录；删除测试邻近目录后冷准备退出0，实测**2,229ms**，解出`Runtime\v1.13.0`533文件/245,394,783字节（publish532文件，除`.payload.sha256`外逐文件SHA-256一致，`runtime_publish_file_mismatches=0`；标记`df4d5e4a1c89d76cacbe78cb950bb1318ec95a170e3652cd8c11f67762793dca`等于负载哈希；ZIP 532条目）；缓存复用134ms。无启动器错误日志；未在Program Files/LocalAppData创建缓存/工作区。完整记录：[`release_V1.0_DS_launcher_runtime.txt`](release_V1.0_DS_launcher_runtime.txt)。
- 解压资产仍与v1.12.1最终素材一致：三张PNG共6,276,483字节（当前立绘`deepseek_full_body_hd.png`2,181,836字节/SHA-256 `24E529C2B4CA826B7800D9D2E372F263917DA15E1C295F570859330383610B91`，旧`deepseek_full_body.png`不存在于源码Assets/publish/Runtime/单EXE）；`ARTWORK_NOTICES.md`6,160字节`1AB0AD64…74E2C`、`THIRD_PARTY_NOTICES.md`6,396字节`9456E781…41008`、`THANK_YOU.txt`1,943字节`7572D72E…451F1B6`、GPL官方`COPYING`35,149字节/`LICENSE`1,751字节均保留。

## 4. 最终自动回归

| 项目 | 最终结果 |
|---|---|
| 真实源GUI（隔离副本，10事件/29变化，包含真机PAK） | `DIAGNOSTICS_OK`，**18张**截图；历史概览/全部批次/只读证据/历史定位正常；默认值194行、上次采集2行且定位成功、切回默认值194行；6个侧栏返回入口与真实↔虚拟切换全部通过；Full 9文件/4EFI/3CFG、SREP6文件回读校验；复制路径反馈等保留。错误日志不存在。 |
| 全新虚拟源 | `DIAGNOSTICS_OK`，9张截图；首次引导、虚拟演示、Ref=9/fake_return=0/Form=15、EFI/传统启动顺序无返回项、删除受管演示保留源资产。 |
| 六档布局 | 1262/1100/1024/960/900/860目标（末档实际最小根宽887）每档10状态=60，加w1262/w900蓝鲸回信=2，共**62/62**零越界；`LAYOUT_AUDIT_OK`；**76张**审计PNG无错误日志。默认对比及双切换按钮在六档无横向越界。真实脚本另更新了对比页19/20与新增21/22截图。 |
| USB自动诊断 | 最终`--usb-auto-diag`退出0：`USB_AUTO_DIAGNOSTICS_OK`。当前真实E:仍插着且已有实际工具日志，应用自动识别`ToolEvidence sessions=1`、自动导入命中已有历史`skipped=1`不重复追加，故此次记录3张截图（无待构建提示）；稍后/替身立即重启分支继续通过、F12持久提示保留。 |
| Core重启计划 | `RESTART_PLAN_OK=True no_process_started=True delay_seconds=3`，3秒`shutdown.exe /r /t 3 /d p:4:1`带F12/Boot Manager注释；最终真机事件已经证明该路径实际可用。 |
| 文档截图 | `docs\screenshots\`刷新为V1.0_DS的**38张**PNG：真实18（新增21-previous-vs-current、22-previous-comparison-located）、虚拟净9、窄屏4、USB2、关于5；页脚显示`BIOS MENU STUDIO · V1.0_DS`，关于页徽标`版本 V1.0_DS`。 |

证据：[`release_V1.0_DS_real_diagnostics.txt`](release_V1.0_DS_real_diagnostics.txt)、[`release_V1.0_DS_virtual_diagnostics.txt`](release_V1.0_DS_virtual_diagnostics.txt)、[`release_V1.0_DS_virtual_ledger.json`](release_V1.0_DS_virtual_ledger.json)、[`release_V1.0_DS_usb_auto_diagnostics.txt`](release_V1.0_DS_usb_auto_diagnostics.txt)、[`release_V1.0_DS_layout_audit.txt`](release_V1.0_DS_layout_audit.txt)、[`layout_V1.0_DS_final\`](layout_V1.0_DS_final/)（77文件=76PNG+审计文本）。

## 5. 宿主机真机人工测试证据与自动采集边界（重要）

**范围声明**：保存后自动采集在宿主机 **MateBook14s 2023 (HKFG-16) / Insyde BIOS 1.15官方配方**上经人工实际路径验证；**其他机型和固件版本不保证无人值守自动回采，使用时降级为半自动采集**（需用户手动进入/确认采集、按工具提示保存与重启）。最终封包前只改桌面端侧栏/对比/版本/文档，未修改冻结的EFI或自动采集器；下方为紧邻封包前的v1.12.1真机运行留证，V1.0_DS自动回归通过。该边界已在最终README顶部“⚠自动采集验证边界”、功能说明及边界清单中醒目标注。

**2026-12-26宿主机实际记录**（非自动替身）：

- 03:28:08：新U盘E:（VendorCo约7.5GB可移动盘）已格式化FAT32卷标BIOSTOOL并写入套件；8个生成文件与本地staged逐文件SHA-256一致。后续新增`SREP.log`1,170字节`CB370057…D887EEFF5`、`TOOLDIAG.TXT`1,948字节`A0608BC9…D609EB36E4`、`TOOLAUTO.TXT`1,389字节`6B766827…4CB0E58A2`、`BIOSSTATE.PAK`10,983字节`63F13C4A…F0488B18`。
- 03:28:10：Windows System事件1074由`shutdown.exe`发起重启，注释含“BIOS Menu Studio: Tool USB is ready…press F12 for Boot Manager…”；系统03:30:04重新启动。
- 03:29:02–03:29:06：E盘`TOOLDIAG.TXT`显示BioToolLauncher v3.1-auto成功设置一次性BootNext并加载`\EFI\BOOT\SREP.EFI`；`SREP.log`显示Patch字节写入、`SetupUtilityApp`加载、找到`0x2D5DC`并`Patched`、返回`Loaded Image Success`。
- 03:29:52：`TOOLAUTO.TXT`检测到`AUTOGRAB_PENDING`并自动加载`\EFI\BOOT\BIOSAUTO.EFI`；U盘出现`BIOSSTATE.PAK`。
- 正式Core导入/解码：`BIOSSTATE.PAK` CRC32通过，20条载荷，18/22变量可读（4个为固件未提供的EFI_NOT_FOUND），4,117字段全部映射；该事件`RuntimeUnlockApplied=True`、`LaunchFlow=collector_launched`、与HWBOOT_KIT输入哈希精确匹配。实际保存后相对上份基线仅`CpuSetup`三字节变化，对应§2两设置项，之后Windows正常启动。 
- 用户确认该两项为测试中有意修改；由此验证了多版本改动后，U盘制作、重启提示、固件从U盘启动、SREP内存补丁、设置保存、自动回采、快照回Windows的宿主机人工路径。原始只读证据来自E:盘；`tests\finaltest_actual_usb_analysis.txt`保留分析输出，隔离归档工作区`tests\v1130_ds_real_ws`包含实际第10个事件及snapshot。V1.0_DS没有再次进行物理重启/真实U盘重写；最终变更是桌面端UI/对比/版本/文档，自动测试覆盖。

## 6. 结论

**封包版V1.0_DS（内部1.13.0）完成。** 左侧任一文件条目无论何时何地点击都回到该源浏览根菜单；对比页可在“与BIOS默认值对比 / 与上一次采集对比”之间切换并定位；外显V1.0_DS/内部1.13.0记录在界面、程序集、运行时与说明；README醒目标明自动采集仅宿主机人工实测、其他机型降级为半自动采集。最终单文件SHA-256 `A49E44731B4DA462955CACBCE1277487DA557C1D194F9C08C3A373BD97867F19`，大小113,709,056字节，可交付封包。

## 7. 最终分发封包

- `release\BIOSMenuStudio_V1.0_DS.zip`：**125,898,804字节**，SHA-256 `AB36CA11FAF8AD924F142C26624732972C607CAC93053CEBB1ED4CB339F3FBBE`；同目录`BIOSMenuStudio_V1.0_DS.zip.sha256`记录`ab36ca11faf8ad924f142c26624732972c607cac93053cebb1ed4cb339f3fbbe  BIOSMenuStudio_V1.0_DS.zip`。
- ZIP单一顶层目录`BIOSMenuStudio_V1.0_DS/`，共58条目：最终单文件`BIOSMenuStudio.exe`（ZIP内解压计算SHA-256与发布EXE同为`A49E4473…67F19`）、`SHA256SUMS.txt`、`README_V1.0_DS_中文.md`、`LICENSE`、`COPYING`、`ARTWORK_NOTICES.md`、`THIRD_PARTY_NOTICES.md`、`licenses\`全部8份第三方文本、`artwork\`当前原始附件/旧图停用记录/清单、以及`docs\screenshots\`最终38张PNG。ZIP为封包附件，单文件版本身仍是干净独立EXE。
