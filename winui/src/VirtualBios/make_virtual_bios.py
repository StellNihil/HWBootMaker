"""Build a deterministic, synthetic H2O-style UEFI firmware volume for GUI demos.

This is NOT bits from a real computer, NOT executable UEFI, and NOT for flashing
or booting. It contains tiny synthetic PE containers solely so the same static
FWAtlas parser used for official packages can demonstrate:
  * a UEFI firmware volume and FFS inventory,
  * a H2OFormBrowserDxe-style GUID + visibility-flag table with zero flags,
  * UNVERIFIED draft paths generated for those fictional candidates.

Only the Python standard library is required. pefile is used only by the
separate verification step, not by generation.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import struct
import uuid


def align(value: int, boundary: int) -> int:
    return (value + boundary - 1) & ~(boundary - 1)


def sum16(data: bytes) -> int:
    if len(data) & 1:
        data += b"\x00"
    return sum(struct.unpack("<%dH" % (len(data) // 2), data)) & 0xFFFF


VFS_GUID = uuid.UUID("7ad1a117-2b3c-4d5e-8f60-000000000001")
FFS_GUIDS = {
    "H2OFormBrowserDxe": uuid.UUID("7ad1a117-2b3c-4d5e-8f60-000000000011"),
    "SetupUtilityApp": uuid.UUID("7ad1a117-2b3c-4d5e-8f60-000000000012"),
    "H2ODemoCore": uuid.UUID("7ad1a117-2b3c-4d5e-8f60-000000000013"),
    "H2ODemoPolicy": uuid.UUID("7ad1a117-2b3c-4d5e-8f60-000000000014"),
}

# Fictional FormSets. They deliberately do NOT match any real vendor GUID.
# Eight contiguous records (16-byte GUID + little-endian u32 visibility flag):
# two are zero-flag candidates; the other six look visible.
FORM_RECORDS = [
    ("A1171001-2B3C-4D5E-8F60-000000000001", 1),
    ("A1170001-2B3C-4D5E-8F60-111111111111", 0),
    ("A1171003-2B3C-4D5E-8F60-000000000003", 1),
    ("A1170002-2B3C-4D5E-8F60-222222222222", 0),
    ("A1171005-2B3C-4D5E-8F60-000000000005", 1),
    ("A1171006-2B3C-4D5E-8F60-000000000006", 1),
    ("A1171007-2B3C-4D5E-8F60-000000000007", 1),
    ("A1171008-2B3C-4D5E-8F60-000000000008", 1),
]


def synthetic_pe(data_section: bytes) -> bytes:
    """Return a parseable PE32+ x64 image with one .data section.

    No CPU code is emitted, it is not booted, and AddressOfEntryPoint is zero.
    The PE is only a container for the synthetic table and parser demonstration.
    """
    assert 0 < len(data_section) <= 0x10000
    raw_size = align(len(data_section), 0x200)
    headers_size = 0x200
    image_size = 0x2000  # one page headers + one page .data
    dos = bytearray(0x80)
    dos[0:2] = b"MZ"
    struct.pack_into("<I", dos, 0x3C, 0x80)
    stub = b"SYNTHETIC H2O DEMO PE - NOT FOR EXECUTION OR FLASHING\x00"
    dos[0x40:0x40 + len(stub)] = stub

    coff = struct.pack(
        "<HHIIIHH", 0x8664, 1, 0x48425744, 0, 0, 0xF0, 0x2022
    )
    optional = bytearray(0xF0)
    struct.pack_into(
        "<HBBIIIIIQIIHHHHHHIIIIHHQQQQII",
        optional, 0,
        0x20B, 14, 0, raw_size, raw_size, 0, 0x1000, 0x1000, 0x140000000,
        0x1000, 0x200, 6, 0, 0, 0, 6, 0, 0, image_size, headers_size,
        0, 10, 0, 0x100000, 0x1000, 0x100000, 0x1000, 0, 16,
    )
    section_name = b".data\x00\x00\x00"
    section = struct.pack(
        "<8sIIIIIIHHI", section_name, len(data_section), 0x1000,
        raw_size, 0x200, 0, 0, 0, 0, 0xC0000040,
    )
    headers = bytes(dos) + b"PE\x00\x00" + coff + bytes(optional) + section
    assert len(headers) <= headers_size
    return headers.ljust(headers_size, b"\x00") + data_section.ljust(raw_size, b"\x00")


def section(kind: int, payload: bytes) -> bytes:
    size = 4 + len(payload)
    if size >= 0xFFFFFF:
        raise ValueError("demo section unexpectedly large")
    raw = struct.pack("<I", size)[:3] + bytes([kind]) + payload
    return raw.ljust(align(size, 4), b"\x00")


def ui_section(name: str) -> bytes:
    return section(0x15, (name + "\x00").encode("utf-16le"))


def ffs_file(name: str, ftype: int, sections: bytes) -> bytes:
    size = 24 + len(sections)
    guid = FFS_GUIDS[name].bytes_le
    hdr = bytearray(guid)
    hdr += struct.pack("<HBBBBBB", 0xAA55, ftype, 0x00, size & 0xFF, (size >> 8) & 0xFF,
                       (size >> 16) & 0xFF, 0xF8)
    # IntegrityCheck bytes are not used for identification by the read-only
    # inventory. The FV header checksum IS validated and is computed below.
    raw = bytes(hdr) + sections
    return raw.ljust(align(len(raw), 8), b"\x00")


def make_formbrowser_data() -> bytes:
    marker = b"HWBootMaker Synthetic Virtual BIOS DEMO\x00"
    # Keep the table 4-byte aligned at 0x40. Assigning a longer byte string to
    # a slice of a bytearray would grow it and shift the table unpredictably.
    data = bytearray(marker)
    data += b"\x00" * (0x40 - len(data))
    assert len(data) == 0x40
    for guid_text, flag in FORM_RECORDS:
        data += uuid.UUID(guid_text).bytes_le + struct.pack("<I", flag)
    data += b"\x00\x00\x00\x00"
    data += b"Virtual FormSet table; synthetic candidates only; never boot or flash."
    data += "\x00".encode("utf-16le")
    data += "InsydeH2O Virtual Demo - H2OFormBrowserDxe".encode("utf-16le")
    data += b"\x00\x00"
    return bytes(data)


def make_demo_pe(name: str, data: bytes) -> bytes:
    return synthetic_pe(data)


def make_fv() -> bytes:
    form_data = make_formbrowser_data()
    form_pe = synthetic_pe(form_data)
    setup_pe = synthetic_pe(
        b"SetupUtilityApp synthetic demo page - NO CODE\x00"
        + "InsydeH2O Virtual Demo".encode("utf-16le")
    )
    core_pe = synthetic_pe(
        b"H2ODemoCore synthetic container only\x00"
        + "H2O Virtual Demo".encode("utf-16le")
    )
    policy_pe = synthetic_pe(
        b"H2ODemoPolicy synthetic container only\x00"
        + "Insyde Software Virtual Demo".encode("utf-16le")
    )
    files = [
        ffs_file("H2OFormBrowserDxe", 0x07, ui_section("H2OFormBrowserDxe") + section(0x10, form_pe)),
        ffs_file("SetupUtilityApp", 0x09, ui_section("SetupUtilityApp") + section(0x10, setup_pe)),
        ffs_file("H2ODemoCore", 0x07, ui_section("H2ODemoCore") + section(0x10, core_pe)),
        ffs_file("H2ODemoPolicy", 0x07, ui_section("H2ODemoPolicy") + section(0x10, policy_pe)),
    ]
    fv_size = 0x80000
    header_len = 0x48
    header = bytearray(header_len)
    header[16:32] = VFS_GUID.bytes_le
    struct.pack_into("<Q", header, 32, fv_size)
    header[40:44] = b"_FVH"
    # Read-only, erase-polarity normal, 8-byte alignment, weak alignment off.
    struct.pack_into("<I", header, 44, 0x0004FEFF & ~0x20)
    struct.pack_into("<HHHBB", header, 48, header_len, 0, 0, 0, 2)
    # BlockMap at 0x38: one FV-sized block, then terminator. (Read-only parser
    # uses FvLength; these fields keep the header structurally conventional.)
    struct.pack_into("<IIII", header, 0x38, 1, fv_size, 0, 0)
    checksum = (-sum16(bytes(header))) & 0xFFFF
    struct.pack_into("<H", header, 0x32, checksum)
    assert sum16(bytes(header)) == 0
    body = bytearray(b"\xff" * (fv_size - header_len))
    cursor = 0
    for raw in files:
        cursor = align(cursor, 8)
        if cursor + len(raw) > len(body):
            raise ValueError("synthetic firmware volume too small")
        body[cursor:cursor + len(raw)] = raw
        cursor += len(raw)
    result = bytes(header) + bytes(body)
    assert len(result) == fv_size
    return result


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--manifest", type=Path)
    args = parser.parse_args()
    blob = make_fv()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_bytes(blob)
    sha = hashlib.sha256(blob).hexdigest().upper()
    manifest = {
        "kind": "synthetic-virtual-bios-demo",
        "warning": "SYNTHETIC DEMO ONLY - NOT A REAL BIOS, NOT BOOTABLE, NOT FLASHABLE, NOT FOR USB.",
        "file": args.out.name,
        "size": len(blob),
        "sha256": sha,
        "structure": {"firmware_volumes": 1, "ffs_files": 4, "synthetic_pe_modules": 4},
        "form_records": [{"guid": g, "flag": f} for g, f in FORM_RECORDS],
        "expected_zero_flag_candidates": [g for g, f in FORM_RECORDS if f == 0],
        "expected_status": "unverified_candidate for both fictional GUIDs; never verified_recipe",
    }
    if args.manifest:
        args.manifest.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    print(f"{args.out}: {len(blob)} bytes SHA256 {sha}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
