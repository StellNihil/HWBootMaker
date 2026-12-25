# BIOS Menu Studio v1.1.2 — 智能引导定位、右下通知与内联隐藏页签验证

## Release 身份

```text
BIOSMenuStudio.exe          292,864 bytes  535F8744D40BFB4AB3B738DA8E8356CBA73864325C480BC667C6A19142BEAA62
BIOSMenuStudio.dll          290,304 bytes  A335EA984C233C8F0234E9EC4E8B12F11640C72FD3A4F970C684A93FCF4A334E
BIOSMenuStudio.Core.dll      89,088 bytes  7BBED42C3F4559996A2159A71F4465C6A83A039BE94CF95CD60D2A02F91E0B96
BIOSMenuStudio.pri        1,377,720 bytes  8D083F6F740BEB3A0A59C42B3518B3CE0F536C3EF6BDE3E827A62663041DCBDF
engine\BIOSMenuCore.exe   9,930,028 bytes  06449A6BA970BD4E83AFBF56C3BD3C2E0E31B5E6C7DA0BCA9B34571324E1E0B2
engine\HWBootMaker.exe    9,942,999 bytes  2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
VirtualDemo_BIOS_1.0.vbios     91,718 bytes  F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122
```

GUI版本 `1.1.2.0` / `1.1.2-guide-highlight-and-notifications`，x64 WinUI 3自包含Release。`build_release.ps1`构建成功，日志 `rebuild_v1.1.2.txt`。虚拟和真实Release诊断均退出码0，无 `bms-gui-errors.log`。

## 1. 已有解析源时，“使用引导”智能定位并高亮

`MenuWorkspace.SourceRecord.IsHighlighted` 是只用于界面的 `[JsonIgnore]` 可通知属性，不写入台账。`HandleGuideRequestAsync` 按解析完成且菜单目录存在筛选可用源：

- 当前正在浏览的已解析源优先保持不变；否则优先选中真实已解析源，再回退虚拟源；已选但未显示的源会先读取菜单。引导覆盖层关闭，源记录滚动到可见位置。
- 所有已解析源出现青蓝描边和半透明底色；当前源仍保留普通选中态与主区内容。状态栏短暂显示“已有 N 个解析源 · 已在左侧源文件库高亮定位”。
- 高亮持续1250ms，短暂熄灭180ms，再亮450ms后清除，状态恢复为“源文件库就绪 · 已有 N 个解析源”。新的引导请求、选源、导入或生成页操作会使旧脉冲失效，不在之后误清除或改状态。
- 侧栏“使用引导”和引导页“已有源文件，直接进入源文件库”走同一智能定位逻辑；只有空库的“使用引导”才显示引导，空库的“直接进入”只关闭覆盖层。首次自动引导仍保留。

Release虚拟诊断 `release_v112_virtual_diagnostics.txt`（全新工作区）：

```text
FIRST_RUN_GUIDE_VISIBLE=true guide_completed_before=False
GUIDE_DISMISSED_VIA_VIRTUAL_DEMO guide_completed_after=True selected_virtual=True
GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=side_button guide_visible=False highlighted=1 ready=1 selected=VirtualDemo_BIOS_1.0.vbios.json selected_highlighted=True stayed_on_current=True generator_was_visible=False generator_visible=False guide_completed=True targets=VirtualDemo_BIOS_1.0.vbios.json
CAPTURE 11-guide-existing-source-highlight.png 2520x1584
GUIDE_HIGHLIGHT_PULSE_FINISHED highlighted_after=0 guide_visible=False status=源文件库就绪 · 已有 1 个解析源
GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=dismiss_button guide_visible=False highlighted=1 ready=1 selected=VirtualDemo_BIOS_1.0.vbios.json selected_highlighted=True guide_completed=True
GUIDE_DISMISS_HIGHLIGHT_PULSE_FINISHED highlighted_after=0 guide_visible=False status=源文件库就绪 · 已有 1 个解析源
```

Release真实1.15诊断 `release_v112_real_diagnostics.txt`（已有真实源和内置虚拟源，当时位于生成页）：

```text
GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=side_button guide_visible=False highlighted=2 ready=2 selected=HookeG_BIOS_P02-02W-0S3_1.15.exe selected_highlighted=True stayed_on_current=True generator_was_visible=True generator_visible=False guide_completed=True targets=HookeG_BIOS_P02-02W-0S3_1.15.exe;VirtualDemo_BIOS_1.0.vbios.json
GUIDE_HIGHLIGHT_PULSE_FINISHED highlighted_after=0 guide_visible=False status=源文件库就绪 · 已有 2 个解析源
GUIDE_EXISTING_SOURCES_LOCATE_LIBRARY entry=dismiss_button guide_visible=False highlighted=2 ready=2 selected=HookeG_BIOS_P02-02W-0S3_1.15.exe selected_highlighted=True guide_completed=True
GUIDE_DISMISS_HIGHLIGHT_PULSE_FINISHED highlighted_after=0 guide_visible=False status=源文件库就绪 · 已有 2 个解析源
```

截图 `11-guide-existing-source-highlight.png`：真实源与虚拟源两个条目均有青蓝高亮，主区仍是当前真实源的菜单，引导未出现，生成页已退出。`12-guide-dismiss-library-highlight.png` 为同一状态经“已有源文件，直接进入源文件库”路径的截图；该文件保留在诊断目录，不重复收入说明图。最终Release截图中目视确认高亮清晰、不遮文字、脉冲后状态栏已恢复。

## 2. 页面切换通知移到窗口右下角

`NavToast` 从页面内部移到 `RootGrid` 第1行最上层（`Canvas.ZIndex=120`），`HorizontalAlignment=Right`、`VerticalAlignment=Bottom`、右边距24、下边距18；它是窗口级独立覆盖层，不参与 `BrowserPanel` 的布局或滑入淡入Storyboard，`IsHitTestVisible=False` 不阻挡点击。

通知卡为深色圆角卡片，含应用图标、应用名和事件文案；从右侧28px滑入淡入，停留后淡出，总时长约1.45秒。页面仍从右侧或左侧按层级方向滑入+淡入；通知与页面动画分别由独立Storyboard驱动。

Release真实1.15实测（1260×792 DIP窗口）：

```text
ANIMATION_TAB cues=1 toast_visible=True toast_text=切换页签  ·  Boot toast_bounds_in_window=(957,686)-(1237,744) window=1260x792 bottom_right=True alignment=Right/Bottom toast_opacity=1.00 page_opacity=1.00 page_x=0.0
ANIMATION_SEARCH cues=2 toast_visible=True toast_text=已定位  ·  CPU Configuration toast_bounds_in_window=(957,686)-(1237,744) window=1260x792 bottom_right=True alignment=Right/Bottom toast_opacity=1.00 page_opacity=1.00 page_x=0.0
NAV_ANIMATION_CUES_TOTAL=2
```

Release虚拟诊断 `release_v112_virtual_diagnostics.txt`：

```text
ANIMATION_TAB cues=1 toast_visible=True toast_text=切换页签  ·  高级 toast_bounds_in_window=(957,686)-(1237,744) window=1260x792 bottom_right=True alignment=Right/Bottom toast_opacity=1.00 page_opacity=1.00 page_x=0.0
NAV_ANIMATION_CUES_TOTAL=3
```

`06-real-boot.png`、`07-real-search-hyper-threading.png` 和 `02-virtual-advanced.png` 可见右下角通知卡。通知贴近窗口右边与底边，主页面动画已完成时仍正常显示；`08-generator-options.png` 确认进入生成页后通知被清理，不残留覆盖。

## 3. 固件内隐藏菜单不再多一层级

移除 `HiddenTabsToggleButton`、`HiddenTabsGroup` 和独立 `HiddenTabsPanel`；所有 FormSet 页签都创建为 `VisibleTabsPanel` 的同排按钮。先按固件顺序排列默认可见页签，再在同一行追加隐藏页签。隐藏页签始终直接可见、可点击，样式为琥珀色文字/描边/底色、锁图标及“隐藏”徽标；选中时使用更亮的琥珀色底和亮黄描边。名称自带的“（隐藏）”并入统一徽标，工具提示仍包含完整状态和GUID。不再要求先展开、也不存在另一个分组标题或解锁状态条。

Release诊断：

```text
虚拟 hidden_tab_inline=true same_formset_row_buttons=6 expected_formset_tabs=6 hidden_tab_buttons=1 hidden_tab_selected=True hidden_tab_amber_highlight=True inspector_closed_for_navigation=True
真实 real_tabs_inline=true same_formset_row_buttons=8 expected_formset_tabs=8 hidden_tab_buttons=2
真实 search_hit=Advanced › CPU Configuration › Hyper-Threading hidden_formset=True options=2 conditions=2 default=Enabled
```

真实 `Main / Advanced / Security / Power / Boot / Exit` 与两个隐藏页 `Main / Advanced` 在 `06-real-boot.png` 中同排；虚拟中文页签与隐藏“工程调试”在 `02-virtual-advanced.png` 中同排。`04-virtual-hidden-formset.png` 可见隐藏页以琥珀色选中高亮；`07-real-search-hyper-threading.png` 与 `11-guide-existing-source-highlight.png` 可见搜索命中后隐藏 `Advanced` 页仍为琥珀选中高亮。

## 回归

- 首启引导可见，选择虚拟演示后 `guideCompleted=True`；模拟值 `Performance` 保存为1项；删除受控虚拟记录后记录和受管目录消失、内置资源仍在。
- 真实1.15：8 FormSet（6可见/2隐藏）、4460问题项、8283选项；真实源只读，模拟尝试被拒。候选 C6D 已验证默认选中，C1 未验证且无确认被拒，输出数保持0。
- GUI实际重新生成Full与SREP：Full 9文件（4EFI+3配置+清单+README），SREP 6文件（1EFI+3配置+清单+README）。Release退出后独立重算全部文件SHA-256：9/9、6/6匹配，0错误日志。原始固件 `HookeG_BIOS_P02-02W-0S3_1.15.exe` 仍在，虚拟源输出数为0。
- 最终Release截图共12张（`docs/screenshots/00`–`11`）；完整诊断和台账见 `release_v112_virtual_*`、`release_v112_real_*`。
