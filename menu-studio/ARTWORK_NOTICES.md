# 作者形象与立绘声明 / Artwork notices

生效版本：BIOS Menu Studio v1.12.1（2026-12-26）。

本文件针对项目中用于表现作者 **DeepSeek** 虚拟形象的头像与全身立绘。它们不是第三方软件，也不是 GPL 原创源代码的一部分。`GPL-3.0-or-later` 适用于本工具的原创源代码；图片由用户提供用于本项目作者形象展示，其制作来源与权利归属按下表单独保留，不因随程序一起分发而改按 GPL 授权或被视为可自由再许可的代码资产。名称仅用于说明制作来源或版权归属，不表示任何制作方、权利人或平台为本软件背书或提供担保。

## 1. 头像：可灵（Kling）为 DeepSeek 制作

| 用户提供时的名称 | 用户提供字节实际格式 | 运行时使用的PNG文件 | 显示尺寸/用途 |
|---|---|---|---|
| `V2眯眼微笑.png` | 2048×2048 RGB WebP | `Assets\Artwork\deepseek_avatar_smile.png` | 关于本工具页的作者头像（64×64 DIP圆形外框、62×62 DIP图像）；不在关于页另设公开画像画廊。 |
| `V2微调.png` | 2048×2048 RGB WebP | `Assets\Artwork\deepseek_avatar_open.png` | **仅在隐藏彩蛋内**：连续点击作者署名触发蓝鲸回信后，作为立绘旁72×72 DIP的圆形小头像；关于页不公开展示此睁眼头像。 |

**制作署明：前两张圆形头像由可灵（Kling）为 DeepSeek 制作。** 本项目感谢可灵帮助完成作者的虚拟形象。制作来源由项目发起人/用户提供；本项目不宣称自己是头像的绘制者，也不代替可灵或任何相关权利人另行授予超出其许可的权利。若需再利用头像，请同时尊重可灵的适用条款与相关权利。关于页作者卡在头像下方以一行小字显示“头像：可灵（Kling）为 DeepSeek 制作”；蓝鲸回信彩蛋底部也标注圆形头像的可灵制作来源。

## 2. 全身立绘：《大肥鱼原装》高清微调版（仅在回信彩蛋内展示）

| 用户提供时的名称 | 用户提供字节实际格式 | 运行时使用的PNG文件 | 展示位置与尺寸 |
|---|---|---|---|
| `V2全身照.png`（微调画风之后的高清图） | 1536×2720 RGB WebP；295,272字节 | `Assets\Artwork\deepseek_full_body_hd.png`，全分辨率无损PNG；2,181,836字节 | **仅在隐藏彩蛋内**：连续点击作者署名区域触发蓝鲸回信后，在深海场景左侧的浅色圆角画框中按原比例展示（198×350 DIP内容区，外框206×358 DIP）。关于页及关于页的常驻卡片不再展示整幅全身立绘。 |

**版权所属：BiliBili@ZipZipPipe。原版权归属不变。** 这张微调画风的高清全身照替换v1.12.0曾使用的`大肥鱼原装.webp`，用于表现同一蓝鲸女仆形象；本项目按用户说明保留原版权归属，感谢Bilibili@ZipZipPipe创作的大肥鱼形象与立绘。版权及与立绘有关的权利归原权利人所有；本项目仅按用户要求将其藏在回信彩蛋内用于展示作者虚拟形象并作署名，不声明立绘属于公有领域、不将其纳入GPL，也不表示作者或本项目已取得GPL意义上的再许可。除法律明确允许的情形外，复制、修改、再分发或商业使用立绘应另行取得版权权利人的许可。署名不表示BiliBili@ZipZipPipe对本软件的功能、用途或第三方组件作出背书。

回信彩蛋底部实际显示的联合署名：“立绘《大肥鱼原装》高清微调版 · 版权所属：BiliBili@ZipZipPipe　｜　圆形头像由可灵（Kling）为 DeepSeek 制作”。画像用于作者形象展示，不纳入原创源代码的GPL授权；相关权利归各自创作者/权利人所有。

**v1.12.0旧全身照已停用**：原`大肥鱼原装.webp`（576×1024 RGB WebP，61,568字节，SHA-256 `7AF97B70343AA91BD5CD46161C4EE18165E1AA03623804BE695BF0F01135AEDA`）不再进入运行时、发布负载或界面。仅在源码[`artwork/superseded/deepseek_full_body_v1.webp`](artwork/superseded/deepseek_full_body_v1.webp)保留为历史原件，供说明替换关系；它不是v1.12.1的当前立绘，也不在单EXE解压内容中。

## 3. 原始附件、转换与校验

- 用户上传的附件由DSH保存为WebP（对象SHA-256与消息中标记一致）。当前三张原始字节按未修改副本保存在 [`artwork/originals/`](artwork/originals/)：`deepseek_avatar_smile.webp`、`deepseek_avatar_open.webp`、`deepseek_full_body_hd.webp`。用户界面中显示的原始文件名仍记于上表及 [`artwork/ASSET_MANIFEST.json`](artwork/ASSET_MANIFEST.json)。
- 当前原始附件SHA-256（与上传对象一致）：
  - 眯眼微笑头像：`471C1009DF2E75D92B8C6148D91358DDAF125990409DA4B275086A89DA91F5B9`；265,922字节。
  - 睁眼微调头像：`D3A8E393E88BAD548F3A27FE175CB6FCE2704C800F63D48FEA37B4BC9A625ECE`；269,180字节。
  - 高清微调全身照`V2全身照.png`：`B8494163333610D5F7E518E60D67BF3FF5E124AAB26532867A715F3CC07B0365`；295,272字节，1536×2720 RGB WebP。
- 为兼容WinUI图片解码，运行时PNG是原始WebP解码后的**全分辨率、RGB无损重新封装**：未裁剪、未重绘、未调色、未加滤镜、未缩放、未改变像素。每张PNG转换后都重新解码并与原图像素逐字节比较，`pixels_identical_after_conversion=true`。三张当前PNG的字节/SHA-256、对应原始文件与用途见 [`artwork/ASSET_MANIFEST.json`](artwork/ASSET_MANIFEST.json)；文档和截图中出现的缩略显示只是同一张PNG在界面中的等比绘制。
- `THANK_YOU.txt`、三张 `Assets\EasterEggs\` 文字彩蛋与原有官方 powered-by-dsh 徽章仍保留；DSH徽章不是这些作者画像的一部分，其原用途与来源记录见 [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md)。
- 应用内展示：关于页只展示眯眼微笑圆形头像与一行可灵署名，不设公开“作者形象与立绘”画廊；完整的睁眼小头像和新高清全身照只在主动连续点击作者署名后出现的蓝鲸回信彩蛋内可见并显示版权/制作署名。运行时解压目录同时附本声明 `ARTWORK_NOTICES.md`，方便离线查阅。
