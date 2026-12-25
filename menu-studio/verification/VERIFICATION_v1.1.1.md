# BIOS Menu Studio v1.1.1 — 动画与精简验证

## Release 身份

```text
BIOSMenuStudio.exe       292,864 bytes  DE2CA3E4875C293DC84FE04B5CB77717E897AA5BE3BCC4486E26F1BB08635BB6
BIOSMenuStudio.dll       281,088 bytes  0072337AC8571648D378C10515CD9DCA5FFB8321D5B7F40618A17B56D82CBF95
BIOSMenuStudio.Core.dll   88,576 bytes  379086624BD331C57EA91C31C359ED2FCCDE296300AEF49096B9EF4A6DC0956E
BIOSMenuStudio.pri      1,377,992 bytes ADE70EB7F34070C1253342CE663096FB4E92FE3E4EE539FF10233E42C9E056FF
engine\BIOSMenuCore.exe  9,930,820 bytes 32FA1BE3DEE71ECC2BF90682FD94674682AF15926CF6DEB54AC46C67190F3F80
engine\HWBootMaker.exe  9,942,999 bytes 2E528BDFCD1C6412C5C21729D7C8B264FDA1C951637B48AB1DD90141B12A09E3
VirtualDemo_BIOS_1.0     91,718 bytes    F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122
```

GUI版本1.1.1.0 / 1.1.1-menu-animations；自包含x64 Release。构建脚本成功。

## 动画

WinUI Storyboard实现：

- 页面滑入+淡入：进入子菜单从右(+42px)滑入；返回从左侧(-42px)滑入；切换页签按页签顺序决定方向；搜索从右滑入。淡入约220ms、位移约280ms，CubicEase。
- 顶部临时提示：`切换页签 · 高级`、`进入 · 表单名`、`返回 · 表单名`、`已定位 · 表单名`。淡入120ms，停留到约900ms，1250ms淡出；`IsHitTestVisible=false`不阻挡点击。
- 初次载入、切源/引导/生成页会停止未完成动画，避免残留透明或覆盖。

Release虚拟诊断（`release_v111_virtual_diagnostics.txt`）：

```text
ANIMATION_TAB cues=1 toast_visible=True toast_text=切换页签  ·  高级
NAV_ANIMATION_CUES_TOTAL=3
```

Release真实1.15诊断（`release_v111_real_diagnostics.txt`）：

```text
ANIMATION_TAB cues=1 toast_visible=True toast_text=切换页签  ·  Boot
ANIMATION_SEARCH cues=2 toast_visible=True toast_text=已定位  ·  CPU Configuration
NAV_ANIMATION_CUES_TOTAL=2
```

最终截图 `02-virtual-advanced.png` 与 `07-real-search-hyper-threading.png` 在动画中途由真实Release窗口渲染，可见顶部路径提示气泡；页面内容清晰、无重叠。`RenderTargetBitmap`为静态帧，运动通过Storyboard日志与可见过渡提示验证。

## 删除重复说明

- 标题栏右侧“每个固件一套独立菜单 · 按真实结构浏览”已删除。
- 右下角只保留 `BIOS MENU STUDIO v1.1.1`，版本号后的功能说明已删除。
- 首次引导保留一次简短三步说明；主界面不重复长说明。
- 最终Release截图中已目视确认以上内容。

## v1.1功能回归

- 首启引导可见，选择虚拟演示后 `guideCompleted=True`；模拟值Performance持久化；删除受管源成功且原始资源不动。
- 真实1.15：8 FormSet、4460问题、8283选项，真实源只读模拟被拒绝。
- 候选：C6D已验证、C1未验证且无确认被拒。
- GUI实际重新生成Full和SREP：Full 9文件（4EFI+3配置+清单+README），SREP 6文件（1EFI+3配置+清单+README）。Release退出后独立SHA-256重算：9/9 MATCH、6/6 MATCH，0错误日志、退出码0。
- 完整截图11张：`docs/screenshots`。
