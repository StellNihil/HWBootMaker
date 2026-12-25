# BIOS Menu Studio v1.3.0 — 启动UAC提权与一键制作工具U盘

## 纠正的问题

v1.2.1在解决资源管理器错误时，把所有打开目录操作都改成“复制路径”，却没有恢复原小工具需要管理员权限才能完成的“一键制作工具U盘”。v1.3.0纠正为：

- 正式发布EXE的嵌入清单改为 `requestedExecutionLevel level="requireAdministrator" uiAccess="false"`，启动即由Windows请求UAC管理员权限。
- 恢复GUI内完整制作流程：候选/模式、可移动盘枚举、选择目标、替换旧受管文件、一键写入及逐文件回读校验；可选FAT32格式化。
- 保留v1.2.1的应用内证据查看器和不依赖资源管理器的路径复制，保留日志分析、修改历史、菜单定位、EFI/配置生成等全部能力。

## Release身份与UAC清单

```text
BIOSMenuStudio.exe          293,376 bytes  3A1F9912343E0F4FF78959A6AB1420F126DD7DC8D3422D71FF213A2AE85C4047
BIOSMenuStudio.dll          335,872 bytes  E1F37D39C87C80C34389C80349EF239E483985C22234964D877F99BB2543CD38
BIOSMenuStudio.pri        1,382,064 bytes  DF7F9C4BE1F31D67EBF45336896BD45EFAF58D4A62F91E5CD4B08663ED7B8047
BIOSMenuStudio.Core.dll     239,104 bytes  1D37D1CAE468E3AB288C123C2EFC92A5045548B6ABB7AE6E7610AFC73E6D98D4
engine\BIOSMenuCore.exe   9,930,296 bytes  6CE4684B5D46C9C916F8003F5485DB399A3C539906B5CC2D55C915926F0F4D7D
engine\HWBootMaker.exe    9,942,999 bytes  2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
```

GUI版本 `1.3.0.0` / `1.3.0-elevated-usb-maker`。`build_release.ps1`默认不传任何测试属性，使用正式的 `app.manifest`。用Windows SDK `mt.exe -inputresource:publish\win-x64\BIOSMenuStudio.exe;#1 -out:...` 实际提取Release EXE清单：

```xml
<trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"><security><requestedPrivileges><requestedExecutionLevel level="requireAdministrator" uiAccess="false"></requestedExecutionLevel></requestedPrivileges></security></trustInfo>
```

`release_manifest_requireAdministrator=True`，`release_manifest_asInvoker=False`。完整核验见 `release_v130_uac_check.txt`、`rebuild_v1.3.0.txt`。`AsInvokerForTests=true`只在自动化非管理员环境选择不含UAC的测试副本，不用于发布包。

## 一键工具U盘流程

1. 真实固件页顶部按钮“生成 / 制作 U 盘”打开中央工作区；候选验证等级和Full/SREP单选与发套件共用。
2. 第3节“一键制作工具 U 盘”通过 `HWBootMaker.exe list-drives --json`枚举可移动盘，下拉框显示盘符、卷标、文件系统、可用/总GiB。只接受 `removable=true` 项。
3. 默认勾选“替换旧工具文件”：对已FAT32的U盘调用冻结引擎 `build --input … --profile full|srep --candidate … --drive E: --work-dir …\kitwork --replace-managed`。这一步由引擎生成、写入并逐文件回读，返回 `USB KIT READY` 和 `files written + readback-verified: N`；GUI解析并显示结果。
4. 不勾选替换时，U盘内已有冲突文件/旧受管文件由引擎拒绝，不会擅自覆盖。
5. 可选“先格式化为 FAT32（会清空整个U盘）”，默认关闭。勾选后显示琥珀色警告并禁用“替换”复选项；点击制作还需在独立确认框准确输入目标盘符（如 `E:`），否则主按钮不可用/取消不执行。Core同时要求 `--format --erase-yes E:` 精确匹配，限制≤32GiB可移动盘并拒绝系统盘/固定盘。格式化由引擎调用Windows `Format-Volume -FileSystem FAT32 -NewFileSystemLabel BIOSTOOL`，随后写入同一个工具套件。
6. 未验证候选仍需输入 `UNDERSTAND`，Core没有确认会拒绝。SREP/Full只写U盘启动文件，不刷写SPI固件。

新增Core：`UsbModels.cs`、`MenuWorkspace.Usb.cs`。除清单外，Core在写入前再次检查当前进程令牌：非管理员立即返回“制作工具U盘需要管理员权限…”，不会调用写入引擎；不读取/写入任何固定盘或系统盘。

## 自动化验证

本会话是标准中等完整性用户（`test_session_elevated=False`），UAC同意是交互式操作，自动化没有绕过。因此：

- **Release EXE**：成功构建，实际提取清单确认启动即 `requireAdministrator`；未在当前非管理员自动化会话中强行启动正式EXE。
- **UI测试副本**：仅用条件属性生成的asInvoker副本回归界面，确保测试也能运行。实际读取到当前可移动盘：

```text
USB_MAKER_UI elevated=False drives=1 selected=E: target=E:  BIOSTOOL · FAT32 · 14.6 / 14.6 GiB 可用 button_enabled=False permission=未以管理员身份运行，U盘制作已禁用。请从发布版 BIOSMenuStudio.exe 启动，并在UAC选择“是”。
USB_FORMAT_OPTION warning_visible=True format_checked=True button_enabled_without_admin=False replace_check_enabled=False
```

截图 `16-usb-maker.png`、`17-usb-format-option.png`来自该非管理员测试副本：能看到真实E盘被枚举、写入按钮因权限被禁用、勾选格式化后的警告和替换选项禁用。正式Elevated启动后权限文字为绿色、写入按钮启用。自动截图中的禁用状态是有意的安全护栏，不是发布EXE的权限状态；发布EXE已由嵌入清单提权。

- **Core参数/安全测试**（`release_v130_usb_core_check.txt`）：

```text
USB_DRIVES E:  BIOSTOOL · FAT32 · 14.6 / 14.6 GiB 可用
USB_ARGS_NORMAL build --input … --profile full --candidate C6D… --drive E: --work-dir …\kitwork --replace-managed
USB_ARGS_FORMAT build --input … --profile srep --candidate C6D… --drive E: --work-dir …\kitwork --format --erase-yes E:
USB_ARGS_UNVERIFIED build --input … --profile srep --candidate C1… --drive E: --work-dir …\kitwork --allow-unverified --replace-managed
USB_WRITE_GUARD 制作工具U盘需要管理员权限。请关闭本程序，重新运行 BIOSMenuStudio.exe，并在 Windows UAC 提示中选择“是”。
USB_ARGUMENT_AND_GUARD_OK=True elevated=False removable_seen=1 normal=True format=True draft=True bad_confirm_rejected=True bad_drive_rejected=True nonadmin_write_blocked=True
```

正常模式参数含 `--drive E: --replace-managed`，无 `--stage`/`--format`/`--allow-unverified`；格式化模式含精确 `--format --erase-yes E:`且不混用 `--replace-managed`；未验证草稿明确带 `--allow-unverified`；错误确认盘符 `F:`和非法盘符均被拒绝。

- **未在本轮执行管理员真机写入/格式化**：非管理员令牌下Core按设计拦截，未触碰E盘任何文件；本轮也没有为了测试去改U盘。原冻结HWBootMaker的实际U盘普通写入+回读、备份后格式化FAT32空盘再写入的真实记录仍在原工具验证文档中；本版复用它，仅新增管理员清单、GUI调用、参数传递和权限/破坏性确认护栏。管理员首次使用时Windows会显示UAC；格式化前务必自行备份。

## 回归

- v1.3.0最终UI（asInvoker测试副本）退出码0、无错误日志。证据查看器仍成功打开5个证据文件、只读预览SREP.log 1,170字符、关闭后历史页保持；定位仍选中隐藏Advanced的Power Limit1并显示历史采集值55000。
- 真实1.15界面仍生成Full 9文件和SREP 6文件；最新输出独立重算SHA-256全部匹配（9/9、6/6）。虚拟源首启引导、Performance模拟保存、通知、内联隐藏页签、引导高亮、删除受管记录均通过。
- 最终归档截图18张：`docs/screenshots/00`–`17`（新增16、17为U盘制作UI）。诊断与证据：`release_v130_nonadmin_ui_diagnostics.txt`、`release_v130_virtual_diagnostics.txt`、`release_v130_virtual_ledger.json`、`release_v130_usb_core_check.txt`、`release_v130_uac_check.txt`。
