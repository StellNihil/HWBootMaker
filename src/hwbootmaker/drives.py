from __future__ import annotations

from dataclasses import asdict, dataclass
import ctypes
import os
from pathlib import Path
import string
import subprocess
import time


class DriveError(RuntimeError):
    pass


@dataclass
class DriveInfo:
    letter: str
    root: str
    label: str
    filesystem: str
    drive_type: int
    serial_hex: str
    total_bytes: int
    free_bytes: int
    removable: bool

    def dict(self):
        d = asdict(self)
        d["total_gib"] = round(self.total_bytes / (1024 ** 3), 2)
        d["free_gib"] = round(self.free_bytes / (1024 ** 3), 2)
        return d


if os.name == "nt":
    _k = ctypes.WinDLL("kernel32", use_last_error=True)
    _shell = ctypes.WinDLL("shell32", use_last_error=True)
    _k.GetLogicalDrives.restype = ctypes.c_uint32
    _k.GetDriveTypeW.argtypes = [ctypes.c_wchar_p]
    _k.GetDriveTypeW.restype = ctypes.c_uint
    _k.GetVolumeInformationW.argtypes = [
        ctypes.c_wchar_p, ctypes.c_wchar_p, ctypes.c_uint32,
        ctypes.POINTER(ctypes.c_uint32), ctypes.POINTER(ctypes.c_uint32),
        ctypes.POINTER(ctypes.c_uint32), ctypes.c_wchar_p, ctypes.c_uint32,
    ]
    _k.GetVolumeInformationW.restype = ctypes.c_int
    _k.GetDiskFreeSpaceExW.argtypes = [
        ctypes.c_wchar_p, ctypes.POINTER(ctypes.c_ulonglong),
        ctypes.POINTER(ctypes.c_ulonglong), ctypes.POINTER(ctypes.c_ulonglong),
    ]
    _k.GetDiskFreeSpaceExW.restype = ctypes.c_int
    _shell.IsUserAnAdmin.restype = ctypes.c_int


def is_admin() -> bool:
    if os.name != "nt":
        return False
    return bool(_shell.IsUserAnAdmin())


def normalize_letter(value: str) -> str:
    s = value.strip().upper()
    if len(s) == 1 and s in string.ascii_uppercase:
        s += ":"
    if len(s) != 2 or s[1] != ":" or s[0] not in string.ascii_uppercase:
        raise DriveError(f"invalid drive letter: {value!r} (expected E: or E)")
    return s


def query_drive(letter: str) -> DriveInfo:
    if os.name != "nt":
        raise DriveError("drive operations require Windows")
    letter = normalize_letter(letter)
    root = letter + "\\"
    dtype = int(_k.GetDriveTypeW(root))
    label = ctypes.create_unicode_buffer(261)
    fs = ctypes.create_unicode_buffer(261)
    serial = ctypes.c_uint32(0)
    maxcomp = ctypes.c_uint32(0)
    flags = ctypes.c_uint32(0)
    ok = _k.GetVolumeInformationW(root, label, 261, ctypes.byref(serial), ctypes.byref(maxcomp), ctypes.byref(flags), fs, 261)
    if not ok:
        raise DriveError(f"drive {letter} is not ready or has no readable volume (Windows error {ctypes.get_last_error()})")
    avail = ctypes.c_ulonglong(0)
    total = ctypes.c_ulonglong(0)
    totalfree = ctypes.c_ulonglong(0)
    if not _k.GetDiskFreeSpaceExW(root, ctypes.byref(avail), ctypes.byref(total), ctypes.byref(totalfree)):
        raise DriveError(f"cannot query capacity of {letter} (Windows error {ctypes.get_last_error()})")
    return DriveInfo(letter=letter, root=root, label=label.value, filesystem=fs.value,
                     drive_type=dtype, serial_hex=f"{serial.value:08X}", total_bytes=int(total.value),
                     free_bytes=int(avail.value), removable=(dtype == 2))


def list_drives(include_all: bool = False) -> list[DriveInfo]:
    if os.name != "nt":
        return []
    mask = int(_k.GetLogicalDrives())
    out: list[DriveInfo] = []
    for i, ch in enumerate(string.ascii_uppercase):
        if not (mask & (1 << i)):
            continue
        try:
            info = query_drive(ch + ":")
        except DriveError:
            continue
        if include_all or info.removable:
            out.append(info)
    return out


def require_removable(letter: str) -> DriveInfo:
    info = query_drive(letter)
    sysdrive = os.environ.get("SystemDrive", "C:").upper()
    if info.letter == sysdrive:
        raise DriveError(f"refusing system drive {info.letter}")
    if not info.removable:
        raise DriveError(f"{info.letter} is not reported as a removable USB drive (GetDriveType={info.drive_type}); refusing to write/format")
    return info


def format_command(letter: str, label: str = "BIOSTOOL") -> list[str]:
    letter = normalize_letter(letter)
    if not label or len(label) > 11 or not all(c.isalnum() or c in "_-" for c in label):
        raise DriveError("FAT label must be 1..11 alphanumerics/_/-")
    script = (
        "$ErrorActionPreference='Stop';"
        f"Format-Volume -DriveLetter '{letter[0]}' -FileSystem FAT32 -NewFileSystemLabel '{label}' -Confirm:$false -Force | Out-Null"
    )
    exe = os.path.join(os.environ.get("SystemRoot", r"C:\Windows"), "System32", "WindowsPowerShell", "v1.0", "powershell.exe")
    return [exe, "-NoProfile", "-NonInteractive", "-Command", script]


def format_fat32(letter: str, label: str = "BIOSTOOL", timeout: float = 180.0) -> DriveInfo:
    info = require_removable(letter)
    if not is_admin():
        raise DriveError("formatting requires Administrator rights. Right-click HWBootMaker.exe -> Run as administrator, or use --no-format on an already FAT32/empty USB.")
    if info.total_bytes > 34_000_000_000:
        raise DriveError("Windows Format-Volume cannot reliably create FAT32 above 32 GiB; use a <=32GB USB or pre-format FAT32 with a suitable tool")
    flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    try:
        proc = subprocess.run(format_command(info.letter, label), stdin=subprocess.DEVNULL,
                              stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=timeout,
                              creationflags=flags, check=False)
    except subprocess.TimeoutExpired as exc:
        raise DriveError("FAT32 format timed out") from exc
    if proc.returncode != 0:
        detail = (proc.stderr or proc.stdout).decode("mbcs", "replace").strip()
        raise DriveError(f"Format-Volume failed (exit {proc.returncode}): {detail[-500:]}")
    last = None
    for _ in range(30):
        time.sleep(0.5)
        try:
            last = query_drive(info.letter)
            if last.filesystem.upper() == "FAT32":
                return last
        except DriveError as exc:
            last = exc
    raise DriveError(f"format returned but {info.letter} did not become a ready FAT32 volume: {last}")


def require_fat32(letter: str) -> DriveInfo:
    info = require_removable(letter)
    if info.filesystem.upper() != "FAT32":
        raise DriveError(f"{info.letter} filesystem is {info.filesystem!r}, not FAT32. Format it first (Run as administrator with --format).")
    return info

