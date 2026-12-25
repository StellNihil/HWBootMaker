"""BIOSMenuCore - static firmware -> real HII/IFR -> graphical menu catalog.

No firmware is executed or modified. FWAtlas unpacks the input and exposes raw
PE modules; IFRExtractor RS turns UEFI HII form packages into text; menu_parser
reconstructs the menu hierarchy consumed by the Windows GUI.
"""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time
import traceback

TOOL_NAME = "BIOSMenuCore"
TOOL_VERSION = "1.0.0"
HERE = Path(__file__).resolve().parent
if not getattr(sys, "frozen", False):
    # Workspace development layout: HWBootMaker/menu-studio/backend -> repo root.
    repo = HERE.parents[2]
    fw = repo / "FWAtlas"
    for p in (fw / "src", fw / ".builddeps"):
        if p.is_dir() and str(p) not in sys.path:
            sys.path.insert(0, str(p))
else:
    resources = Path(sys._MEIPASS) / "resources"
    os.environ.setdefault("FWATLAS_7Z", str(resources / "7z.exe"))
    os.environ.setdefault("FWATLAS_RESOURCE_ROOT", str(resources))

from fwatlas.analyzer import Analyzer  # noqa: E402
from fwatlas.util import Limits, sha256_file  # noqa: E402
from menu_parser import parse_ifr_text  # noqa: E402


class MenuExtractionError(RuntimeError):
    pass


def find_ifr_extractor(explicit: str | None = None) -> Path:
    candidates: list[Path] = []
    if explicit:
        candidates.append(Path(explicit))
    env = os.environ.get("BIOSMENU_IFREXTRACTOR")
    if env:
        candidates.append(Path(env))
    if getattr(sys, "frozen", False) and hasattr(sys, "_MEIPASS"):
        candidates.append(Path(sys._MEIPASS) / "resources" / "ifrextractor.exe")
    candidates += [HERE / "vendor" / "ifrextractor.exe", HERE.parent / "assets" / "bin" / "ifrextractor.exe"]
    for c in candidates:
        if c.is_file():
            return c.resolve()
    raise MenuExtractionError("IFRExtractor RS executable not found (expected bundled resources/ifrextractor.exe).")


def _run_ifr(ifr: Path, args: list[str], timeout: float = 30.0) -> subprocess.CompletedProcess:
    flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    try:
        return subprocess.run([str(ifr), *args], stdin=subprocess.DEVNULL, stdout=subprocess.PIPE,
                              stderr=subprocess.PIPE, timeout=timeout, creationflags=flags, check=False)
    except subprocess.TimeoutExpired as exc:
        raise MenuExtractionError(f"IFRExtractor timed out: {' '.join(args[:2])}") from exc


def _parse_ifr_list(text: str) -> tuple[list[int], list[dict]]:
    form_indices: list[int] = []
    strings: list[dict] = []
    section = ""
    for line in text.splitlines():
        if line.startswith("UEFI HII form packages:"):
            section = "forms"
            continue
        if line.startswith("UEFI HII string packages:"):
            section = "strings"
            continue
        if line.startswith("Framework HII"):
            section = ""
            continue
        if section == "forms":
            m = re.match(r"Index:\s*(\d+)", line)
            if m:
                form_indices.append(int(m.group(1)))
        elif section == "strings":
            m = re.match(r"Index:\s*(\d+),\s*Offset:\s*([^,]+),\s*Length:\s*([^,]+),\s*Language:\s*([^,]+),\s*Total strings:\s*(\d+)", line)
            if m:
                strings.append({"index": int(m.group(1)), "offset": m.group(2).strip(),
                                "length": m.group(3).strip(), "language": m.group(4).strip(), "total": int(m.group(5))})
    return form_indices, strings


def _choose_pair(form_index: int, texts: list[dict], known_titles: set[str]) -> dict:
    """Pick the semantically correct form/string package pairing.

    IFRExtractor's `lang` mode emits every English form package against every
    English string package. Unrelated pairs contain "InvalidId" or plausible
    but wrong strings. We score each emitted file and keep the best pairing.
    """
    def score(t: dict) -> tuple[int, int, int]:
        fs = t["title"].strip().lower()
        invalid = t["text"].count('"InvalidId"')
        value = -invalid * 10000
        if fs in known_titles:
            value += 500
        if fs in ("disabled", "enabled", "n/a", "log errors", "invalidid", ""):
            value -= 200
        # Valid pairs have many distinct, non-empty prompts/options.
        prompt_count = len(re.findall(r'(?:Prompt|Option):\s*"', t["text"]))
        return value, prompt_count, -t["stringIndex"]

    return max(texts, key=score)


def _scan_module(ifr: Path, module: Path) -> tuple[list[int], list[dict]] | None:
    proc = _run_ifr(ifr, [str(module), "list"])
    out = proc.stdout.decode("utf-8", "replace")
    if proc.returncode != 0 and "UEFI HII form packages:" not in out:
        return None
    forms, strings = _parse_ifr_list(out)
    if not forms or not strings:
        return None
    return forms, strings


def _safe_component(name: str) -> str:
    value = re.sub(r"[^A-Za-z0-9_.-]+", "_", name).strip("._")
    return value[:80] or "module"


def _human_paths_index(catalog: dict) -> str:
    lines = [f"{TOOL_NAME} v{TOOL_VERSION} - real BIOS menu path index", "=" * 64,
             f"Input: {catalog['input']['name']}",
             f"SHA-256: {catalog['input']['sha256']}", ""]
    for fs in catalog["formSets"]:
        vis = "DEFAULT VISIBLE" if fs.get("visibleByDefault") else ("HIDDEN flag=0" if fs.get("visibilityKnown") else "visibility unknown")
        lines += [f"[FormSet] {fs['title']}  {fs['guid']}  ({vis}, {fs['stats']['forms']} forms, {fs['stats']['questions']} questions)"]
        lines.append(f"  module: {fs['moduleName']}  |  IFR: {fs['ifrTextPath']}")
        for form in fs["forms"]:
            prefix = " / ".join(form["pathTitles"])
            lines.append(f"  FORM {form['formId']}  {prefix}")
            for item in form["items"]:
                if item["kind"] in ("Subtitle", "Text"):
                    continue
                cond = ",".join(sorted({c["kind"] for c in item.get("conditions", [])}))
                if item["kind"] == "Ref":
                    target = item.get("targetTitle", "")
                    lines.append(f"    -> {item['prompt']}  [{target}]  FormId {item['targetFormId']}" + (f"  <{cond}>" if cond else ""))
                else:
                    default = item.get("defaultLabel")
                    extra = f" default={default!r}" if default is not None else ""
                    opts = f" options={len(item.get('options', []))}" if item.get("options") else ""
                    lines.append(f"    - {item['prompt']}  [{item['kind']}{extra}{opts}]" + (f"  <{cond}>" if cond else ""))
        lines.append("")
    return "\r\n".join(lines) + "\r\n"


def extract_menu(input_path: Path, out_dir: Path, ifr_path: Path, language: str = "en-US") -> dict:
    input_path = input_path.resolve()
    out_dir = out_dir.resolve()
    if not input_path.is_file():
        raise MenuExtractionError(f"Input file not found: {input_path}")
    if not ifr_path.is_file():
        raise MenuExtractionError(f"IFRExtractor not found: {ifr_path}")
    if out_dir == input_path or input_path.is_relative_to(out_dir):
        raise MenuExtractionError("Output directory must not be the input file or an ancestor of it.")
    if out_dir.exists():
        shutil.rmtree(out_dir)
    out_dir.mkdir(parents=True)
    started = time.monotonic()
    print(f"[menu] Input: {input_path.name} ({input_path.stat().st_size} bytes)", flush=True)
    print("[menu] Static unpack + raw UEFI module inventory (FWAtlas)...", flush=True)
    analyzer = Analyzer(input_path, out_dir / "fwatlas", Limits(), force=True, extract_modules=True,
                        emit_runtime_drafts=False)
    result = analyzer.run()
    fws = result.get("firmware_candidates", [])
    if not fws:
        raise MenuExtractionError("No parseable UEFI firmware volume was found in this input.")
    warnings: list[str] = []
    form_sets: list[dict] = []
    modules_scanned = 0
    hii_modules: list[dict] = []
    visibility_records: list[dict] = []
    primary_fw = None
    seen_guids: set[str] = set()
    known_titles = {"main", "advanced", "security", "power", "boot", "exit", "exit/advanced", "configuration"}
    for fw in fws:
        modules_dir = out_dir / "fwatlas" / "firmware" / f"{fw['id']}_modules"
        if not modules_dir.is_dir():
            continue
        if primary_fw is None:
            primary_fw = fw
        browser_map: dict[str, dict] = {}
        for plan in fw.get("runtime", {}).get("plans", []):
            if (plan.get("module_name") or "").lower() != "h2oformbrowserdxe":
                continue
            for order, rec in enumerate(plan.get("records", [])):
                entry = {"guid": rec["guid"].upper(), "flag": int(rec["flag"]), "fileOffset": rec.get("file_offset"),
                         "rva": rec.get("rva"), "order": order}
                browser_map[entry["guid"]] = entry
                if not any(x["guid"] == entry["guid"] for x in visibility_records):
                    visibility_records.append(entry)
        work_dir = out_dir / "ifr_work" / fw["id"]
        work_dir.mkdir(parents=True, exist_ok=True)
        for module_file in sorted(modules_dir.glob("*.bin")):
            modules_scanned += 1
            listed = _scan_module(ifr_path, module_file)
            if listed is None:
                continue
            form_indices, strings = listed
            # Prefer complete English string packages; fall back to the first available language.
            preferred_lang = next((s["language"] for s in strings if s["language"].lower() == language.lower()), None)
            if preferred_lang is None:
                preferred_lang = next((s["language"] for s in strings if s["language"].lower().startswith("en")), strings[0]["language"])
            module_name = re.sub(r"^\d+_", "", module_file.stem)
            module_name = re.sub(r"_[0-9a-f]{8}$", "", module_name)
            work_module = work_dir / module_file.name
            shutil.copyfile(module_file, work_module)
            proc = _run_ifr(ifr_path, [str(work_module), "lang", preferred_lang], timeout=60.0)
            outputs = sorted(work_dir.glob(module_file.name + f".*.{preferred_lang}.uefi.ifr.txt"))
            if not outputs:
                warnings.append(f"{module_name}: IFRExtractor emitted no IFR text for {preferred_lang}.")
                continue
            by_form: dict[int, list[dict]] = {}
            for txt in outputs:
                m = re.match(re.escape(module_file.name) + r"\.(\d+)\.(\d+)\." + re.escape(preferred_lang) + r"\.uefi\.ifr\.txt$", txt.name)
                if not m:
                    continue
                text = txt.read_text(encoding="utf-8", errors="replace")
                header = next((line for line in text.splitlines() if line.startswith("FormSet Guid:")), "")
                tm = re.match(r'FormSet Guid:\s*([^,]+),\s*Title:\s*"(.*?)",\s*Help:', header)
                by_form.setdefault(int(m.group(1)), []).append({
                    "path": txt, "text": text, "stringIndex": int(m.group(2)),
                    "guid": (tm.group(1).strip().upper() if tm else ""), "title": (tm.group(2) if tm else ""),
                })
            module_info = {"name": module_name, "file": str(module_file), "sha256": sha256_file(module_file),
                           "language": preferred_lang, "formPackages": [], "formSets": 0, "forms": 0}
            for form_index in sorted(by_form):
                chosen = _choose_pair(form_index, by_form[form_index], known_titles)
                parsed_sets = parse_ifr_text(chosen["text"])
                for fs in parsed_sets:
                    guid = fs["guid"].upper()
                    if not guid or guid in seen_guid_duplicate(form_sets):
                        continue
                    role = "setup" if guid in browser_map or "setup" in module_name.lower() else "other"
                    entry = browser_map.get(guid)
                    fs["moduleName"] = module_name
                    fs["moduleFile"] = str(module_file.resolve())
                    fs["moduleSha256"] = module_info["sha256"]
                    fs["ifrTextPath"] = str(chosen["path"].resolve())
                    fs["ifrFormPackage"] = form_index
                    fs["ifrStringPackage"] = chosen["stringIndex"]
                    fs["ifrLanguage"] = preferred_lang
                    fs["role"] = role
                    fs["visibilityKnown"] = entry is not None
                    fs["visibleByDefault"] = bool(entry and entry["flag"] == 1) if entry else True
                    fs["hiddenByFirmwareTable"] = bool(entry and entry["flag"] == 0)
                    fs["browserFlag"] = entry["flag"] if entry else None
                    fs["browserOrder"] = entry["order"] if entry else None
                    fs["firmwareId"] = fw["id"]
                    form_sets.append(fs)
                    module_info["formPackages"].append(form_index)
                    module_info["formSets"] += 1
                    module_info["forms"] += len(fs["forms"])
                    seen_guids_add(form_sets, guid)
            if module_info["formSets"]:
                hii_modules.append(module_info)
                print(f"[menu] HII: {module_name} -> {module_info['formSets']} FormSet(s), {module_info['forms']} Form(s)", flush=True)
        # For normal H2O firmware the first firmware candidate is enough and holds all SetupUtility forms.
        if any(fs["role"] == "setup" for fs in form_sets):
            break
    setup_sets = [fs for fs in form_sets if fs["role"] == "setup"]
    if not setup_sets:
        # Generic fallback: present discovered formsets even when vendor-specific visibility table is absent.
        setup_sets = form_sets
        if setup_sets:
            warnings.append("No H2O FormBrowser visibility table matched; all discovered HII FormSets are shown as visibility unknown.")
    if not setup_sets:
        raise MenuExtractionError("Firmware unpacked successfully, but no Setup/HII form packages could be reconstructed.")
    # Real H2OFormBrowser table order is the actual top-level menu order. Then unknown formsets.
    setup_sets.sort(key=lambda fs: (0, fs["browserOrder"]) if fs["browserOrder"] is not None else (1, fs["title"].lower()))
    if primary_fw is None:
        primary_fw = fws[0]
    catalog = {
        "schema": "biosmenu-catalog/1",
        "tool": {"name": TOOL_NAME, "version": TOOL_VERSION, "mode": "static-read-only"},
        "generatedUtc": datetime.now(timezone.utc).isoformat(),
        "elapsedSeconds": round(time.monotonic() - started, 3),
        "input": {"name": input_path.name, "path": str(input_path), "size": input_path.stat().st_size,
                  "sha256": sha256_file(input_path).upper()},
        "outputDirectory": str(out_dir),
        "firmware": {"id": primary_fw["id"], "sha256": primary_fw["sha256"].upper(),
                     "sourceName": primary_fw["source_name"], "family": primary_fw["fingerprint"]["family"],
                     "confidence": primary_fw["fingerprint"]["confidence"],
                     "firmwareVolumes": primary_fw["parser"]["all_firmware_volumes_including_nested"],
                     "peModules": primary_fw["parser"]["pe_modules"]},
        "modulesScanned": modules_scanned, "hiiModules": hii_modules,
        "visibilityTable": {"module": "H2OFormBrowserDxe", "available": bool(visibility_records),
                            "records": sorted(visibility_records, key=lambda r: r["order"])},
        "formSets": setup_sets,
        "otherFormSets": [{"guid": fs["guid"], "title": fs["title"], "moduleName": fs["moduleName"]}
                           for fs in form_sets if fs["role"] != "setup"],
        "warnings": warnings + result.get("warnings", []), "errors": result.get("errors", []),
        "catalogPath": str((out_dir / "menu_catalog.json").resolve()),
        "pathIndexPath": str((out_dir / "MENU_PATHS.txt").resolve()),
    }
    (out_dir / "menu_catalog.json").write_text(json.dumps(catalog, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (out_dir / "MENU_PATHS.txt").write_text(_human_paths_index(catalog), encoding="utf-8", newline="")
    print(f"[menu] DONE: {len(setup_sets)} FormSet(s), {sum(fs['stats']['forms'] for fs in setup_sets)} Form(s), "
          f"{sum(fs['stats']['questions'] for fs in setup_sets)} question(s), scanned {modules_scanned} modules in {catalog['elapsedSeconds']}s", flush=True)
    return catalog


def seen_guid_duplicate(form_sets: list[dict]) -> set[str]:
    return {fs["guid"] for fs in form_sets}


def seen_guids_add(form_sets: list[dict], guid: str) -> None:
    # Kept as helpers so duplicate HII data emitted by multiple extractor string pairs is ignored.
    _ = form_sets, guid


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(prog=TOOL_NAME)
    parser.add_argument("--version", action="version", version=f"{TOOL_NAME} {TOOL_VERSION}")
    sub = parser.add_subparsers(dest="command", required=True)
    ex = sub.add_parser("extract", help="Statically reconstruct the real firmware Setup menu catalog.")
    ex.add_argument("--input", type=Path, required=True)
    ex.add_argument("--out", type=Path, required=True)
    ex.add_argument("--ifr-extractor", type=Path, default=None)
    ex.add_argument("--language", default="en-US")
    args = parser.parse_args(argv)
    try:
        if args.command == "extract":
            extract_menu(args.input, args.out, find_ifr_extractor(str(args.ifr_extractor) if args.ifr_extractor else None), args.language)
        return 0
    except MenuExtractionError as exc:
        print("ERROR: " + str(exc), file=sys.stderr, flush=True)
        return 2
    except Exception as exc:
        print("ERROR: backend failure: " + repr(exc), file=sys.stderr, flush=True)
        traceback.print_exc()
        return 3


if __name__ == "__main__":
    raise SystemExit(main())
