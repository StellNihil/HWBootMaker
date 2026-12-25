# BIOS Menu Studio v1.12.1 — 作者画像移入彩蛋与高清微调立绘替换

验证日期：2026-12-26（Asia/Shanghai）。最终交付：`release\BIOSMenuStudio_v1.12.1\BIOSMenuStudio.exe`，**113,705,472字节**，SHA-256 `EF116C4AF6B4CCB0415E3CAA5A167D497E24B4DFC0B18A69CB00C7E1A18315F2`。本版根据用户反馈撤下v1.12.0在关于页公开展示的“作者形象与立绘”画廊，将完整作者形象收回蓝鲸回信彩蛋；用用户新提供的微调画风高清全身照`V2全身照.png`替换旧立绘，**原版权归属不变：BiliBili@ZipZipPipe**。可灵头像是关于页唯一公开展示的作者画像，编辑身份与所有既有功能保留。

## 1. 公开界面：恢复低调，只留圆形头像与一行署名

- **撤下公开画廊**：从 `MainWindow.xaml` 彻底删除`AboutArtworkCard`整张卡片（含大图、两枚头像预览、标题、介绍和公开版权卡）；不是简单折叠或隐藏。关于页顺序恢复为身份卡→作者与发起人卡→第三方组件卡→开源许可卡，与v1.11.0同样紧凑，没有公开的全身立绘或作者形象展厅。
- **保留公开头像**：关于页“作者与项目发起人”卡片中`AboutAvatarImage`加载可灵（Kling）为DeepSeek制作的圆形“V2眯眼微笑”PNG，64×64 DIP圆形外框内显示62×62 DIP。它是本版关于页唯一实际显示的画像。
- **保留小字署名**：DSH徽章右侧增加不喧宾夺主的小字`AboutAvatarCreditText`：“头像：可灵（Kling）为 DeepSeek 制作”。六档实际读取`avatar_credit=头像：可灵（Kling）为 DeepSeek 制作`，并与`badge_loaded=True`同行排布。
- 六档`ABOUT_UI`全部实测：`author=DeepSeek initiator=StellNihil test_device=提供测试设备：MateBook14s 2023 (HKFG-16) free_use=免费使用 · 无需付费 reserved_tester_count=0 avatar_loaded=True avatar_render=62x62 avatar_credit=头像：可灵（Kling）为 DeepSeek 制作 badge_loaded=True badge_render=121x20 third_party_count=10 third_party_badge=10 项标注 license=GPL-3.0-or-later gpl_title=True gpl_version3=True gpl_no_warranty=True gpl_chars=35128 gpl_module_height=300 gpl_viewport=274 gpl_viewer_scrollable=11858`。不再有`art_smile_loaded/art_open_loaded/art_full_loaded`等公开画廊字段。
- 最终[`docs/screenshots/26-about-tool.png`](../docs/screenshots/26-about-tool.png)已目视确认：版本1.12.1，作者头像是新的圆形肖像，下方一行可灵署名；卡片后立刻进入第三方组件，不再出现“作者形象与立绘”公开板块。外形卡公开截图`34-about-artwork.png`/`35-about-artwork-narrow.png`已从当前`docs\screenshots`移除，当前只有36张v1.12.1最终图（虚拟9、真实16、窄屏4、USB2、关于5）。
- 关于页外层GPL模块仍固定300 DIP且六档滚至`at_end=True`；移除画廊后外层可滚动高度从v1.12.0的约1352–1644 DIP回落到约904–1196 DIP（仅比v1.11.0多出头像署名的极小变化），不因画像重新拉长页面。

## 2. 彩蛋内：新高清微调立绘 + 睁眼小头像 + 原版权署名

**新图替换与无损转换**：用户上传的新附件`V2全身照.png`实际是 **1536×2720 RGB WebP，295,272字节**，SHA-256 `B8494163333610D5F7E518E60D67BF3FF5E124AAB26532867A715F3CC07B0365`，与DSH附件对象哈希一致。原始字节未改存为[`artwork/originals/deepseek_full_body_hd.webp`](../artwork/originals/deepseek_full_body_hd.webp)。为WinUI解码，按原像素做全分辨率无损PNG封装：[`Assets/Artwork/deepseek_full_body_hd.png`](../src/BIOSMenuStudio.Gui/Assets/Artwork/deepseek_full_body_hd.png)，**2,181,836字节**，SHA-256 `24E529C2B4CA826B7800D9D2E372F263917DA15E1C295F570859330383610B91`；重新解码PNG与原WebP的RGB像素`tobytes()`逐字节一致，`pixels_identical_after_conversion=true`，未裁剪、未调色、未重绘、未缩放。转换脚本`tests\prepare_artwork_v1120.py`同步更新，机器清单[`artwork/ASSET_MANIFEST.json`](../artwork/ASSET_MANIFEST.json)为3,071字节，SHA-256 `FC642485496E16DE553096F193CC29B4EE7C2EAFB909052560903D24295527C5`。

**仅彩蛋使用的界面**：最终`MainWindow.xaml`的`AuthorWhaleOverlay`保留应用内全窗口深海渐变、24枚动态环境泡泡、浮动/摇摆Storyboard与446字符原创回信。原先左侧的圆形头像已替换为`AuthorWhaleArtworkFrame`浅色圆角画框（206×358 DIP边框/白底、蓝色渐变光晕），内部`AuthorWhaleFullBodyImage`显示新高清全身照（198×350 DIP原比例，内容来自1536×2720 PNG，`DecodePixelWidth=768`）。右下叠放`AuthorWhalePortraitImage`，加载可灵制作的`deepseek_avatar_open.png`（68×68 DIP圆形小头像）；两只图片只在触发彩蛋的`ShowAuthorWhaleOverlay`后才可见。五枚静态吐泡泡、`咕噜。咕噜。`、回信、金色署名与关闭按钮仍保留。

**彩蛋内署名（实际可见并读出）**：底部新增`AuthorWhaleArtworkCreditText`，完整文字为：

```text
立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作
```

这同时保留了“前两张圆形头像由可灵（Kling）为DeepSeek制作”的原署名与“全身立绘仍属BiliBili@ZipZipPipe、原版权归属不变”的替换说明。最终w1262/w900均实测：

```text
AUTHOR_WHALE_BELOW_THRESHOLD clicks=8 count=8 overlay_visible=False shown_delta=0
AUTHOR_WHALE_REVEAL overlay_visible=True shown_delta=1 action=showing required_clicks=9 window_seconds=12 title=一只蓝鲸浮上来换气 close=收下这片海 full_body_loaded=True full_body_render=198x350 avatar_badge_loaded=True avatar_badge_render=68x68 artwork_credit=立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作 ambient_bubbles=24 storyboard_active=True body_chars=446 exact_source_match=True mentions_open_source=True mentions_blue_whale=True mentions_GPL=True
AUTHOR_WHALE_SCROLL viewport=848 scrollable_height=0 vertical_offset=0
AUTHOR_WHALE_CLOSED overlay_visible=False action=closed shown_total=1
```

- w900（900×708.5 DIP）最终为`scrollable_height=164`，可正常滚动到签名、底部联合署名和完整全文；`w900-10f-author-whale-letter-bottom.png`目视确认新全身照、右下睁眼小头像、版权/制作署名、回信落款全部显示。
- w1262（1262×848 DIP）最终经过边距微调后为**`scrollable_height=0`**：新全身照、右下小头像、全部回信、署名、底部联合画像署名一眼全见，无滚动条或裁切。最终画面[`docs/screenshots/32-author-whale-letter.png`](../docs/screenshots/32-author-whale-letter.png)（应用自身`RenderTargetBitmap`实际渲染像素）；窄屏底部[`docs/screenshots/33-author-whale-letter-narrow-bottom.png`](../docs/screenshots/33-author-whale-letter-narrow-bottom.png)。与截图对应的原始日志：[`release_v1121_artwork_in_egg_test.txt`](release_v1121_artwork_in_egg_test.txt)、[`release_v1121_layout_audit.txt`](release_v1121_layout_audit.txt)。
- 最终图片SHA-256与`artwork/ASSET_MANIFEST.json`、`publish\win-x64`和实际解压的运行时逐个核对一致。`full_body_loaded=True`验证新图加载，`full_body_render=198x350`验证等比显示尺寸，`avatar_badge_loaded=True avatar_badge_render=68x68`验证可灵小头像存在，`artwork_credit`逐字包含BiliBili@ZipZipPipe与可灵（Kling）。彩蛋仍是用户连续点击触发，不自动弹出、不写文件；真实鼠标事件与截图边界同v1.11.0。

## 3. 旧图停用、清单与声明更新

| 项目 | v1.12.1实际结果 |
|---|---|
| 当前眯眼微笑头像（公开） | 原封未动；`deepseek_avatar_smile.png` 2,040,233字节 SHA-256 `328211B9443597515406A9AD8FDE2AE32935DA871EEF17394B519F1F60817082`；原件`artwork/originals/deepseek_avatar_smile.webp`未改；可灵制作 |
| 当前睁眼头像（仅彩蛋） | 原封未动；`deepseek_avatar_open.png` 2,054,414字节 SHA-256 `541070225082C5F87DD6B00A71B1312733B88FC571CB974A18E24CB9C3067F5A`；原件`artwork/originals/deepseek_avatar_open.webp`未改；可灵制作 |
| 当前高清微调全身立绘（仅彩蛋） | **新替换** `deepseek_full_body_hd.png` 2,181,836字节 SHA-256 `24E529C2B4CA826B7800D9D2E372F263917DA15E1C295F570859330383610B91`；原件`artwork/originals/deepseek_full_body_hd.webp`295,272字节 `B8494163…07B0365`；BiliBili@ZipZipPipe，原版权归属不变 |
| v1.12.0旧全身照 | 旧PNG `deepseek_full_body.png`已从源码Assets、Debug输出、publish与运行时移除；旧原始WebP仅移存[`artwork/superseded/deepseek_full_body_v1.webp`](../artwork/superseded/deepseek_full_body_v1.webp)（61,568字节，SHA-256 `7AF97B70343AA91BD5CD46161C4EE18165E1AA03623804BE695BF0F01135AEDA`）作历史，不在发布负载/界面。最终`old_fullbody_in_payload=0`、`extracted_old_fullbody_png_exists=False`、`extracted_new_fullbody_hd_png_exists=True` |
| 三张当前PNG合计 | 2,040,233 + 2,054,414 + 2,181,836 = **6,276,483字节**；组成运行时/单文件内容；`publish\win-x64\Assets\Artwork`不再含旧PNG |
| [`ARTWORK_NOTICES.md`](../ARTWORK_NOTICES.md) | 更新至v1.12.1：**6,160字节**，SHA-256 `1AB0AD64E27382D1A355194469310966D60CB037CC5FF5A2EA98552E66074E2C`。明确公开关于页仅头像/一行署名，高清全身照与睁眼头像**仅在隐藏彩蛋内**展示；新图原件/PNG哈希、旧图停用、原版权归属BiliBili@ZipZipPipe不变、非GPL资产边界 |
| [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md) | 画像交叉引用更新为新高清图替换旧图、原版权仍BiliBili@ZipZipPipe、仅在隐藏彩蛋展示；**6,396字节**，SHA-256 `9456E78161EB1B35FBBE347CD7EB97455D2471B57A9151312942DD7834F41008`。原软件许可表/8份许可文本未改 |
| [`THANK_YOU.txt`](../src/BIOSMenuStudio.Gui/THANK_YOU.txt) | **1,943字节**，SHA-256 `7572D72E8686D9A5B7287B7B0CA5B1FFB0E2363A0F2BA67A2AAA63814451F1B6`。作者提示增加“裙角还藏着一幅新的立绘”，致谢可灵制作头像、BiliBili@ZipZipPipe创作《大肥鱼原装》及高清微调版且原版权归属不变。最终解压读到`extracted_thank_you_whale_hint=True`、`extracted_thank_you_credits_kling=True`、`extracted_thank_you_credits_ZipZipPipe=True` |
| GNU/项目许可 | `COPYING`35,149字节 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`、`LICENSE`1,751字节 `F525B343F8CE367AC36B15EC98A7901E538EB1BC2AB29E164E2041238C727C23`未改。画像不是GPL原创源代码一部分，不因随程序分发改按GPL授权 |

## 4. 最终布局与功能回归

| 检查 | 最终结果 | 证据 |
|---|---|---|
| 六档布局 | 目标1262/1100/1024/960/900/860 DIP（最后稳定于最小根宽887 DIP）；每档10常规状态=60，加w1262/w900两个高清立绘覆盖层=2，共**62/62** `viewport_overflow=0 child_beyond_parent=0`，`LAYOUT_AUDIT_OK`；**76张**审计PNG，无GUI错误日志。`art_layout`为空——关于页不再有公开立绘卡的审计画面 | [`release_v1121_layout_audit.txt`](release_v1121_layout_audit.txt)、[`layout_v1121_final\`](layout_v1121_final/)（77文件） |
| 高清彩蛋覆盖层 | w1262/w900均`viewport_overflow=0 child_beyond_parent=0`；公开页六档`avatar_loaded=True avatar_credit=头像：可灵…`；`author-whale`两档`AUTHOR_WHALE_REVEAL`全通过，`full_body_render=198x350`、`avatar_badge_render=68x68`、`ambient_bubbles=24`、正文逐字符匹配446；一个关闭后动作`closed` | `release_v1121_artwork_in_egg_test.txt`、`layout_v1121_final\` |
| GPL/署名/旧彩蛋保留 | 六档`ABOUT_UI`作者、发起人、设备、免费提示、GPL-3.0-or-later、GPL有限模块（300 DIP/35,128字符/滚到底）均通过；`INITIATOR_LETTER_DIALOG dialog_open=True shown_delta=1 body_chars=287 exact_source_match=True`原文不变 | `release_v1121_layout_audit.txt` |
| 真实源GUI | `DIAGNOSTICS_OK`，16张截图；历史27项/5批、3,803项默认对比（3,609同/194异）、证据只读查看、Full 9文件/4EFI/3CFG和SREP回读校验、复制路径反馈、引导定位 | [`release_v1121_real_diagnostics.txt`](release_v1121_real_diagnostics.txt) |
| 全新虚拟源 | `DIAGNOSTICS_OK`，9张截图；Ref=9、fake_return_refs=0、Form=15，删除受管演示保留源资产 | [`release_v1121_virtual_diagnostics.txt`](release_v1121_virtual_diagnostics.txt)、[`release_v1121_virtual_ledger.json`](release_v1121_virtual_ledger.json) |
| 文档截图 | `docs\screenshots\`为最终v1.12.1的**36张**PNG，页脚v1.12.1；旧的公开画廊截图已移除，32/33为新高清彩蛋真实画面；`34-about-artwork.png`/`35-about-artwork-narrow.png`不在当前docs | [`docs/screenshots/`](../docs/screenshots/) |

**USB成功重启提示保留**：最终`--usb-auto-diag`退出0、`USB_AUTO_DIAGNOSTICS_OK`、4张截图；原生日志确认成功后弹窗标题“工具 U 盘制作完成，是否立即重启？”、主“立即重启”、关闭“稍后重启”默认关闭及F12/Boot Manager/E: BIOSTOOL提示；`USB_READY_LATER_CHOSEN restarted=False action=later restart_invocations=0 override_calls=0 result_hint_persisted=True`；`USB_READY_RESTART_CONFIRMED applied=True action=restart-requested restart_invocations_delta=1 override_calls=1`，仍仅测试替身，未实际重启。Core `restartplan`最终通过`RESTART_PLAN_OK=True no_process_started=True delay_seconds=3`。[`release_v1121_usb_auto_diagnostics.txt`](release_v1121_usb_auto_diagnostics.txt)、[`release_v1121_restart_plan_test.txt`](release_v1121_restart_plan_test.txt)、[`docs/screenshots/30-usb-ready-f12-persistent.png`](../docs/screenshots/30-usb-ready-f12-persistent.png)。写盘/重启实现未改，自动化未真实写入U盘或重启机器。

## 5. v1.12.1最终构建、解压与旧图清除验证

| 对象 | 字节 | SHA-256 |
|---|---:|---|
| **最终交付 `release\BIOSMenuStudio_v1.12.1\BIOSMenuStudio.exe`** | **113,705,472** | **`EF116C4AF6B4CCB0415E3CAA5A167D497E24B4DFC0B18A69CB00C7E1A18315F2`** |
| 最终负载 `build\singlefile\BIOSMenuStudioPayload.zip` | 113,679,649 | `6CF30A164B78F86CDB64C4A6AE1A93E6C6C109D0C904D3775C3C258141E1F57E` |
| 负载内GUI `BIOSMenuStudio.exe` | 293,376 | `8BA0BC205350AFB3200CC930E46B4A344FAD67E96AED66FE95B6D3D6FA44726C` |
| 负载内GUI DLL | 419,328 | `CAC540588C1E446270050FEF4A5BD955537F59BF3475017E37FB0D01B9583927` |
| 负载内 `BIOSMenuStudio.pri` | 1,400,824 | `23C6E75F84DF87331D8164FE2DAB9777B684152B81B8B5CDF764A9825EE1E6E0` |
| `tests\LauncherTest.exe`（条件编译验证副本，不是交付物） | 113,691,648 | `8774DDE68FC417DDE72D92ED9891D1C66A1698738CDD659881156C798455F799` |

- 外层`FileVersion=1.12.1.0`、`ProductVersion=1.12.1-portable-single-file-win11`；内层`1.12.1.0` / `1.12.1-artwork-in-easter-egg`。发布目录只含1个EXE；`release\BIOSMenuStudio_v1.12.1.sha256`为`ef116c4af6b4ccb0415e3caa5a167d497e24b4dfc0b18a69cb00c7e1a18315f2  BIOSMenuStudio.exe`，与实际一致。
- `mt.exe`提取最终真实EXE清单：外层`asInvoker`、无`requireAdministrator`；内层`requireAdministrator=True`、无`asInvoker`。归档`release_v1121_launcher_manifest.xml`、`release_v1121_inner_manifest.xml`。
- Windows 10提示模式注入`BIOSMENU_LAUNCHER_TEST_WIN10_BUILD=19045`，退出**86**（预期），未创建数据目录、未解压或提权。
- 删除测试邻近目录后由最终负载编译的测试启动器冷启动`--test-prepare-adjacent exit=0`，实测**4,071ms**；解出`BIOSMenuStudio_Data\Runtime\v1.12.1\` **533文件、245,379,759字节**。`publish\win-x64`532文件；解压文件除启动器写入的`.payload.sha256`外逐文件SHA-256一致，`runtime_publish_file_mismatches=0`。标记`6cf30a164b78f86cdb64c4a6ae1a93e6c6c109d0c904d3775c3c258141e1f57e`等于最终负载哈希；ZIP负载532条目，`old_fullbody_in_payload=0`。
- 第二次缓存准备`exit=0`，实测**159ms**；`launcher_error_log_exists=False`。只创建`tests\BIOSMenuStudio_Data\Runtime`、`Workspace`；`C:\Program Files\BIOSMenu Studio`和`%LOCALAPPDATA%\HWBootMaker\MenuStudio`均不存在。
- **解压实证**：`extracted_old_fullbody_png_exists=False`、`extracted_new_fullbody_hd_png_exists=True`；新图PNG字节/SHA与清单一致；`ARTWORK_NOTICES.md`、`THIRD_PARTY_NOTICES.md`、`THANK_YOU.txt`哈希与源码/publish一致；`extracted_notice_credits_kling=True`、`extracted_notice_fullbody_hd_copyright=True`、`extracted_notice_hidden_in_easter_egg=True`、`extracted_notice_old_superseded=True`、`extracted_thank_you_whale_hint=True`、`extracted_thank_you_credits_kling=True`、`extracted_thank_you_credits_ZipZipPipe=True`。完整日志：[`release_v1121_launcher_runtime.txt`](release_v1121_launcher_runtime.txt)。

## 6. 证据索引与结论

- 文档：[`README_v1.12.1_中文.md`](../README_v1.12.1_中文.md)、[`README_中文.md`](../../README_中文.md)（工作区根README）、[`ARTWORK_NOTICES.md`](../ARTWORK_NOTICES.md)、[`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md)、[`artwork/ASSET_MANIFEST.json`](../artwork/ASSET_MANIFEST.json)。
- 关键源码：[`MainWindow.xaml`](../src/BIOSMenuStudio.Gui/MainWindow.xaml)（已删除AboutArtworkCard；AuthorWhaleArtworkFrame高清立绘/AuthorWhalePortraitImage睁眼小头像/AuthorWhaleArtworkCreditText署名；AboutAvatarCreditText）、[`MainWindow.xaml.cs`](../src/BIOSMenuStudio.Gui/MainWindow.xaml.cs)（只载入头像与彩蛋图片并审计实际渲染/署名）、[`BIOSMenuStudio.Gui.csproj`](../src/BIOSMenuStudio.Gui/BIOSMenuStudio.Gui.csproj)（PNG与声明复制规则）。
- v1.12.1证据：`release_v1121_build.txt`、`release_v1121_gui_build.txt`、`release_v1121_layout_audit.txt`、`release_v1121_artwork_in_egg_test.txt`、`release_v1121_real_diagnostics.txt`、`release_v1121_virtual_diagnostics.txt`、`release_v1121_virtual_ledger.json`、`release_v1121_usb_auto_diagnostics.txt`、`release_v1121_restart_plan_test.txt`、`release_v1121_launcher_runtime.txt`、`release_v1121_launcher_manifest.xml`、`release_v1121_inner_manifest.xml`、`release_v1121_usb_ready_restart_prompt_root_underlay.png`、`release_v1121_usb_ready_f12_persistent.png`、`layout_v1121_final\`（76 PNG+审计文本）。
- 结论：公开关于页不再陈列全身立绘/画像画廊，只保留可灵制作的圆形头像与一行署名；微调画风的新高清`V2全身照.png`已替换旧立绘，PNG像素与原件一致，旧图不再进入运行时或单EXE。完整立绘/睁眼头像仅存在彩蛋，并明确保留**BiliBili@ZipZipPipe原版权归属**与可灵头像制作署名。布局62/62、真实/虚拟/USB回归及解压全通过；画像仍独立于GPL原创源代码授权。v1.12.0及更早文件仅作历史记录，不是本次交付物。
