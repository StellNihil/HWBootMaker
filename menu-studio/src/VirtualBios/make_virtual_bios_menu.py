"""Generate the deterministic synthetic virtual BIOS menu used by BIOS Menu Studio.

This is original demonstration content. It is not extracted from and does not
represent any real computer. The GUI labels it clearly as a virtual sample.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path


def cond(kind, *expression):
    return {"kind": kind, "expression": list(expression)}


def opt(label, value, default=False):
    return {"label": label, "value": value, "isDefault": default, "isManufacturingDefault": default, "conditions": []}


def question(kind, prompt, help_text, *, qid, options=None, default=None, default_label=None, conditions=None,
             minimum=None, maximum=None, step=None, size=8, var_offset="0x0", text="", config=""):
    options = options or []
    if default is None and options:
        chosen = next((o for o in options if o["isDefault"]), None)
        default = chosen["value"] if chosen else None
        default_label = chosen["label"] if chosen else None
    return {
        "kind": kind, "prompt": prompt, "help": help_text, "sourceLine": 0,
        "conditions": conditions or [], "questionId": qid, "questionFlags": "0x0",
        "varStoreId": "0x1", "varOffset": var_offset, "varStoreInfo": None, "flags": "0x10",
        "size": size if kind in ("OneOf", "Numeric", "CheckBox") else None,
        "min": minimum, "max": maximum, "step": step, "minSize": None, "maxSize": None,
        "options": options, "defaultValue": default, "defaultLabel": default_label,
        "optionCount": len(options), "isInteractiveQuestion": kind in ("OneOf", "CheckBox", "Numeric", "OrderedList"),
        "text": text, "questionConfig": config
    }


def subtitle(text, conditions=None):
    return {"kind": "Subtitle", "prompt": text, "help": "", "sourceLine": 0, "conditions": conditions or []}


def text_item(prompt, value, help_text="", conditions=None):
    return {"kind": "Text", "prompt": prompt, "help": help_text, "sourceLine": 0, "conditions": conditions or [], "text": value}


def ref(prompt, target, title, help_text, conditions=None):
    return {"kind": "Ref", "prompt": prompt, "help": help_text, "sourceLine": 0, "conditions": conditions or [],
            "targetFormId": target, "targetFound": True, "targetTitle": title}


def oneof(prompt, help_text, qid, options, default=True, conditions=None, var_offset="0x0"):
    return question("OneOf", prompt, help_text, qid=qid, options=options, conditions=conditions, var_offset=var_offset)


def checkbox(prompt, help_text, qid, enabled, conditions=None, var_offset="0x0"):
    label = "Enabled" if enabled else "Disabled"
    return question("CheckBox", prompt, help_text, qid=qid, default=1 if enabled else 0, default_label=label,
                    conditions=conditions, var_offset=var_offset)


def numeric(prompt, help_text, qid, default, minimum, maximum, step, conditions=None, var_offset="0x0"):
    return question("Numeric", prompt, help_text, qid=qid, default=default, default_label=str(default),
                    minimum=minimum, maximum=maximum, step=step, conditions=conditions, var_offset=var_offset)


def form(form_id, title, items, path_titles):
    reachable = bool(path_titles)
    return {
        "formId": form_id, "title": title, "sourceLine": 0, "items": items,
        "reachable": reachable, "pathFormIds": [form_id] if not reachable else None,
        "pathTitles": path_titles or [title],
        "submenuCount": sum(1 for i in items if i["kind"] == "Ref" and i.get("targetFound")),
        "questionCount": sum(1 for i in items if i["kind"] in ("OneOf", "CheckBox", "Numeric", "OrderedList", "Password", "String", "Date", "Time", "Action", "ResetButton")),
        "visibleItemCount": sum(1 for i in items if not any(c["kind"] == "SuppressIf" for c in i["conditions"])),
    }


def stats(forms):
    kinds = {}
    options = 0
    conditional_items = 0
    for f in forms:
        for i in f["items"]:
            kinds[i["kind"]] = kinds.get(i["kind"], 0) + 1
            options += len(i.get("options", []))
            conditional_items += 1 if i.get("conditions") else 0
    return {"forms": len(forms), "reachableForms": sum(1 for f in forms if f["reachable"]), "itemsByKind": kinds,
            "questions": sum(v for k, v in kinds.items() if k not in ("Ref", "Subtitle", "Text")),
            "options": options, "conditionalItems": conditional_items, "submenus": kinds.get("Ref", 0)}


def enabled_disabled(default_enabled=True):
    return [opt("Disabled", 0, not default_enabled), opt("Enabled", 1, default_enabled)]


def build_catalog() -> dict:
    # ------------------------------------------------------------------ Main / Overview
    main_items = [
        subtitle("虚拟设备信息 · 仅用于界面演示"),
        text_item("设备型号", "VirtualBook 14 DEMO", "合成的演示机型，不对应任何真实电脑。"),
        text_item("BIOS 版本", "VirtualBIOS 1.00.00-demo"),
        text_item("EC 版本", "DEMO_EC_1.00"),
        text_item("处理器", "VirtualCore 8P+8E · 仅演示"),
        text_item("内存", "16 GiB Virtual Memory"),
        subtitle("系统日期与时间"),
        question("Date", "系统日期", "演示用日期字段，不会写入 RTC。", qid="0x1001", var_offset="0x40"),
        question("Time", "系统时间", "演示用时间字段，不会写入 RTC。", qid="0x1002", var_offset="0x44"),
        subtitle("显示与启动"),
        checkbox("高分辨率 GOP 设置界面", "虚拟主机的界面演示开关；不调用任何真实显卡。", "0x1003", True, var_offset="0x48"),
    ]
    main_form = form("0x1", "主页", main_items, ["主页"])

    # ------------------------------------------------------------------ Advanced root
    adv_items = [
        subtitle("固件与虚拟化"),
        oneof("虚拟化技术 (VT-x)", "启用或禁用处理器虚拟化扩展（演示）。", "0x1101", enabled_disabled(True), var_offset="0x10"),
        oneof("VT-d 重映射", "启用或禁用 Directed I/O 重映射（演示）。", "0x1102", enabled_disabled(True), var_offset="0x11"),
        oneof("固件 BIOS Guard", "演示用固件保护开关。", "0x1103", enabled_disabled(True), var_offset="0x12"),
        subtitle("子菜单 · 点击进入查看更深层路径"),
        ref("处理器配置", "0x110", "处理器配置", "线程、核心、睿频与 C-State 演示选项。"),
        ref("电源与性能", "0x120", "电源与性能", "性能模式、功耗墙与 EC 策略演示。"),
        ref("图形与显示", "0x130", "图形与显示", "虚拟显示输出与共享显存演示。"),
        ref("存储配置", "0x140", "存储配置", "虚拟 SATA/NVMe 与启动顺序演示。"),
        ref("工程调试菜单", "0x1F0", "工程调试菜单", "仅在特定固件条件满足时显示；当前只是虚拟结构范例。",
            [cond("SuppressIf", "EqIdVal QuestionId: 0x11FF, Value: 0x0")]),
    ]
    adv_cpu_items = [
        subtitle("处理器拓扑"),
        oneof("Hyper-Threading", "每个物理核心启用两个逻辑线程（演示）。", "0x1110", enabled_disabled(True), var_offset="0x20",
              conditions=[cond("GrayOutIf", "EqIdVal QuestionId: 0x1101, Value: 0x0")]),
        numeric("活动性能核数量", "启用的 Performance-core 数量。", "0x1111", 6, 1, 6, 1, var_offset="0x21"),
        numeric("活动能效核数量", "启用的 Efficient-core 数量。", "0x1112", 8, 1, 8, 1, var_offset="0x22"),
        subtitle("性能与节能"),
        oneof("Turbo Mode", "启用处理器动态加速（演示）。", "0x1113", enabled_disabled(True), var_offset="0x24"),
        oneof("Intel Virtual Speed Shift", "启用硬件控制的性能状态（演示）。", "0x1114", enabled_disabled(True), var_offset="0x25"),
        oneof("C states", "启用处理器空闲 C 状态（演示）。", "0x1115", enabled_disabled(True), var_offset="0x26"),
        checkbox("Energy Efficient Turbo", "比默认睿频更积极节能的演示策略。", "0x1116", True, var_offset="0x27"),
        numeric("Boot performance mode", "早期启动性能模式编号（演示）。", "0x1117", 0, 0, 3, 1, var_offset="0x28"),
    ]
    adv_power_items = [
        subtitle("平台性能策略"),
        oneof("平台性能模式", "演示的整机性能档位。", "0x1200", [opt("Power Saver", 0), opt("Balanced", 1, True), opt("Performance", 2), opt("Extreme Demo", 3)], var_offset="0x30"),
        checkbox("EC Turbo Control", "启用演示的 EC 联动睿频策略。", "0x1201", True, var_offset="0x31"),
        numeric("Power Limit 1 (W)", "PL1 持续功耗限制，单位 W（演示）。", "0x1202", 45, 5, 65, 1, var_offset="0x32",
                conditions=[cond("GrayOutIf", "EqIdVal QuestionId: 0x1201, Value: 0x0")]),
        numeric("Power Limit 2 (W)", "PL2 短时睿频功耗限制，单位 W（演示）。", "0x1203", 65, 5, 80, 1, var_offset="0x33"),
        numeric("PL1 Time Window (s)", "PL1 平均功耗计算窗口，单位秒（演示）。", "0x1204", 28, 1, 64, 1, var_offset="0x34"),
        numeric("PL4 (W)", "瞬态保护限制的演示值。", "0x1205", 90, 5, 100, 1, var_offset="0x35"),
        subtitle("条件显示示例"),
        oneof("双散热模式风扇曲线", "仅在启用 EC 联动策略时可配置（演示）。", "0x1206", [opt("静音", 0), opt("均衡", 1, True), opt("性能", 2)], var_offset="0x36",
              conditions=[cond("SuppressIf", "EqIdVal QuestionId: 0x1201, Value: 0x0")]),
        checkbox("自定义风扇表", "禁用自动风扇，允许编辑曲线（演示）。", "0x1207", False, var_offset="0x37",
                 conditions=[cond("DisableIf", "True")]),
    ]
    adv_graph_items = [
        subtitle("显示输出"),
        oneof("UEFI GOP 输出", "启用高分辨率图形输出协议（演示）。", "0x1300", enabled_disabled(True), var_offset="0x50"),
        numeric("共享显存 (MiB)", "演示的 DVMT 预分配大小。", "0x1301", 512, 64, 4096, 64, var_offset="0x51"),
        checkbox("2x 字形缩放", "在虚拟高分画面中使用双倍字形。", "0x1302", True, var_offset="0x52"),
        oneof("显示输出优先级", "选择虚拟显示设备的优先顺序。", "0x1303", [opt("内置屏幕", 0, True), opt("外接显示", 1), opt("自动", 2)], var_offset="0x53"),
        text_item("虚拟图形设备", "Virtual GPU · Demo only"),
    ]
    adv_storage_items = [
        subtitle("存储控制器"),
        oneof("SATA 模式", "选择虚拟 SATA 控制器的工作模式。", "0x1400", [opt("Disabled", 0), opt("AHCI", 1, True), opt("RAID Demo", 2)], var_offset="0x60"),
        checkbox("NVMe 支持", "启用虚拟 NVMe 控制器。", "0x1401", True, var_offset="0x61"),
        oneof("NVMe 速度档位", "仅用于演示深层选项面板。", "0x1402", [opt("Gen3 x4", 0), opt("Gen4 x4", 1, True), opt("Gen5 x4 Demo", 2)], var_offset="0x62"),
        subtitle("启动设备路径"),
        ref("启动设备顺序", "0x150", "启动设备顺序", "继续进入第三层菜单，查看虚拟存储启动项。"),
    ]
    adv_bootorder_items = [
        subtitle("虚拟启动设备"),
        oneof("第一启动设备", "选择虚拟机的首选启动介质（演示）。", "0x1501", [opt("UEFI: Virtual NVMe", 0, True), opt("UEFI: Virtual USB", 1), opt("UEFI: Virtual Network", 2), opt("Disabled", 3)], var_offset="0x70"),
        checkbox("从虚拟 USB 启动", "允许虚拟 USB 设备作为启动项。", "0x1502", True, var_offset="0x71"),
        checkbox("从虚拟网络启动", "允许虚拟 PXE 网络启动。", "0x1503", False, var_offset="0x72"),
        text_item("虚拟磁盘", "Virtual NVMe 0 · 512 GiB (demo)"),
        ref("返回存储配置", "0x140", "存储配置", "演示循环引用也可正常导航，不会递归展开死循环。"),
    ]
    adv_debug_items = [
        subtitle("工程调试（演示隐藏路径）"),
        oneof("调试消息输出", "仅在打开条件项的演示分支中出现。", "0x1F01", enabled_disabled(False), var_offset="0x78"),
        numeric("调试日志级别", "0=关闭，7=最详细（演示）。", "0x1F02", 2, 0, 7, 1, var_offset="0x79"),
    ]
    adv_forms = [
        form("0x100", "高级", adv_items, ["高级"]),
        form("0x110", "处理器配置", adv_cpu_items, ["高级", "处理器配置"]),
        form("0x120", "电源与性能", adv_power_items, ["高级", "电源与性能"]),
        form("0x130", "图形与显示", adv_graph_items, ["高级", "图形与显示"]),
        form("0x140", "存储配置", adv_storage_items, ["高级", "存储配置"]),
        form("0x150", "启动设备顺序", adv_bootorder_items, ["高级", "存储配置", "启动设备顺序"]),
        form("0x1F0", "工程调试菜单", adv_debug_items, []),
    ]

    # ------------------------------------------------------------------ Security
    security_items = [
        subtitle("密码与安全启动"),
        question("Action", "设置管理员密码", "演示按钮，不会修改或保存任何密码。", qid="0x2001", config="SetAdminPassword"),
        question("Action", "设置用户密码", "演示按钮，不会修改或保存任何密码。", qid="0x2002", config="SetUserPassword"),
        oneof("安全启动", "启用 UEFI Secure Boot 策略（演示）。", "0x2003", enabled_disabled(True), var_offset="0x80"),
        checkbox("TPM 2.0", "启用虚拟可信平台模块。", "0x2004", True, var_offset="0x81"),
        oneof("固件更新策略", "模拟允许运行的固件更新类型。", "0x2005", [opt("允许所有固件", 0), opt("仅官方签名固件", 1, True), opt("仅已授权签名固件", 2)], var_offset="0x82"),
        subtitle("存储设备安全"),
        ref("存储设备密码", "0x210", "存储设备密码", "查看硬盘管理员和用户密码演示项。"),
    ]
    security_hdd_items = [
        subtitle("虚拟 NVMe 0"),
        question("Password", "硬盘管理员密码", "演示密码项，不读取、不显示、不设置任何真实密码。", qid="0x2101"),
        question("Password", "硬盘用户密码", "演示密码项，不读取、不显示、不设置任何真实密码。", qid="0x2102"),
        text_item("安全存储状态", "Virtual NVMe 0 · Demo"),
        ref("返回安全设置", "0x200", "安全", "返回上一层演示页面。"),
    ]
    security_forms = [
        form("0x200", "安全", security_items, ["安全"]),
        form("0x210", "存储设备密码", security_hdd_items, ["安全", "存储设备密码"]),
    ]

    # ------------------------------------------------------------------ Boot
    boot_items = [
        subtitle("启动设置"),
        oneof("启动类型", "选择虚拟固件的启动类型。", "0x3001", [opt("Legacy Boot Type", 0), opt("UEFI Boot Type", 1, True), opt("Dual Boot Type", 2)], var_offset="0x90"),
        checkbox("快速启动", "跳过部分虚拟硬件检查以缩短启动时间。", "0x3002", True, var_offset="0x91"),
        checkbox("静音启动", "隐藏虚拟 POST 画面。", "0x3003", True, var_offset="0x92"),
        numeric("启动超时 (秒)", "虚拟启动菜单等待时间。", "0x3004", 5, 0, 30, 1, var_offset="0x93"),
        checkbox("USB 启动支持", "允许虚拟 USB 启动。", "0x3005", True, var_offset="0x94"),
        checkbox("网络 PXE 启动", "启用虚拟网络启动。", "0x3006", False, var_offset="0x95",
                 conditions=[cond("GrayOutIf", "EqIdVal QuestionId: 0x3002, Value: 0x0")]),
        subtitle("启动顺序子菜单"),
        ref("EFI 启动顺序", "0x310", "EFI 启动顺序", "调整虚拟 UEFI 启动设备优先级。"),
        ref("传统启动顺序", "0x320", "传统启动顺序", "仅在兼容模式下有意义的演示设备顺序。",
            [cond("SuppressIf", "EqIdVal QuestionId: 0x3001, Value: 0x1")]),
    ]
    boot_efi_items = [
        subtitle("EFI 设备顺序"),
        oneof("第一 EFI 设备", "选择首选 UEFI 启动设备。", "0x3101", [opt("UEFI: Virtual NVMe", 0, True), opt("UEFI: Virtual USB", 1), opt("UEFI: Virtual Network", 2), opt("Disabled", 3)], var_offset="0xA0"),
        oneof("第二 EFI 设备", "选择备用 UEFI 启动设备。", "0x3102", [opt("UEFI: Virtual USB", 0, True), opt("UEFI: Virtual Network", 1), opt("Disabled", 2)], var_offset="0xA1"),
        ref("返回启动设置", "0x300", "启动", "返回启动主页面。"),
    ]
    boot_legacy_items = [
        subtitle("传统启动设备顺序（虚拟）"),
        oneof("第一传统设备", "选择首选 Legacy 启动设备。", "0x3201", [opt("Hard Drive", 0, True), opt("CD/DVD-ROM", 1), opt("USB", 2), opt("Network", 3), opt("Disabled", 4)], var_offset="0xB0"),
        checkbox("传统 USB 启动", "允许传统模式枚举虚拟 USB。", "0x3202", True, var_offset="0xB1"),
        ref("返回启动设置", "0x300", "启动", "返回启动主页面。"),
    ]
    boot_forms = [
        form("0x300", "启动", boot_items, ["启动"]),
        form("0x310", "EFI 启动顺序", boot_efi_items, ["启动", "EFI 启动顺序"]),
        form("0x320", "传统启动顺序", boot_legacy_items, ["启动", "传统启动顺序"]),
    ]

    # ------------------------------------------------------------------ Exit
    exit_items = [
        subtitle("保存与退出 · 仅演示按钮"),
        question("Action", "保存更改并退出", "模拟 BIOS 的保存退出操作；不会写入 NVRAM、磁盘或固件。", qid="0x4001", config="SaveExit"),
        question("Action", "放弃更改并退出", "模拟退出且不保存。", qid="0x4002", config="DiscardExit"),
        question("Action", "恢复固件默认值", "模拟加载 Setup 默认值，不改变任何真实设置。", qid="0x4003", config="LoadDefaults"),
        text_item("提示", "此虚拟 BIOS 的全部选择只影响界面内的模拟预览。"),
    ]
    exit_form = form("0x400", "退出", exit_items, ["退出"])

    # ------------------------------------------------------------------ Hidden engineering FormSet
    hidden_items = [
        subtitle("固件默认隐藏的 FormSet · 虚拟演示"),
        oneof("工程调试模式", "用于展示隐藏/锁定页签的样式；不对应真实解锁。", "0x5001", [opt("Disabled", 0, True), opt("Enabled", 1)], var_offset="0xC0"),
        checkbox("显示详细枚举日志", "演示隐藏菜单内的子项。", "0x5002", False, var_offset="0xC1"),
        numeric("枚举延迟 (ms)", "演示数值范围。", "0x5003", 0, 0, 500, 10, var_offset="0xC2"),
    ]
    hidden_form = form("0x500", "工程调试（隐藏）", hidden_items, ["工程调试（隐藏）"])

    def formset(idx, guid, title, forms, *, visible=True, flag=1, order=0, help_text="", role="setup"):
        return {"guid": guid, "title": title, "help": help_text, "forms": forms, "varStores": [
            {"guid": "D3A0CAFE-0000-4000-8000-000000000001", "id": "0x1", "size": 512, "name": "VirtualSetupData", "efi": True}],
            "rootFormId": forms[0]["formId"], "stats": stats(forms), "moduleName": "VirtualDemoMenu",
            "moduleFile": "bundled://VirtualDemo_BIOS_1.0.vbios.json", "moduleSha256": "",
            "ifrTextPath": "bundled://VirtualDemo_BIOS_1.0.vbios.json", "ifrFormPackage": idx, "ifrStringPackage": 0,
            "ifrLanguage": "zh-CN (virtual)", "role": role, "visibilityKnown": True, "visibleByDefault": visible,
            "hiddenByFirmwareTable": not visible, "browserFlag": flag, "browserOrder": order, "firmwareId": "virtual001"}

    sets = [
        formset(0, "D3A00001-1A2B-4C3D-8E4F-000000000001", "主页", [main_form], order=0),
        formset(1, "D3A00002-1A2B-4C3D-8E4F-000000000002", "高级", adv_forms, order=1),
        formset(2, "D3A00003-1A2B-4C3D-8E4F-000000000003", "安全", security_forms, order=2),
        formset(3, "D3A00004-1A2B-4C3D-8E4F-000000000004", "启动", boot_forms, order=3),
        formset(4, "D3A00005-1A2B-4C3D-8E4F-000000000005", "退出", [exit_form], order=4),
        formset(5, "D3A0FFFF-1A2B-4C3D-8E4F-0000000000FF", "工程调试（隐藏）", [hidden_form], visible=False, flag=0, order=5),
    ]
    total_forms = sum(len(s["forms"]) for s in sets)
    total_questions = sum(s["stats"]["questions"] for s in sets)
    return {
        "schema": "biosmenu-catalog/1", "virtual": True,
        "virtualNotice": "完全合成的虚拟 BIOS 演示菜单，不属于任何真实电脑；不可启动、刷写或用于改写固件。所有选择仅是本应用内的界面模拟。",
        "tool": {"name": "VirtualBIOS Menu Demo Builder", "version": "1.0.0", "mode": "synthetic-demo"},
        "generatedUtc": "2026-01-01T00:00:00+00:00", "elapsedSeconds": 0.0,
        "input": {"name": "VirtualDemo_BIOS_1.0.vbios.json", "path": "bundled://VirtualDemo_BIOS_1.0.vbios.json", "size": 0, "sha256": ""},
        "outputDirectory": "", "catalogPath": "", "pathIndexPath": "",
        "firmware": {"id": "virtual001", "sha256": "SYNTHETIC-DEMO-NOT-A-FIRMWARE-HASH", "sourceName": "VirtualDemo_BIOS_1.0.vbios.json",
                     "family": "Virtual H2O Demo", "confidence": "synthetic", "firmwareVolumes": 1, "peModules": 0},
        "modulesScanned": 1,
        "hiiModules": [{"name": "VirtualDemoMenu", "file": "bundled://VirtualDemo_BIOS_1.0.vbios.json", "sha256": "",
                        "language": "zh-CN (virtual)", "formPackages": [0, 1, 2, 3, 4, 5], "formSets": len(sets), "forms": total_forms}],
        "visibilityTable": {"module": "VirtualDemo Visibility Table", "available": True,
                            "records": [{"guid": s["guid"], "flag": s["browserFlag"], "order": s["browserOrder"],
                                         "fileOffset": f"0x{0x100 + s['browserOrder'] * 20:X}"} for s in sets]},
        "formSets": sets, "otherFormSets": [],
        "warnings": ["虚拟 BIOS：所有标签、字段、选项及隐藏页签均为合成的演示内容。"], "errors": [],
        "stats": {"formsets": len(sets), "visibleFormSets": sum(1 for s in sets if s["visibleByDefault"]),
                  "forms": total_forms, "questions": total_questions, "options": sum(s["stats"]["options"] for s in sets)}
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", type=Path, required=True)
    args = ap.parse_args()
    catalog = build_catalog()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    raw = (json.dumps(catalog, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    args.out.write_bytes(raw)
    digest = hashlib.sha256(raw).hexdigest().upper()
    print(f"{args.out}: {len(raw)} bytes SHA256 {digest}")
    print("stats", catalog["stats"])


if __name__ == "__main__":
    main()
