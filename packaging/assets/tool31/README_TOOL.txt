One-USB BIOS Tool v3.1-auto
============================
Target: HUAWEI MateBook 14s 2023 / HKFG-XX / official BIOS 1.15

v3.1 = v3.0 proven capture path + GOP high-resolution diagnostics/fixes.
Unchanged and already proven on this laptop in v3.0:
  - BootCurrent=0 trusted; one-shot BootNext=0 written, verified and used by F10.
  - Auto pending marker consumed; BIOSAUTO.EFI runs; one BIOSSTATE.PAK written.
  - PAK v1: READER.TXT + 18 raw variables + MANIFEST.TSV, per-entry and overall CRC32.
  - Single Write/Flush; completed capture triggers automatic Cold reset after ~2s.
  - Manual [2] still runs BIOSSTATE.EFI: wait key, shutdown. No SPI/NVRAM writes.

FILES ON THIS USB
  EFI\BOOT\BOOTX64.EFI     launcher v3.1-auto (89,600 bytes)
  EFI\BOOT\BIOSSTATE.EFI   manual reader v3.1 (69,120 bytes)
  EFI\BOOT\BIOSAUTO.EFI    auto reader v3.1 (69,120 bytes)
  EFI\BOOT\SREP.EFI        original tested SREP, unchanged
  EFI\BOOT\SREP_Config.cfg / SREP_Config.cfg unchanged (known-good 1.15 recipe)

WHY v3.1: v3.0 WAS FAST BUT GOP DID NOT ENGAGE
  v3.0 real run completed capture in about 2 seconds (was 64s), wrote a valid
  10,898-byte PAK and auto-restarted Windows. But both boots logged:
    [ui] graphics=0 width=0 height=0 scale=0 cols=0 rows=0
  so the high-resolution graphics UI never activated; text fallback was used.
  v3.0 did not record which initialization condition declined GOP.

v3.1 SHARED UI INITIALIZATION (same code in all three EFIs)
  1. Locate GOP with compatibility chain:
       LocateProtocol(GOP GUID)
       -> HandleProtocol(ConsoleOutHandle, GOP GUID)
       -> LocateHandleBuffer(ByProtocol, GOP GUID) + HandleProtocol each.
  2. Record locate_via and each status.
  3. Record MaxMode, current Mode, current W/H, PixelFormat.
  4. Geometry: QVGA-or-higher modes only when they yield at least 60 columns
     and 16 rows after margins; current 1024x768 is now accepted (60x22).
     Integer glyph scale = min(W/1200,H/700), clamped 1..3. Max backbuffer
     <= 16,000,000 pixels (~64 MiB), <=8192 each axis.
  5. If QueryMode exists, inspect other modes and choose the largest suitable
     pixel area. Current mode wins an area tie, so no needless SetMode.
     Otherwise use SetMode to switch to a higher suitable mode.
  6. Allocate BGRX backbuffer, fill dark background, initial full-frame
     BufferToVideo Blt. On any failure free the buffer, try next suitable
     candidate; if all fail, restore the original GOP mode when changed and
     keep the native text-console UI fallback.
  7. Progress widget remains identical across launcher and readers:
     24 cells in text fallback; in GOP it uses 9..64 cells based on columns.
     Typical tested layouts: 1024x768 scale1 bar9; 1280x720 scale1 bar25;
     1920x1080 scale1 bar64; 2520x1680 scale2 bar23 with 32x64 glyph cells.
  Text fallback remains available, so a GOP incompatibility cannot leave the
  user without a UI. No firmware/NVRAM is modified by UI initialization.

DIAGNOSIS IN TOOLDIAG.TXT AND TOOLAUTO.TXT
  Keep both files. Each boot now contains:
    [ui-diag] reason=... locate_via=... locate_status=... console_status=...
              handle_buffer_status=...
    [ui-diag] max_mode=... current_mode=... current_w=... current_h=...
              pixel_format=...
    [ui-diag] modes_queried=... suitable_modes=... selected_mode=... changed=...
    [ui-diag] alloc_bytes=... alloc_status=... setmode_status=...
              restore_status=... blt_status=...
  Status 0x0000000000000000 = EFI_SUCCESS.
  Status 0xFFFFFFFFFFFFFFFF = not attempted / not applicable.
  Other values usually 0x8000000000000003 = unsupported or ...000E = not found.
  locate_via: 1=LocateProtocol, 2=ConsoleOutHandle, 3=HandleBuffer.
  reason codes:
    0 OK, GOP framebuffer active
    1 core services missing (should not happen in normal launcher)
    2 GOP protocol not found by any method
    3 GOP returned invalid Mode/Info/Blt pointers
    4 no suitable mode geometry (see current_w/current_h/max_mode)
    5 AllocatePool failed for candidate backbuffer(s)
    6 SetMode failed (or unavailable) for candidate(s)
    7 initial GOP Blt BufferToVideo failed for candidate(s)
  changed=1 means SetMode was used successfully. If all candidates failed,
  restore_status records restoring the original mode.
  READER.TXT inside BIOSSTATE.PAK also ends with ui=gop or ui=text-fallback,
  reason, selected_mode, width and height for cross-checking after reboot.

NEXT TEST (current E state: no pending marker, v3.0 runtime outputs archived)
  Restart -> F7/F12 choose this USB -> expect v3.1-auto.
  Ideally you now see a larger readable dark-navy UI drawn by GOP instead of
  the small firmware text console. Press [1], watch the unified green bar,
  F10, then BIOSAUTO collects, shows Done and auto-restarts in ~2 seconds.
  On return report whether the UI was visibly high-resolution or still looked
  like the plain text console. We will read reason/locate/mode/alloc/Blt fields.
  If still text fallback: diagnostics now identify the exact failing stage.
  If graphics show but layout/font is wrong, report/photo the last label.
  If black screen: long-press power off and boot Windows normally; no firmware
  was written by this UI. Rollback to proven v3.0 files is in the kit.

FINAL SHA-256 (payload)
  BOOTX64.EFI v3.1-auto:
    D13728B53C3813E3CB3CA0763CAC3DBAB3753D6241C81DE07A5FEC85BD01D00B
  BIOSSTATE.EFI v3.1-manual:
    306D5B811E55465114B63B4F1A9B0C333C575E7EA0BE05DDBC684FECF0EEED53
  BIOSAUTO.EFI v3.1-auto:
    ED1F4C40D18E09A318C47C4610D5468FA7B7F854AEC7941FBBD5825C2C337C69
