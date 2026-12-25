HWBootMaker 附带虚拟 BIOS 演示样本
=====================================

文件：VirtualDemo_H2O_A117.fd
大小：524,288 字节
SHA-256：867D2787EA2C6297070B390508C21D41A5EF62838651CA4F09E0CF99E5B58BA4

重要声明
--------
这是完全合成的 UEFI 演示卷，只用于在 Windows 上观察 HWBootMaker/FWAtlas
如何解析固件、定位模块、生成候选与草稿配置。

它不是真实电脑的固件，不从任何真机固件拷贝，不含真实可执行 BIOS/UEFI 代码，
不是可启动的虚拟机 BIOS，不能刷写，也不应写入U盘启动。

结构与预期分析结果
------------------
* 1 个合成的 UEFI Firmware Volume，头校验有效。
* 4 个 FFS 模块容器：H2OFormBrowserDxe、SetupUtilityApp、H2ODemoCore、H2ODemoPolicy。
* 每个“模块”是极小的合成 PE32+ 数据容器，只携带演示标记和虚构数据。
* H2OFormBrowserDxe 的 .data 偏移 0x40 起有 8 条连续 GUID + u32 标志记录。
* 6 条标志为 1；2 条为虚构的零标志候选：
    A1170001-2B3C-4D5E-8F60-111111111111
    A1170002-2B3C-4D5E-8F60-222222222222
* HWBootMaker 引擎将其识别为 “Insyde H2O / strong”；这只是对合成样本的
  静态指纹结果，不是对真实设备/机型的支持声明。
* 两个候选都是 unverified_candidate、verified=false，只生成带警告的草稿：
    runtime_drafts\H2OFormBrowserDxe_A1170001\SREP_Config.cfg.draft
    runtime_drafts\H2OFormBrowserDxe_A1170002\SREP_Config.cfg.draft
* WinUI 3 界面禁止虚拟源生成可启动套件；即使绕过按钮，Core 层也拒绝暂存。

验证与复现
----------
随包 verification\VIRTUAL_ANALYZE.txt 是冻结引擎的真实 analyze 输出；
verification\CORE_SMOKE_OUTPUT.txt 验证两份草稿实际存在、内容可读，以及暂存被拒绝。
源生成器 source\VirtualBios\make_virtual_bios.py 仅用 Python 标准库，输出确定。
