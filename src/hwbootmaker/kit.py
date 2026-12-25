from __future__ import annotations

from dataclasses import dataclass, asdict
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import shutil

from fwatlas.analyzer import Analyzer
from fwatlas.runtime import make_srep_config
from fwatlas.util import Limits, human_size, sha256_bytes, sha256_file

from . import TOOL_NAME, __version__
from .resources import ASSET_SHA256, ResourceError, asset_bytes


SREP_SHA256 = "53375D86BAAAB12E4D472F89E848D9958A2492B66019158E878392FE42F7DCD6"
KNOWN_CONFIG_SHA256 = "830458F98FF9A65C19E6B2F147BA76680801B92AA2625B35E5BB9A3A8158C0EA"
PROFILES = ("srep", "full")
MANAGED_ROOT_FILES = (
    "SREP_Config.cfg", "SREP.log", "AUTOGRAB.FLG", "BIOSSTATE.PAK",
    "TOOLDIAG.TXT", "TOOLAUTO.TXT", "README_TOOL.txt", "HWBOOT_KIT.json",
)
MANAGED_EFI_FILES = ("EFI/SREP_Config.cfg",)
MANAGED_EFI_BOOT_FILES = ("BOOTX64.EFI", "BIOSSTATE.EFI", "BIOSAUTO.EFI", "SREP.EFI", "SREP_Config.cfg")
MANAGED_DIRS = ("BIOSSTATE",)


class KitError(RuntimeError):
    pass


@dataclass
class Choice:
    firmware_id: str
    firmware_sha256: str
    family: str
    module_name: str
    module_sha256: str
    launch_target: str
    guid: str
    status: str
    pattern_hex: str
    replacement_hex: str
    config_sha256: str
    confidence_reason: str
    verified: bool

    @property
    def buildable(self) -> bool:
        return bool(self.config_sha256 and self.pattern_hex and self.replacement_hex and self.launch_target)

    def config_bytes(self) -> bytes:
        cfg = make_srep_config(self.module_name, self.pattern_hex, self.replacement_hex, self.launch_target)
        raw = cfg.encode("ascii")
        actual = sha256_bytes(raw).upper()
        if actual != self.config_sha256:
            raise KitError(f"internal candidate config hash mismatch: {actual} != {self.config_sha256}")
        return raw


def analyze_input(input_path: Path, work_dir: Path) -> tuple[dict, list[Choice]]:
    input_path = input_path.resolve()
    if not input_path.is_file():
        raise KitError(f"input file not found: {input_path}")
    work_dir = work_dir.resolve()
    input_sha = sha256_file(input_path)
    out = work_dir / input_sha[:12]
    try:
        analyzer = Analyzer(input_path, out, Limits(), force=True)
        result = analyzer.run()
    except Exception as exc:
        raise KitError(f"FWAtlas static analysis failed: {exc}") from exc
    choices: list[Choice] = []
    for fw in result.get("firmware_candidates", []):
        fp = fw.get("fingerprint", {})
        for plan in fw.get("runtime", {}).get("plans", []):
            for c in plan.get("candidates", []):
                buildable = bool(c.get("config_sha256") and c.get("pattern_occurrences_in_module") == 1 and plan.get("launch_target_guess"))
                choices.append(Choice(
                    firmware_id=fw["id"], firmware_sha256=fw["sha256"].upper(), family=fp.get("family", "unknown"),
                    module_name=plan.get("module_name") or "H2OFormBrowserDxe", module_sha256=plan.get("module_sha256", "").upper(),
                    launch_target=plan.get("launch_target_guess") or "", guid=c["guid"], status=c["status"],
                    pattern_hex=c["pattern_hex"], replacement_hex=c["replacement_hex"],
                    config_sha256=c.get("config_sha256") or "", confidence_reason=c.get("confidence_reason", ""),
                    verified=(c["status"] == "verified_recipe" and buildable),
                ))
    return result, choices


def select_choice(choices: list[Choice], selector: str | None, allow_unverified: bool) -> Choice:
    if not choices:
        raise KitError("No H2OFormBrowserDxe-style table candidate was found in this input. Only Huawei/Insyde H2O inputs with a discoverable FormBrowser table are supported by this builder; nothing to put in SREP config.")
    buildable = [c for c in choices if c.buildable]
    if not buildable:
        raise KitError("Candidates exist but none has a unique in-module pattern and launch target; cannot generate a safe config draft.")
    selected: Choice | None = None
    if selector:
        key = selector.strip().upper()
        matches = [c for c in buildable if c.guid.upper() == key or c.guid.upper().startswith(key)]
        if len(matches) != 1:
            raise KitError(f"candidate selector {selector!r} matched {len(matches)} buildable candidates; give a full GUID from the list")
        selected = matches[0]
    else:
        verified = [c for c in buildable if c.verified]
        if len(verified) == 1:
            return verified[0]
        raise KitError("No unique fully validated candidate was auto-selected. Re-run the analysis and choose an explicit --candidate GUID; unverified choices also require --allow-unverified.")
    if not selected.verified and not allow_unverified:
        raise KitError(f"Candidate {selected.guid} is {selected.status}, NOT a real-machine validated recipe for this firmware. Review evidence/risks; to build an explicit unverified kit add --allow-unverified (interactive asks for typed confirmation).")
    return selected


def kit_files(profile: str, choice: Choice) -> dict[str, bytes]:
    if profile not in PROFILES:
        raise KitError(f"unknown profile {profile!r}; choose srep or full")
    cfg = choice.config_bytes()
    files: dict[str, bytes] = {
        "SREP_Config.cfg": cfg,
        "EFI/SREP_Config.cfg": cfg,
        "EFI/BOOT/SREP_Config.cfg": cfg,
    }
    try:
        srep = asset_bytes("srep", "BOOTX64.EFI")
        if profile == "srep":
            files["EFI/BOOT/BOOTX64.EFI"] = srep
        else:
            files["EFI/BOOT/BOOTX64.EFI"] = asset_bytes("tool31", "BOOTX64.EFI")
            files["EFI/BOOT/SREP.EFI"] = srep
            files["EFI/BOOT/BIOSSTATE.EFI"] = asset_bytes("tool31", "BIOSSTATE.EFI")
            files["EFI/BOOT/BIOSAUTO.EFI"] = asset_bytes("tool31", "BIOSAUTO.EFI")
    except ResourceError as exc:
        raise KitError(str(exc)) from exc
    return files


def _readme(choice: Choice, profile: str, input_name: str) -> bytes:
    lines = [
        "HWBootMaker v%s generated kit" % __version__,
        "===============================",
        "Input update/firmware: %s" % input_name,
        "Firmware candidate SHA-256: %s" % choice.firmware_sha256,
        "Target module: %s" % choice.module_name,
        "Target module SHA-256: %s" % choice.module_sha256,
        "FormSet GUID candidate: %s" % choice.guid,
        "Candidate status: %s" % choice.status,
        "SREP config SHA-256: %s" % choice.config_sha256,
        "Profile: %s" % profile,
        "",
    ]
    if choice.verified:
        lines += [
            "VALIDATION LEVEL: verified_recipe.",
            "This exact firmware blob + module + GUID matches the previously validated",
            "Huawei HKFG-XX official BIOS 1.15 runtime unlock recipe. No claim for other models.",
            "",
        ]
    elif choice.status == "unverified_identical_module":
        lines += [
            "WARNING: UNVERIFIED FIRMWARE VERSION - NOT A VALIDATED RECIPE FOR THIS PACKAGE.",
            "The target module bytes and GUID equal the validated 1.15 module, so the",
            "module-level pattern effect is likely the same, but this firmware container",
            "was not the directly tested version. You explicitly requested this draft.",
            "Test at your own risk with a recovery plan; do not treat as vendor-approved.",
            "",
        ]
    else:
        lines += [
            "WARNING: UNVERIFIED CANDIDATE - THIS IS ONLY A HEURISTIC DRAFT.",
            "The chosen GUID had a zero flag in an H2OFormBrowser-style table. It may",
            "not be the intended hidden menu (or the firmware may differ internally).",
            "You explicitly chose this candidate and accepted the risk. Use independent",
            "disassembly/IFR review and recovery planning before booting it.",
            "",
        ]
    lines += [
        "SAFETY: SREP is third-party unsigned runtime patcher; Secure Boot must be off.",
        "It patches loaded module memory only. No firmware/SPI/EC is written by this kit.",
        "F10-saved settings still go to normal NVRAM and can prevent boot if unsuitable.",
        "Back up BitLocker/recovery keys and important data; use AC power.",
        "",
    ]
    if profile == "srep":
        lines += [
            "HOW TO BOOT (direct SREP unlock kit)",
            "1. Safely eject and insert this USB. Reboot, press F7/F12, select this USB UEFI.",
            "2. SREP reads SREP_Config.cfg and applies the configured memory pattern(s).",
            "3. The expected result is firmware Setup showing the unlocked hidden forms.",
            "4. Browse first; do not save unknown/high-risk settings. Reboot loses the memory patch.",
            "5. If SREP reports no pattern/module or returns to boot menu, stop and read SREP.log.",
        ]
    else:
        lines += [
            "HOW TO USE (Full BIOS Tool v3.1 + generated SREP config)",
            "1. Safely eject and insert this USB. Reboot F7/F12 -> this USB -> v3.1-auto UI.",
            "   Known HKFG 1.15 hardware uses the high-resolution GOP framebuffer UI.",
            "2. Press [1]: arms one-shot BootNext, writes pending marker, starts SREP/Setup.",
            "3. Browse/modify only understood settings. F10 saves via normal firmware and resets.",
            "4. Auto mode should return to this USB, run BIOSAUTO.EFI, write BIOSSTATE.PAK,",
            "   then automatically Cold reset. Read-only capture on other models is NOT validated.",
            "5. [2] runs manual reader (wait key/shutdown). [0] reboots.",
            "6. Reader whitelist/layout is tuned to Insyde/Huawei variables seen on HKFG. On other",
            "   models treat full profile as experimental; direct SREP profile avoids the reader.",
        ]
    lines += [
        "", "GENERATED FILES",
        "  SREP_Config.cfg + EFI\\SREP_Config.cfg + EFI\\BOOT\\SREP_Config.cfg (identical)",
        "  EFI\\BOOT\\BOOTX64.EFI = " + ("SREP 0.1.4c (direct boot)" if profile == "srep" else "BIOS Tool v3.1-auto launcher"),
    ]
    if profile == "full":
        lines += ["  EFI\\BOOT\\SREP.EFI = SREP 0.1.4c", "  EFI\\BOOT\\BIOSSTATE.EFI = manual reader v3.1",
                  "  EFI\\BOOT\\BIOSAUTO.EFI = auto capture + cold restart reader v3.1"]
    lines += ["  README_TOOL.txt = this file", "  HWBOOT_KIT.json = machine-readable provenance/warnings/file hashes"]
    return ("\r\n".join(lines) + "\r\n").encode("utf-8", "replace")


def stage_kit(input_path: Path, work_dir: Path, stage_dir: Path, profile: str,
              selector: str | None = None, allow_unverified: bool = False, force: bool = False) -> dict:
    input_path = input_path.resolve()
    result, choices = analyze_input(input_path, work_dir)
    choice = select_choice(choices, selector, allow_unverified)
    out = stage_selected(input_path, result, choice, stage_dir, profile, force=force)
    out["choices"] = choices
    return out


def stage_selected(input_path: Path, result: dict, choice: Choice, stage_dir: Path, profile: str,
                   force: bool = False) -> dict:
    input_path = input_path.resolve()
    stage_dir = stage_dir.resolve()
    if stage_dir == input_path or input_path.is_relative_to(stage_dir):
        raise KitError("stage directory must not be the input file or an ancestor of the input")
    if stage_dir.exists():
        if not stage_dir.is_dir():
            raise KitError(f"stage path exists and is not a directory: {stage_dir}")
        if any(stage_dir.iterdir()):
            if not force:
                raise KitError(f"stage directory is not empty: {stage_dir} (choose a new one or pass --force)")
            shutil.rmtree(stage_dir)
    files = kit_files(profile, choice)
    readme = _readme(choice, profile, input_path.name)
    files["README_TOOL.txt"] = readme
    file_records = []
    for rel in sorted(files):
        b = files[rel]
        file_records.append({"path": rel, "size": len(b), "sha256": sha256_bytes(b)})
    manifest = {
        "tool": TOOL_NAME, "version": __version__, "created_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "input": {"name": input_path.name, "size": input_path.stat().st_size, "sha256": sha256_file(input_path)},
        "profile": profile,
        "candidate": asdict(choice),
        "verified": choice.verified,
        "unverified": not choice.verified,
        "warning": ("Verified against the previously validated HKFG-XX BIOS 1.15 recipe." if choice.verified else
                    "UNVERIFIED for this firmware/package. Heuristic candidate; explicitly requested draft. Review README and use recovery plan."),
        "files": file_records,
        "all_files": file_records + [{"path": "HWBOOT_KIT.json", "note": "manifest (hash not self-referential)"}],
    }
    manifest_bytes = (json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    files["HWBOOT_KIT.json"] = manifest_bytes
    stage_dir.mkdir(parents=True, exist_ok=True)
    for rel, data in files.items():
        dest = stage_dir / rel
        dest.parent.mkdir(parents=True, exist_ok=True)
        dest.write_bytes(data)
    # Read-back verification of staged bytes.
    for rel, data in files.items():
        if sha256_file(stage_dir / rel) != sha256_bytes(data):
            raise KitError(f"staged readback hash mismatch: {rel}")
    return {"stage_dir": str(stage_dir), "manifest": manifest, "analysis": result, "selected": choice}


def _managed_paths(root: Path) -> list[Path]:
    paths = [root / n for n in MANAGED_ROOT_FILES] + [root / n for n in MANAGED_EFI_FILES]
    paths += [root / "EFI" / "BOOT" / n for n in MANAGED_EFI_BOOT_FILES]
    paths += [root / n for n in MANAGED_DIRS]
    return paths


def existing_managed(root: Path) -> list[str]:
    return [str(p.relative_to(root)) for p in _managed_paths(root) if p.exists()]


def _write_file_sync(path: Path, data: bytes) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_name(path.name + ".hwnew")
    try:
        with tmp.open("wb") as f:
            f.write(data)
            f.flush()
            import os
            os.fsync(f.fileno())
        if path.exists():
            path.unlink()
        tmp.replace(path)
    finally:
        if tmp.exists():
            try:
                tmp.unlink()
            except OSError:
                pass


def write_stage_to_root(stage_dir: Path, root: Path, replace_managed: bool = False) -> list[dict]:
    stage_dir = stage_dir.resolve()
    root = root.resolve()
    if not root.is_dir():
        raise KitError(f"target root does not exist: {root}")
    staged = sorted(p.relative_to(stage_dir) for p in stage_dir.rglob("*") if p.is_file() and not p.is_symlink())
    if not staged or "HWBOOT_KIT.json" not in [p.as_posix() for p in staged]:
        raise KitError("stage directory is not a complete HWBootMaker kit")
    conflicts = [p.as_posix() for p in staged if (root / p).exists()]
    managed = existing_managed(root)
    if (conflicts or managed) and not replace_managed:
        raise KitError("target USB already has managed files or conflicting kit paths; pass --replace-managed (or format) to replace only HWBootMaker-managed files: " + ", ".join(sorted(set(conflicts + managed))[:12]))
    if replace_managed:
        for rel in managed:
            p = root / rel
            if p.is_symlink() or p.is_file():
                p.unlink()
            elif p.is_dir():
                shutil.rmtree(p)
    written = []
    for rel in staged:
        data = (stage_dir / rel).read_bytes()
        target = root / rel
        if not target.resolve().is_relative_to(root):
            raise KitError(f"unsafe relative path {rel}")
        _write_file_sync(target, data)
        expected = sha256_bytes(data)
        actual = sha256_file(target)
        if actual != expected:
            raise KitError(f"USB readback verification failed for {rel}: {actual} != {expected}")
        written.append({"path": rel.as_posix(), "size": len(data), "sha256": actual.upper()})
    return written


def write_stage_to_drive(stage_dir: Path, letter: str, replace_managed: bool = False) -> tuple[dict, list[dict]]:
    from .drives import require_fat32
    info = require_fat32(letter)
    written = write_stage_to_root(stage_dir, Path(info.root), replace_managed)
    return info.dict(), written
