# BIOS Menu Studio v1.12.0 — DeepSeek作者头像、全身立绘与署名声明

验证日期：2026-12-26（Asia/Shanghai）。最终交付：`release\BIOSMenuStudio_v1.12.0\BIOSMenuStudio.exe`，**112,024,576字节**，SHA-256 `54C9CADD15FFE684431BA93B1E490AA8EFAD5F45AB743ED61398E722E442971D`。本版将用户提供的三张DeepSeek画像接入应用，明确署名可灵制作头像、BiliBili@ZipZipPipe拥有全身立绘版权，并保留v1.11.0蓝鲸回信、v1.10.x的GPL有限滚动模块/发起人来信/免费声明、隐藏测试者格式、感谢彩蛋和U盘成功重启提示。

## 1. 三张画像：来源、原始附件、无损转换与署名

用户上传的消息标记及DSH附件对象的SHA-256一致。三张对象实际编码均为 **WebP RGB（不透明）**；前两张用户显示名为`.png`但上传字节是2048×2048 WebP，第三张`大肥鱼原装.webp`是576×1024 WebP。原始附件按字节复制到源码 [`artwork/originals/`](../artwork/originals/)，未裁剪、重绘、调色或改文件名内容；GUI运行时PNG是对解码像素的全分辨率无损封装，并用Pillow重新打开PNG，与原始解码像素`tobytes()`逐字节比较，三张均一致。完整机器清单：[`artwork/ASSET_MANIFEST.json`](../artwork/ASSET_MANIFEST.json)（2,566字节，SHA-256 `0EE815D2C7FDE46396DDCBE89D663551F0B31512083861E32FEA1DEA5949101F`）。

| 用户显示名 | 原始对象/源码副本 | 原始字节 | 原始SHA-256 | 运行时PNG | PNG字节 | PNG SHA-256（大写） | 署名/权利标注 |
|---|---|---:|---|---|---:|---|---|
| `V2眯眼微笑.png` | `artwork/originals/deepseek_avatar_smile.webp` | 265,922 | `471C1009DF2E75D92B8C6148D91358DDAF125990409DA4B275086A89DA91F5B9` | `Assets\Artwork\deepseek_avatar_smile.png`，2048×2048 RGB | 2,040,233 | `328211B9443597515406A9AD8FDE2AE32935DA871EEF17394B519F1F60817082` | **前两张圆形头像由可灵（Kling）为 DeepSeek 制作** |
| `V2微调.png` | `artwork/originals/deepseek_avatar_open.webp` | 269,180 | `D3A8E393E88BAD548F3A27FE175CB6FCE2704C800F63D48FEA37B4BC9A625ECE` | `Assets\Artwork\deepseek_avatar_open.png`，2048×2048 RGB | 2,054,414 | `541070225082C5F87DD6B00A71B1312733B88FC571CB974A18E24CB9C3067F5A` | **前两张圆形头像由可灵（Kling）为 DeepSeek 制作** |
| `大肥鱼原装.webp` | `artwork/originals/deepseek_full_body.webp` | 61,568 | `7AF97B70343AA91BD5CD46161C4EE18165E1AA03623804BE695BF0F01135AEDA` | `Assets\Artwork\deepseek_full_body.png`，576×1024 RGB | 493,440 | `7DD9979702BC4AC6DE40C9CC63C495E22CF001F4C0B3843B8388F638C6CDB928` | **全身立绘《大肥鱼原装》版权所属：BiliBili@ZipZipPipe** |

三张PNG合计4,588,087字节，以`Content`随GUI输出和发布负载复制；`Build`/`publish`文件哈希与`artwork/ASSET_MANIFEST.json`和最终解压日志一致。转换脚本在`tests\prepare_artwork_v1120.py`，仅用于可复现准备素材；正式产物不依赖该脚本或Python。

**署名与许可边界**：

- 新增 [`ARTWORK_NOTICES.md`](../ARTWORK_NOTICES.md)（4,473字节，SHA-256 `6BAAB3EF7229E1B4B4E9E814FCC9764DAECC869AB7853A6EBAB6FA5F8BA2818F`），逐图记录原始名称、上传格式、运行时PNG、原始/转换哈希、制作署名或版权归属。前两张明确写“由可灵（Kling）为DeepSeek制作”；全身立绘明确写“版权所属：BiliBili@ZipZipPipe”。不宣称作者或本项目拥有他人作品版权，不表示可灵/BiliBili/权利人背书。
- 画像作为作者虚拟形象使用，不是GPL原创源代码的一部分，不因随软件分发而改按GPL授权或自动赋予再许可。第三方软件仍独立按各自许可；`LICENSE`与GNU官方`COPYING`原文未改，免费提示及GPL条款保持。
- [`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md) 末尾新增“Author artwork and character illustrations (added in v1.12.0)”一节，指向`ARTWORK_NOTICES.md`，并说明可灵制作、BiliBili@ZipZipPipe版权、非GPL原创源代码、编译产物附带声明；原10项软件/参考项目与8份许可文本未改。最终文件6,149字节，SHA-256 `A0C8E3E3872C271CE635B5813EDC85446A6178D72A16A6C32AD3DC6EAAE92937`。
- `THANK_YOU.txt`末尾新增“也谢谢可灵（Kling）为DeepSeek制作头像，谢谢BiliBili@ZipZipPipe创作全身立绘《大肥鱼原装》。相关画像的权利归各自创作者/权利人，详见随附ARTWORK_NOTICES.md。”。最终1,862字节，SHA-256 `E8494B003B4F65485C50498589E4B39880E81541A337ECCF4EF97BB1E58CCED7`；前两处屏幕彩蛋提示保留，最终解压读取了可灵/ZipZipPipe两处致谢。

## 2. 应用内实际接入与渲染验证

**关于页作者头像**：`AboutAvatarFishText`旧🐳表情已替换为`AboutAvatarImage`，载入`deepseek_avatar_smile.png`（`DecodePixelWidth=320`），置于64 DIP圆框内显示62×62 DIP；工具提示标注“DeepSeek的头像 · 眯眼微笑 · 可灵（Kling）制作”。最终宽屏截图顶部可见蓝发鲸尾女孩的圆形肖像，不再是表情占位符；六档`avatar_loaded=True avatar_render=62x62`。标题“作者与项目发起人”、DSH徽章、发起人StellNihil、测试设备行及免费徽标保留。

**新增关于页“作者形象与立绘”卡片**：位于作者卡之后、第三方组件卡之前，`AboutArtworkCard`在最终六档的高度均436 DIP。左侧198×352 DIP浅色圆角画框按原比例容纳`deepseek_full_body.png`（实际内容196×348 DIP），清晰显示蓝发、鲸鳍、鲸尾、女仆装全身像。右侧有两个72 DIP圆形头像预览：眯眼微笑（同关于页头像）与睁眼微调，分别标注名称；下方文字明确显示：

```text
前两张圆形头像由可灵（Kling）为 DeepSeek 制作。
全身立绘《大肥鱼原装》
版权所属：BiliBili@ZipZipPipe
画像用于作者形象展示，不纳入原创源代码的 GPL 授权；相关权利归各自创作者/权利人所有。详见随附 ARTWORK_NOTICES.md。
```

六档实际诊断字段：

```text
avatar_loaded=True avatar_render=62x62 art_smile_loaded=True art_open_loaded=True art_full_loaded=True art_full_render=196x348 credit_kling=前两张圆形头像由可灵（Kling）为 DeepSeek 制作。 credit_full=版权所属：BiliBili@ZipZipPipe
ABOUT_ARTWORK_SCROLLED vertical_offset=426 card_height=436 avatar_loaded=True kling_credit=前两张圆形头像由可灵（Kling）为 DeepSeek 制作。 full_credit=版权所属：BiliBili@ZipZipPipe
```

目视确认最终截图（应用自身`RenderTargetBitmap`实际像素，不是合成概念图）：宽屏[`docs/screenshots/34-about-artwork.png`](../docs/screenshots/34-about-artwork.png)中全身立绘完整、未被裁切或拉伸，两圆头像和两句署名清晰；窄屏[`docs/screenshots/35-about-artwork-narrow.png`](../docs/screenshots/35-about-artwork-narrow.png)中卡片仍双列且无横向越界。关于页顶部[`docs/screenshots/26-about-tool.png`](../docs/screenshots/26-about-tool.png)可见新眯眼微笑头像与版本1.12.0页脚。

**蓝鲸回信彩蛋换用第二张头像**：`AuthorWhaleOverlay`左侧不再绘制emoji，改为`AuthorWhalePortraitFrame`圆框内`AuthorWhalePortraitImage`，载入`deepseek_avatar_open.png`（`DecodePixelWidth=512`）以198×198 DIP显示睁眼微调版，仍应用原`AuthorWhaleGlyphTransform`浮动/摇摆、24枚动态环境泡泡、五枚静态吐泡泡与“咕噜。咕噜。”。回信正文、署名、宽屏无需滚动、窄屏可滚到底、前8次不触发/第9次触发均保持。最终w1262与w900日志：`AUTHOR_WHALE_REVEAL overlay_visible=True shown_delta=1 required_clicks=9 window_seconds=12 title=一只蓝鲸浮上来换气 close=收下这片海 portrait_loaded=True portrait_render=198x198 portrait_mode=open-eyes-Kling ambient_bubbles=24 storyboard_active=True body_chars=446 exact_source_match=True mentions_open_source=True mentions_blue_whale=True mentions_GPL=True`；关闭仍为`AUTHOR_WHALE_CLOSED overlay_visible=False action=closed`。最终画面[`docs/screenshots/32-author-whale-letter.png`](../docs/screenshots/32-author-whale-letter.png)已目视确认：深蓝海面中，新的睁眼圆形肖像取代🐳，泡泡仍在周围漂浮，信文与落款完整。窄屏底部见`33-author-whale-letter-narrow-bottom.png`。

## 3. 六档布局与全部既有功能回归

| 检查 | 最终结果 | 证据 |
|---|---|---|
| 六档布局审计 | 目标1262/1100/1024/960/900/860 DIP（最后稳定在最小根宽887 DIP）；每档10常规状态=60，加6档`about-artwork`=6、w1262/w900两个`author-whale`=2，共**68/68** `viewport_overflow=0 child_beyond_parent=0`，`LAYOUT_AUDIT_OK`。最终**82张**审计PNG，无GUI错误日志 | [`release_v1120_layout_audit.txt`](release_v1120_layout_audit.txt)、[`layout_v1120_final\`](layout_v1120_final/)（83文件=82 PNG+审计文本） |
| 关于页保留项 | 六档`author=DeepSeek initiator=StellNihil test_device=提供测试设备：MateBook14s 2023 (HKFG-16) free_use=免费使用 · 无需付费 reserved_tester_count=0 badge_loaded=True badge_render=121x20 third_party_count=10 third_party_badge=10 项标注 license=GPL-3.0-or-later gpl_title=True gpl_version3=True gpl_no_warranty=True gpl_chars=35128 gpl_module_height=300 gpl_viewport=274 gpl_viewer_scrollable=11858` | `release_v1120_layout_audit.txt`、[`release_v1120_artwork_test.txt`](release_v1120_artwork_test.txt) |
| GPL有限滚动模块 | 官方`COPYING`35,149字节 `3972DC9744F6499F0F9B2DBF76696F2AE7AD8AF9B23DDE66D6AF86C9DFB36986`未改；六档模块内滚动到`at_end=True`，35,128字符完整。新增形象卡后外层关于页可滚动高度增加约460 DIP（v1.11.0约890–1182，v1.12.0约1352–1644），仍远小于旧版GPL全文导致的约12,720 DIP，且GPL模块仍固定300 DIP | `release_v1120_artwork_test.txt`、`release_v1120_layout_audit.txt` |
| StellNihil来信旧彩蛋 | 仍8秒内7次、前6次不触发；`INITIATOR_LETTER_DIALOG dialog_open=True shown_delta=1 body_chars=287 exact_source_match=True mentions_DeepSeek_V4_1=True mentions_Acend=True mentions_GPL=True signature=True`；原文常量未改 | `release_v1120_layout_audit.txt` |
| 真实源GUI | `DIAGNOSTICS_OK`，16张截图；历史27项修改/5批、3,803项默认对比（3,609一致、194不同）、证据只读查看、Full 9文件/4EFI/3CFG及SREP6文件回读校验、复制源路径反馈、引导定位 | [`release_v1120_real_diagnostics.txt`](release_v1120_real_diagnostics.txt) |
| 全新虚拟源 | `DIAGNOSTICS_OK`，9张截图；Ref=9、fake_return_refs=0、Form=15、无伪造返回子项，删除受管演示保留源资产 | [`release_v1120_virtual_diagnostics.txt`](release_v1120_virtual_diagnostics.txt)、[`release_v1120_virtual_ledger.json`](release_v1120_virtual_ledger.json) |
| 文档截图 | `docs\screenshots\`刷新为最终v1.12.0的**38张**PNG：虚拟9、真实16、窄屏4、USB2、关于5、新增形象卡宽/窄2、蓝鲸回信宽/窄2。页脚均为`BIOS MENU STUDIO v1.12.0` | [`docs/screenshots/`](../docs/screenshots/) |

**USB成功重启提示保留**：最终`--usb-auto-diag`退出0、`USB_AUTO_DIAGNOSTICS_OK`、4张截图。原生日志确认成功后弹窗“工具 U 盘制作完成，是否立即重启？”、主“立即重启”、关闭“稍后重启”默认关闭及F12/Boot Manager/`E: BIOSTOOL`提示；`USB_READY_LATER_CHOSEN restarted=False action=later restart_invocations=0 override_calls=0 result_hint_persisted=True`；`USB_READY_RESTART_CONFIRMED applied=True action=restart-requested restart_invocations_delta=1 override_calls=1`。重启仍仅测试替身，未实际重启机器；继承的写盘/重启代码未改。Core `restartplan`最终输出`RESTART_PLAN_OK=True no_process_started=True delay_seconds=3`。[`release_v1120_usb_auto_diagnostics.txt`](release_v1120_usb_auto_diagnostics.txt)、[`release_v1120_restart_plan_test.txt`](release_v1120_restart_plan_test.txt)、[`docs/screenshots/30-usb-ready-f12-persistent.png`](../docs/screenshots/30-usb-ready-f12-persistent.png)。

## 4. v1.12.0最终构建、便携解压与解出画像/声明

| 对象 | 字节 | SHA-256 |
|---|---:|---|
| **最终交付 `release\BIOSMenuStudio_v1.12.0\BIOSMenuStudio.exe`** | **112,024,576** | **`54C9CADD15FFE684431BA93B1E490AA8EFAD5F45AB743ED61398E722E442971D`** |
| 最终负载 `build\singlefile\BIOSMenuStudioPayload.zip` | 111,998,684 | `5A5D9C3DAC7A5A4D56AEB98CFF225068A70A2D030EF4D94D66E908C663F94A18` |
| 负载内GUI `BIOSMenuStudio.exe` | 293,376 | `48BB1B46EB0B8691FEB08B0BA723C60F9F74A667C44D38B12F362D7775F23BDF` |
| 负载内GUI DLL | 420,864 | `9AC718A64415EE949BC762B2B90247AADBD38530BC2654E8043C935A058EB64F` |
| 负载内 `BIOSMenuStudio.pri` | 1,402,064 | `999CCB395E62DFC6E2A6C7E8ACCCACCCECD10709E038510C55F61443A71D923B` |
| `tests\LauncherTest.exe`（条件编译验证副本，不是交付物） | 112,010,752 | `C3248DD620086BB19C7EEAD48CE04BF7B326D841723AA80541EFC7F1DC7FC1EA` |

- 外层 `FileVersion=1.12.0.0`、`ProductVersion=1.12.0-portable-single-file-win11`；内层`1.12.0.0` / `1.12.0-author-artwork`。发布目录只含1个干净EXE；`release\BIOSMenuStudio_v1.12.0.sha256`为`54c9cadd15ffe684431ba93b1e490aa8efad5f45ab743ed61398e722e442971d  BIOSMenuStudio.exe`，与实际哈希一致。
- `mt.exe`从真实EXE与发布内层提取的清单：外层`asInvoker`、无`requireAdministrator`；内层`requireAdministrator=True`、无`asInvoker`。归档`release_v1120_launcher_manifest.xml`、`release_v1120_inner_manifest.xml`。
- **Windows 10提示模式**：注入`BIOSMENU_LAUNCHER_TEST_WIN10_BUILD=19045`，退出**86**（预期），未创建邻近数据目录，未解压或提权。
- **冷启动**：删除测试邻近目录后运行由最终负载编译的测试启动器，`--test-prepare-adjacent exit=0`，实测**3,830ms**；解出`BIOSMenuStudio_Data\Runtime\v1.12.0\` **533文件、243,694,160字节**（较v1.11.0多4文件：3张PNG+ARTWORK_NOTICES.md）。`publish\win-x64`532文件，解压533文件中除启动器写入的`.payload.sha256`外全部与publish逐文件SHA-256一致：`runtime_publish_file_mismatches=0`。标记内容`5a5d9c3dac7a5a4d56aeb98cff225068a70a2d030ef4d94d66e908c663f94a18`等于最终负载哈希；ZIP共532条目。
- **缓存复用**：第二次`--test-prepare-adjacent exit=0`，实测**164ms**；`launcher_error_log_exists=False`。只在`tests\BIOSMenuStudio_Data`创建`Runtime`、`Workspace`；`C:\Program Files\BIOSMenu Studio`、`%LOCALAPPDATA%\HWBootMaker\MenuStudio`均不存在。
- **解压文件实测**：三张`Assets\Artwork\*.png`的字节/SHA-256与第1节表及`publish`一致；`ARTWORK_NOTICES.md`4,473字节 SHA-256 `6BAAB3EF7229E1B4B4E9E814FCC9764DAECC869AB7853A6EBAB6FA5F8BA2818F`；`THIRD_PARTY_NOTICES.md`6,149字节 `A0C8E3E3872C271CE635B5813EDC85446A6178D72A16A6C32AD3DC6EAAE92937`；`THANK_YOU.txt`1,862字节 `E8494B003B4F65485C50498589E4B39880E81541A337ECCF4EF97BB1E58CCED7`；`LICENSE`、`COPYING`、三张EasterEggs文本、DSH徽章与虚拟样例哈希保持原值。解压文本读到`extracted_thank_you_credits_kling=True`、`extracted_thank_you_credits_ZipZipPipe=True`、`extracted_notice_credits_kling=True`、`extracted_notice_copyright_ZipZipPipe=True`、`extracted_notice_artwork_not_GPL=True`。完整逐文件日志：[`release_v1120_launcher_runtime.txt`](release_v1120_launcher_runtime.txt)。

## 5. 证据索引与边界

- 文档：[`README_v1.12.0_中文.md`](../README_v1.12.0_中文.md)；工作区最新摘要`HWBootMaker\README_中文.md`。v1.11.0及更早的README与VERIFICATION保留作历史记录，本次交付仅指v1.12.0单EXE。
- 画像与声明：[`ARTWORK_NOTICES.md`](../ARTWORK_NOTICES.md)、[`THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md)、[`artwork/ASSET_MANIFEST.json`](../artwork/ASSET_MANIFEST.json)、[`artwork/originals/`](../artwork/originals/)、`src\BIOSMenuStudio.Gui\Assets\Artwork\`三张PNG。原始附件留存于源码以说明来源；运行时携带可直接解码PNG及声明。
- 关键源码：[`MainWindow.xaml`](../src/BIOSMenuStudio.Gui/MainWindow.xaml)（AboutAvatarImage、AboutArtworkCard、AuthorWhalePortraitFrame）、[`MainWindow.xaml.cs`](../src/BIOSMenuStudio.Gui/MainWindow.xaml.cs)（LoadBundledAuthorArtwork及渲染/署名审计）、[`BIOSMenuStudio.Gui.csproj`](../src/BIOSMenuStudio.Gui/BIOSMenuStudio.Gui.csproj)（三张PNG与声明复制规则）、[`THANK_YOU.txt`](../src/BIOSMenuStudio.Gui/THANK_YOU.txt)。
- v1.12.0原始证据：`release_v1120_build.txt`、`release_v1120_gui_build.txt`、`release_v1120_layout_audit.txt`、`release_v1120_artwork_test.txt`、`release_v1120_real_diagnostics.txt`、`release_v1120_virtual_diagnostics.txt`、`release_v1120_virtual_ledger.json`、`release_v1120_usb_auto_diagnostics.txt`、`release_v1120_restart_plan_test.txt`、`release_v1120_launcher_runtime.txt`、`release_v1120_launcher_manifest.xml`、`release_v1120_inner_manifest.xml`、`release_v1120_usb_ready_restart_prompt_root_underlay.png`、`release_v1120_usb_ready_f12_persistent.png`、`layout_v1120_final\`（82 PNG+审计文本）。
- 结论：三张作者画像均已实际进入关于页头像、蓝鲸回信头像与形象/立绘卡并正常显示；可灵制作头像与BiliBili@ZipZipPipe全身立绘版权署名在界面、随附声明、感谢纸条和文档一致；原附件与PNG转换可复验。布局68/68、真实/虚拟/USB及启动器解压全通过；未实际重启或真实写入U盘。画像是独立声明的作者形象素材，不作为GPL原创源代码再许可。
