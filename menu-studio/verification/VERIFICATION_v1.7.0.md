# BIOS Menu Studio v1.7.0 — 关于本工具、DeepSeek 作者署名与 MIT 开源许可

## 新增内容

- 侧栏底部“使用引导”同一栏新增紧凑按钮 **关于本工具**，两者同属一个水平StackPanel；`使用引导`文本/行为保持，`GuideButton`与`AboutButton`都仍在窗口底部固定可见栏。
- 点击“关于本工具”打开独立二级页面，左侧源库与底部两个入口保持可见；页面顶部为标题+“返回 BIOS 菜单”，保持18 DIP留白。点击返回或选择源/使用引导可离开；其他页面切换也会折叠关于页。
- 关于页包含：
  - `BIOS Menu Studio` 应用身份、`固件菜单结构浏览器 · Windows 11 便携单文件版`说明、版本`1.7.0`、`开源软件`徽标；
  - **作者：DeepSeek**，说明“设计与实现 · 人工智能编程助手”，以DS标识卡展示；
  - **开源许可：MIT License** 徽标、中文许可要点，以及完整标准英文 MIT 许可全文，支持文本选择；长文本自动换行，页面可纵向滚动；
  - 第三方说明：“上述许可适用于本工具的原创源代码。程序使用或随附的第三方运行库、组件及工具仍分别遵循其自身的许可条款。”不把第三方组件误声明为仅有MIT一种许可。
- 源码目录新增标准 [`LICENSE`](../LICENSE)：`MIT License`、`Copyright (c) 2026 DeepSeek`、完整许可授予/版权声明保留/无担保条款。归档副本`release_v170_LICENSE.txt`，SHA-256 `EBB4F09972AEE8608BE255DEBAF78451A68E95C290F55C240DEC2ECFA16EA6BE`。

## 许可全文一致性

从最终XAML的`AboutLicenseFullText.Text`属性做XML实体解码和换行规范化，与`LICENSE`文件同样规范化后逐字符比较：

```text
about_length=1064
file_length=1064
text_exact_match=True
starts_MIT=True
copyright_DeepSeek=True
ends_software_period=True
```

证据：`release_v170_about_license_test.txt`。应用内许可不是摘要冒充全文，而是与标准MIT正文完全一致；中文卡片的简短说明是额外摘要。关于页与`LICENSE`均只表明原创源代码的MIT授权，保留第三方许可区分。

## 界面与多尺寸验证

最终v1.7.0同源调试副本（asInvoker测试编译）在真实1.15源、本机2.0缩放环境下运行`--layout-audit`：

| 目标DIP | 实际客户根尺寸DIP | 页面状态数（每档） | 结果 |
|---|---:|---:|---|
| 1262×848 | 1262×848 | 10 | 0越界 |
| 1100×760 | 1100×788.5 | 10 | 0越界 |
| 1024×720 | 1024×748.5 | 10 | 0越界 |
| 960×700 | 960×728.5 | 10 | 0越界 |
| 900×680 | 900×708.5 | 10 | 0越界 |
| 860×640（被最小宽度拦截） | 887×668.5 | 10 | 0越界 |

每档原有9类状态（引导、主菜单、深层检查器、生成顶部/底部/U盘警告、修改记录关键/全部、默认值对比）外加**关于本工具**，共**60项**；`release_v170_layout_audit.txt`实测`viewport_overflow=0`且`child_beyond_parent=0`为60/60，`LAYOUT_AUDIT_OK`，无GUI错误日志。`layout_v170_final/`保存全部60张截图与审计。

每档关于页的诊断断言均通过：

```text
ABOUT_UI visible=True footer_same_bar=True guide_content=使用引导 about_content=关于本工具 author=DeepSeek license=MIT License copyright=True permission=True warranty=True margin=22,18,14,10
ABOUT_BACK visible_after=False browser_visible=True
```

6个尺寸档位的关于页诊断均满足`visible=True footer_same_bar=True`及作者/版权/许可条款断言（`about_ui_all_six=6`）。目视检查1262 DIP与900 DIP截图的标题、返回按钮、作者卡、License徽标、全文卡片及底部同栏两按钮：均在页面边界内，900 DIP长许可文本正常换行，底部两个按钮未挤压侧栏/主区。

- 宽屏关于页截图：`docs/screenshots/26-about-tool.png`
- 窄窗900 DIP关于页截图：`docs/screenshots/27-narrow900-about-tool.png`
- 最终截图共28张，页脚均为`BIOS MENU STUDIO v1.7.0`。

## 旧功能回归

v1.7.0只增加关于页面、入口、许可文档和版本身份，未改Core探测/解码/生成逻辑。最终真实源诊断退出码0、`DIAGNOSTICS_OK`、无错误日志：9批/9快照/27项修改、应用内证据、默认对比3,803项（3609一致/194不同/314不可比较）、194行定位、复制源路径双闪与剪贴板、Full9/SREP6逐文件校验、E:盘枚举、非管理员U盘禁用、格式化警告、使用引导仍保持。证据`release_v170_real_diagnostics.txt`。

全新虚拟源最终回归通过：首启引导、Performance模拟保存、隐藏页签同排、删除受管记录、侧栏使用引导回开始页、已有源定位高亮后清零；`release_v170_virtual_diagnostics.txt`、`release_v170_virtual_ledger.json`。

USB自动识别最终GUI诊断仍为`USB_AUTO_DIAGNOSTICS_OK`：实际`E: BIOSTOOL`只读识别`NoToolEvidence`；启动不弹构建提示；分析完成提示窗口可见且按钮/标题一致；已有9批工具证据自动尝试结果`automatic_import=ok added=0 skipped=9`，顶部说明/通知可见；标题栏颜色回读成功。见`release_v170_usb_auto_diagnostics.txt`、`release_v170_usb_auto_existing_logs.png`。未向E:写入。

## 正式构建、版本与便携验证

```text
最终单文件：release\BIOSMenuStudio_v1.7.0\BIOSMenuStudio.exe（目录内唯一文件）
  107,338,240 bytes
  SHA-256 9F71AE3E45394BAB9FCBD36CD11913BCA63D75677D48530368B48C63B75EF75A
  FileVersion 1.7.0.0 / ProductVersion 1.7.0-portable-single-file-win11
内嵌负载 zip 107,312,616 bytes / 512 entries
SHA-256 53E60226CB957E8586C339D12E48379477C2303EFD5DEB60F26573B1A727AF56

内层发布：
BIOSMenuStudio.exe   293,376 bytes  06BF3A48F9B0C848AE97104C443694B2DD1EEF53F9FBE659B02607C6A9701731
BIOSMenuStudio.dll   384,000 bytes  BE6FBD99A6064390317DA82750B23DC8BEF56EF02ABFDCF76043B78A512CDA34
BIOSMenuStudio.pri 1,388,760 bytes  6C19D7443B44B5CE9BEBA0EA30BC3D4A21DD131E426F63452C4F8E203E9C3BFC
BIOSMenuStudio.Core.dll 244,736 bytes C66073F5DBFA429D40F6CB90468B494C3C6442EEB6DA1533576E1A680D275035
engine\BIOSMenuCore.exe 9,928,137 bytes CAD8B271BAB8F71F00D8FFB5930F980686F21DBEB95D1C92132A5284EA2465E1
engine\HWBootMaker.exe 9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

`build_release.ps1`重建Core/GUI Release、冻结引擎并调用`build_singlefile.ps1 -Version 1.7.0`。sidecar`release\BIOSMenuStudio_v1.7.0.sha256`与最终EXE实测哈希一致。`mt.exe`提取：`release_v170_launcher_manifest.xml` asInvoker=True/requireAdministrator=False；`release_v170_inner_manifest.xml` requireAdministrator=True/asInvoker=False。

同源`LAUNCHER_TEST`测试副本（不发布）：107,324,416字节，SHA-256 `EBF434FD72AA5FC55D8F1DA42676304F25040721826F44CED8D152B00C9047FA`；测试异常记录文件未创建。

```text
win10_simulated_build=19045 → exit86；不创建相邻数据
Windows11-like冷提取 exit0 wall_ms=4264
Runtime\v1.7.0文件513（512运行时+marker）；六个关键文件哈希全部与最终publish一致
相邻顶层Runtime、Workspace；已创建Workspace
缓存复用 exit0 wall_ms=152，仍513文件
Program Files\BIOSMenu Studio不存在；LocalAppData\HWBootMaker\MenuStudio不存在
```

证据：`release_v170_portable_singlefile_test.txt`、`release_v170_build.txt`、`release_v170_gui_build.txt`、`release_v170_about_license_test.txt`、真实/虚拟/USB诊断、关于页截图、布局审计与清单。

边界：标准用户自动化不点击最终外层EXE的交互式UAC；同源测试副本覆盖非交互提取/缓存，正式内外层清单、嵌入负载哈希已核对。关于页作者署名按用户明确要求为“DeepSeek”，许可授予仅覆盖原创源代码，第三方许可说明保留。
