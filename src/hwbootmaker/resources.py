from __future__ import annotations

import hashlib
from pathlib import Path
import sys


ASSET_SHA256 = {
    ("7zip", "7z.exe"): "4CD7D776C686427226A151789D2D61F0B2ED2C392148CC4E69C0238362FAFECF",
    ("7zip", "7z.dll"): "5BD20FB38499D95C39594F41D4781B6181B3304B7F1F4D06B0182F514E7EAA74",
    ("srep", "BOOTX64.EFI"): "53375D86BAAAB12E4D472F89E848D9958A2492B66019158E878392FE42F7DCD6",
    ("tool31", "BOOTX64.EFI"): "D13728B53C3813E3CB3CA0763CAC3DBAB3753D6241C81DE07A5FEC85BD01D00B",
    ("tool31", "BIOSSTATE.EFI"): "306D5B811E55465114B63B4F1A9B0C333C575E7EA0BE05DDBC684FECF0EEED53",
    ("tool31", "BIOSAUTO.EFI"): "ED1F4C40D18E09A318C47C4610D5468FA7B7F854AEC7941FBBD5825C2C337C69",
}


class ResourceError(RuntimeError):
    pass


def asset_root() -> Path:
    if getattr(sys, "frozen", False) and hasattr(sys, "_MEIPASS"):
        return Path(sys._MEIPASS) / "resources"
    return Path(__file__).resolve().parents[2] / "packaging" / "assets"


def asset_bytes(kind: str, name: str, verify: bool = True) -> bytes:
    p = asset_root() / kind / name
    if not p.is_file():
        raise ResourceError(f"bundled resource missing: {kind}/{name}")
    data = p.read_bytes()
    expected = ASSET_SHA256.get((kind, name))
    if verify and expected:
        actual = hashlib.sha256(data).hexdigest().upper()
        if actual != expected:
            raise ResourceError(f"bundled resource hash mismatch: {kind}/{name}: {actual} != {expected}")
    return data


def asset_path(kind: str, name: str) -> Path:
    p = asset_root() / kind / name
    if not p.is_file():
        raise ResourceError(f"bundled resource missing: {kind}/{name}")
    return p

