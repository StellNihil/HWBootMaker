from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import sys

from . import TOOL_NAME, __version__
from . import drives
from .kit import (Choice, KitError, analyze_input, existing_managed, select_choice,
                  stage_selected, write_stage_to_drive)
from .resources import ASSET_SHA256, asset_bytes


BANNER = (
    f"{TOOL_NAME} v{__version__} - official Huawei/Insyde BIOS update -> SREP config -> bootable USB\n"
    "Single-file portable USB maker. Static analysis only until the explicit write stage; never flashes firmware."
)


def print_choices(choices: list[Choice]) -> None:
    if not choices:
        print("No buildable H2OFormBrowserDxe table candidates were found.")
        return
    print("Discovered FormBrowser candidates:")
    for i, c in enumerate(choices, 1):
        mark = "VERIFIED" if c.verified else c.status.upper()
        print(f"  [{i}] {c.guid}  flag=0  {mark}  unique={bool(c.pattern_hex)}  cfg={c.config_sha256[:16]}")
        print(f"       module {c.module_name} sha256={c.module_sha256[:16]}  firmware={c.firmware_id}/{c.firmware_sha256[:16]}")


def do_doctor() -> int:
    print(BANNER)
    print(f"Administrator: {drives.is_admin()}")
    ok = True
    for (kind, name), expected in ASSET_SHA256.items():
        try:
            data = asset_bytes(kind, name)
            actual = hashlib.sha256(data).hexdigest().upper()
            print(f"asset {kind}/{name}: {len(data)} bytes SHA256 {actual} {'MATCH' if actual == expected else 'BAD'}")
            ok = ok and actual == expected
        except Exception as exc:
            print(f"asset {kind}/{name}: ERROR {exc}")
            ok = False
    print("Detected removable drives:")
    for d in drives.list_drives():
        print(f"  {d.letter} label={d.label!r} fs={d.filesystem} total={d.total_bytes / 1024**3:.2f}GiB free={d.free_bytes / 1024**3:.2f}GiB")
    return 0 if ok else 1


def do_list_drives(as_json: bool, include_all: bool) -> int:
    infos = drives.list_drives(include_all=include_all)
    if as_json:
        print(json.dumps([x.dict() for x in infos], ensure_ascii=True, indent=2))
    else:
        if not infos:
            print("No removable drives with readable volumes found.")
        for d in infos:
            kind = "REMOVABLE" if d.removable else f"TYPE_{d.drive_type}"
            print(f"{d.letter}  {kind}  FS={d.filesystem or '?'}  label={d.label!r}  total={d.total_bytes / 1024**3:.2f}GiB  free={d.free_bytes / 1024**3:.2f}GiB")
    return 0


def _work(args) -> Path:
    return (args.work_dir or (Path.cwd() / "HWBootMaker_work")).resolve()


def do_analyze(args) -> int:
    print(BANNER)
    try:
        result, choices = analyze_input(args.input, _work(args))
    except KitError as exc:
        print("ERROR:", exc, file=sys.stderr)
        return 2
    report = _work(args) / result["input"]["sha256"][:12] / "REPORT.md"
    if args.json:
        print(json.dumps({"input": result["input"], "candidates": [vars(c) for c in choices],
                          "report": str(report)}, ensure_ascii=True, indent=2))
        return 0
    print(f"Input: {result['input']['path']}")
    print(f"SHA256: {result['input']['sha256']} | {result['input']['size']} bytes")
    print(f"Firmware candidates: {len(result['firmware_candidates'])} | Host analysis seconds={result['tool']['elapsed_seconds']}")
    for fw in result["firmware_candidates"]:
        p = fw["parser"]
        print(f"  [{fw['id']}] {fw['source_name']} | {fw['fingerprint']['family']} | modules={p['pe_modules']} FVs={p['all_firmware_volumes_including_nested']}")
        print(f"       sha256={fw['sha256']} report={report}")
    print_choices(choices)
    if choices:
        print("Use --candidate GUID with build. Only VERIFIED auto-selects without --allow-unverified.")
    return 0


def _report_success(out: dict, written=None, drive_info=None) -> None:
    m = out["manifest"]
    c = m["candidate"]
    print("")
    print("KIT READY" if drive_info is None else "USB KIT READY")
    print(f"  profile: {m['profile']}")
    print(f"  candidate: {c['guid']} | status={c['status']} | verified={m['verified']}")
    print(f"  module: {c['module_name']} SHA256={c['module_sha256']}")
    print(f"  SREP config SHA256: {c['config_sha256']}")
    print(f"  staged: {out['stage_dir']}")
    if not m["verified"]:
        print("  WARNING: UNVERIFIED for this firmware/package; explicit draft requested. Use a recovery plan.")
    if drive_info is not None:
        print(f"  target: {drive_info['letter']} {drive_info['filesystem']} label={drive_info['label']!r}")
        print(f"  files written + readback-verified: {len(written)}")
    print("  Next: read README_TOOL.txt in the kit. SREP is unsigned: Secure Boot OFF. Runtime memory only; no SPI write.")


def do_build(args) -> int:
    print(BANNER)
    input_path = args.input.resolve()
    work_dir = _work(args)
    try:
        result, choices = analyze_input(input_path, work_dir)
    except KitError as exc:
        print("ERROR:", exc, file=sys.stderr)
        return 2
    print(f"Input: {result['input']['path']}")
    print(f"SHA256: {result['input']['sha256']} | firmware candidates={len(result['firmware_candidates'])} | analysis={result['tool']['elapsed_seconds']}s")
    for fw in result["firmware_candidates"]:
        print(f"  {fw['id']}: {fw['source_name']} | {fw['fingerprint']['family']} | modules={fw['parser']['pe_modules']}")
    print_choices(choices)
    try:
        choice = select_choice(choices, args.candidate, args.allow_unverified)
        auto_stage = args.stage is None
        stage_dir = args.stage or (work_dir / "staged" / f"{result['input']['sha256'][:12]}_{args.profile}")
        out = stage_selected(input_path, result, choice, stage_dir, args.profile, force=True if auto_stage else args.force)
        if args.stage is not None:
            print(f"Staged kit: {out['stage_dir']}")
        written = None
        info_dict = None
        if args.drive:
            letter = drives.normalize_letter(args.drive)
            if args.format:
                if args.erase_yes is None or drives.normalize_letter(args.erase_yes) != letter:
                    raise KitError(f"format requires exact confirmation --erase-yes {letter}; nothing was formatted")
                drives.require_removable(letter)
                print(f"Formatting {letter} as FAT32 label BIOSTOOL (ALL DATA ERASED)...")
                drives.format_fat32(letter, "BIOSTOOL")
            else:
                drives.require_fat32(letter)
            info_dict, written = write_stage_to_drive(Path(out["stage_dir"]), letter, replace_managed=args.replace_managed)
    except (KitError, drives.DriveError) as exc:
        print("ERROR:", exc, file=sys.stderr)
        return 2
    _report_success(out, written, info_dict)
    return 0


def _read(prompt: str) -> str | None:
    try:
        return input(prompt).strip()
    except (EOFError, KeyboardInterrupt):
        return None


def interactive() -> int:
    print(BANNER)
    raw = _read("1) Path to official Huawei BIOS update EXE (or ZIP/firmware), drag/type it here: ")
    if raw is None or not raw:
        return 0
    raw = raw.strip('"').strip("'")
    input_path = Path(raw).expanduser().resolve()
    if not input_path.is_file():
        print(f"ERROR: file not found: {input_path}")
        return 2
    work_dir = (Path.cwd() / "HWBootMaker_work").resolve()
    print("[*] Static analysis: never executes the vendor EXE. Please wait...")
    try:
        result, choices = analyze_input(input_path, work_dir)
    except KitError as exc:
        print("ERROR:", exc)
        return 2
    print(f"Input: {input_path.name} | SHA256 {result['input']['sha256']}")
    print(f"Firmware candidates={len(result['firmware_candidates'])} | max analysis report: {work_dir / result['input']['sha256'][:12] / 'REPORT.md'}")
    print_choices(choices)
    if not choices:
        return 2
    buildable = [c for c in choices if c.buildable]
    if not buildable:
        print("ERROR: no uniquely patchable candidate config could be generated.")
        return 2
    verified = [c for c in buildable if c.verified]
    choice = None
    while choice is None:
        default = ""
        if len(verified) == 1:
            default = f" [Enter = {verified[0].guid}]"
        sel = _read(f"2) Choose candidate number{default} (or GUID): ")
        if sel is None:
            return 0
        if not sel and len(verified) == 1:
            choice = verified[0]
        elif sel.isdigit() and 1 <= int(sel) <= len(choices) and choices[int(sel) - 1].buildable:
            choice = choices[int(sel) - 1]
        elif sel:
            try:
                choice = select_choice(buildable, sel, True)
            except KitError as exc:
                print("  ", exc)
        else:
            print("  No unique verified recipe. Explicitly choose a candidate number; unknown candidates are drafts.")
    if not choice.verified:
        print("")
        print("!! This candidate is NOT validated for this firmware/package:", choice.status)
        print("!!", choice.confidence_reason)
        ok = _read("   Type UNDERSTAND to build this unverified draft, anything else cancels: ")
        if ok != "UNDERSTAND":
            print("Cancelled; nothing written.")
            return 0
    print("")
    print("3) Output profile:")
    print("   [1] Direct SREP unlock kit (recommended starting point across Huawei/Insyde models)")
    print("   [2] Full BIOS Tool v3.1 + generated SREP config (high-res UI + capture + auto restart)")
    p = _read("   Choose [1] or [2] (Enter=1): ")
    if p is None:
        return 0
    profile = "full" if p.strip() in ("2", "full") else "srep"
    try:
        stage_dir = work_dir / "staged" / f"{result['input']['sha256'][:12]}_{profile}"
        out = stage_selected(input_path, result, choice, stage_dir, profile, force=True)
    except KitError as exc:
        print("ERROR:", exc)
        return 2
    print(f"Kit staged safely: {out['stage_dir']}")
    print("")
    infos = drives.list_drives()
    if not infos:
        print("No removable USB drive found. Staged kit remains available; copy it manually or rerun with a USB.")
        _report_success(out)
        return 0
    print("4) Removable drives:")
    for i, d in enumerate(infos, 1):
        print(f"   [{i}] {d.letter}  FS={d.filesystem or '?'}  label={d.label!r}  {d.total_bytes / 1024**3:.1f} GiB")
    sel = _read("   Choose target USB number (Enter cancels; nothing is erased): ")
    if sel is None or not sel:
        print("Cancelled. Staged kit is at", out["stage_dir"])
        return 0
    try:
        if not sel.isdigit() or not (1 <= int(sel) <= len(infos)):
            raise drives.DriveError("invalid drive number")
        info = drives.require_removable(infos[int(sel) - 1].letter)
        print(f"TARGET {info.letter} {info.label!r} {info.filesystem} {info.total_bytes / 1024**3:.2f}GiB. Creating this kit can ERASE THE ENTIRE USB.")
        mode = _read("   [f] format FAT32 first (requires Administrator, erases everything) / [w] write without formatting [w]: ")
        if mode is None:
            return 0
        if mode.lower() == "f":
            if not drives.is_admin():
                print("ERROR: formatting needs Administrator. Right-click EXE -> Run as administrator, or choose w on FAT32 USB.")
                return 2
            token = _read(f"   Type ERASE {info.letter} exactly to erase this USB: ")
            if token != f"ERASE {info.letter}":
                print("Cancelled; no drive changes were made.")
                return 0
            print("[*] Formatting FAT32...")
            drives.format_fat32(info.letter, "BIOSTOOL")
            info_dict, written = write_stage_to_drive(Path(out["stage_dir"]), info.letter, replace_managed=True)
        else:
            drives.require_fat32(info.letter)
            managed = existing_managed(Path(info.root))
            replace = False
            if managed:
                print("   Existing HWBootMaker-managed files:", ", ".join(managed[:12]))
                token = _read("   Type REPLACE to replace ONLY managed tool files (other files are kept): ")
                if token != "REPLACE":
                    print("Cancelled; USB unchanged.")
                    return 0
                replace = True
            info_dict, written = write_stage_to_drive(Path(out["stage_dir"]), info.letter, replace_managed=replace)
    except (KitError, drives.DriveError) as exc:
        print("ERROR:", exc)
        return 2
    _report_success(out, written, info_dict)
    return 0


def build_parser() -> argparse.ArgumentParser:
    ap = argparse.ArgumentParser(
        prog="HWBootMaker", description=BANNER, formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog=(
            "No arguments enters the guided wizard. Examples:\n"
            "  HWBootMaker.exe\n"
            "  HWBootMaker.exe list-drives\n"
            "  HWBootMaker.exe analyze Vendor_BIOS.exe\n"
            "  HWBootMaker.exe build --input Vendor_BIOS.exe --profile srep --stage out\\kit\n"
            "  HWBootMaker.exe build --input Vendor_BIOS.exe --profile full --drive E: --replace-managed\n"
            "  HWBootMaker.exe build --input Vendor_BIOS.exe --drive E: --format --erase-yes E:"
        ),
    )
    ap.add_argument("--version", action="version", version=f"{TOOL_NAME} {__version__}")
    sub = ap.add_subparsers(dest="command")
    sub.add_parser("wizard", help="guided interactive USB maker")
    sub.add_parser("doctor", help="asset integrity, admin state, drive detection")
    p = sub.add_parser("list-drives", help="list removable drives (or all with --all)")
    p.add_argument("--all", action="store_true")
    p.add_argument("--json", action="store_true")
    p = sub.add_parser("analyze", help="static analysis only; list FormSet candidates and config hashes")
    p.add_argument("input", type=Path)
    p.add_argument("--work-dir", type=Path)
    p.add_argument("--json", action="store_true")
    p = sub.add_parser("build", help="generate kit and stage or write it to a USB")
    p.add_argument("--input", type=Path, required=True)
    dest = p.add_mutually_exclusive_group(required=True)
    dest.add_argument("--stage", type=Path, help="write kit to an ordinary staging directory (non-destructive)")
    dest.add_argument("--drive", help="removable USB drive letter e.g. E:")
    p.add_argument("--profile", choices=("srep", "full"), default="srep", help="srep=direct SREP unlock kit; full=Boot Tool v3.1 + SREP config (default srep)")
    p.add_argument("--candidate", help="full GUID or unique prefix; required for unverified/multiple non-unique choices")
    p.add_argument("--allow-unverified", action="store_true", help="explicitly allow generating a draft for a non-validated candidate")
    p.add_argument("--format", action="store_true", help="format target removable USB as FAT32 first (destructive, Administrator)")
    p.add_argument("--erase-yes", help="must equal target drive letter e.g. E: when --format is used")
    p.add_argument("--replace-managed", action="store_true", help="without formatting: replace only known HWBootMaker-managed files on a FAT32 USB")
    p.add_argument("--force", action="store_true", help="allow replacing a non-empty explicit --stage directory")
    p.add_argument("--work-dir", type=Path, help="analysis/staging working directory (default cwd\\HWBootMaker_work)")
    return ap


def main(argv: list[str] | None = None) -> int:
    argv = list(sys.argv[1:] if argv is None else argv)
    if not argv:
        return interactive()
    ap = build_parser()
    args = ap.parse_args(argv)
    if args.command in (None, "wizard"):
        return interactive()
    if args.command == "doctor":
        return do_doctor()
    if args.command == "list-drives":
        return do_list_drives(args.json, args.all)
    if args.command == "analyze":
        return do_analyze(args)
    if args.command == "build":
        return do_build(args)
    ap.print_help()
    return 0

