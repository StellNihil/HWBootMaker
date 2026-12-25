BIOS Menu Studio 附带虚拟 BIOS 菜单演示档案
================================================

文件：VirtualDemo_BIOS_1.0.vbios.json
大小：91,718 字节
SHA-256：F68928CD26A681A91C6571C42E0AACFB56114F98ABAB94221CE3FB0417FFD122

重要声明
--------
这是一份完全合成的“BIOS 菜单界面演示档案”，不是真实厂商固件、不是二进制BIOS、
不能启动电脑、不能刷写、没有真实硬件寄存器或NVRAM效果。

文件是JSON菜单定义，只由BIOS Menu Studio解释。它提供真实BIOS风格的页签、
子菜单、设置项、选项、默认值、帮助、条件和交互演示。

结构
----
* 6 个 FormSet：主页、高级、安全、启动、退出（默认可见）＋工程调试（隐藏）。
* 15 个 Form 页面，57 个问题项，60 个选项。
* 例：高级 → 电源与性能 → 平台性能模式（Power Saver/Balanced/Performance/Extreme Demo）。
* 例：高级 → 存储配置 → 启动设备顺序（第三层路径）。
* 具有Ref子菜单、OneOf、CheckBox、Numeric、Action、Password、Text、Date、Time；
  一些条目带条件置灰/条件隐藏/条件禁用徽标。

模拟交互
--------
只有虚拟源允许在界面中选择/调整模拟值。选择只更新本应用该虚拟记录的台账并显示
紫色“模拟值”，会明确标注“未写入硬件”；可逐项或全部恢复固件默认声明。
真实导入固件始终只读。

生成器：source\src\VirtualBios\make_virtual_bios_menu.py（仅Python标准库，确定性输出）。
它不包含真实机型的固件数据，也不作为真实BIOS能力或解锁证据。
