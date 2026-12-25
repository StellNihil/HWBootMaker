# Third-party components / notices — BIOS Menu Studio

BIOS Menu Studio is a local static firmware menu viewer. Starting with v1.10.0,
the original source code authored for this tool is licensed under
GPL-3.0-or-later (GNU GPL version 3 or any later version). See `LICENSE`
(project notice, Copyright (C) 2026 DeepSeek; project initiator StellNihil)
and `COPYING` (complete unmodified GNU GPLv3 text from gnu.org). Earlier
published releases that were offered under MIT retain the rights granted
with those copies; the current source and builds use GPL-3.0-or-later.

The following third-party projects/components are used, bundled, generated as
optional kits, or explicitly credited. They retain their own licenses and
copyrights; this project's GPL does not replace their terms. No third-party
project has endorsed or warranted this application.

FWAtlas, HWBootMaker's original source, and BIOS Tool v3.1 original assets are
project components rather than external third-party dependencies.

| Component | Version / copyright | License / notice | Use in this tool |
|---|---|---|---|
| IFRExtractor RS | v1.6.1, LongSoft, https://github.com/LongSoft/IFRExtractor-RS | Unmodified upstream release binary; consult the upstream repository/release for its license and notices. | Extract human-readable UEFI IFR text in the frozen backend. |
| 7-Zip (7z.exe / 7z.dll) | 25.01, Copyright (C) 1999-2025 Igor Pavlov; bundled with FWAtlas | GNU LGPL as main license; BSD-style terms for parts of 7z.dll; some 7z.dll code has GNU LGPL with unRAR restriction. Full text: `licenses/7zip_LICENSE.txt`. | Static extraction of vendor update packages; input firmware is not executed. |
| Python Runtime | 3.12, Python Software Foundation | Python Software Foundation (PSF) License; `licenses/Python_LICENSE.txt`. | Runtime inside frozen BIOSMenuCore and HWBootMaker engines. |
| PyInstaller bootloader | 6.22.3, PyInstaller project | GPLv2-or-later with PyInstaller bootloader exception, permitting non-GPL bundled applications; `licenses/PyInstaller_COPYING.txt`. | Freeze Python backends to single-file executables. Its bootloader exception is independent of this tool's own GPL-3.0-or-later licensing. |
| pefile | 2024.8.26, Ero Carrera and contributors | MIT License; `licenses/pefile_LICENSE.txt`. | Read-only PE/UEFI module parsing in the frozen backend. |
| .NET Runtime / .NET SDK | 8.0, Microsoft | MIT License; `licenses/dotNET_LICENSE.txt`; Microsoft third-party notices: `licenses/dotNET_ThirdPartyNotices.txt`. | Self-contained runtime for the WinUI GUI. |
| Windows App SDK / WinUI 3 | 1.8.260921001, Microsoft | MIT License; `licenses/WindowsAppSDK_LICENSE.txt`; `licenses/WindowsAppSDK_NOTICE.txt`. | Native windows, XAML controls, composition and title-bar integration. |
| SREP | 0.1.4c, third-party community project; binary SHA-256 `53375D86...F7DCD6` | Third-party component under its upstream terms; no endorsement by its authors. | Optional unsigned runtime patcher packaged only into explicitly generated Full/SREP tool kits. The menu viewer never executes it. Runtime patching normally requires Secure Boot off and is at the user's risk. |
| Windows SDK BuildTools | 10.0.28000.3231, Microsoft | Microsoft SDK/build-time license terms. | Build-time manifest/resource tooling; not part of runtime menu analysis. |
| DeepSeek Harness (DSH) | Development platform / attribution, DeepSeek, https://github.com/deepseek-ai/deepseek-harness | Official `powered by dsh` badge asset used unmodified at its specified 121x20 render size. DSH is a development platform/acknowledgment, not a claim that its own license governs this tool. | This tool was developed with DeepSeek Harness assistance; the official badge and project attribution appear on the in-app About page. |

## Bundled notice texts

The `licenses/` directory collects full texts/notices available from the used
upstream distributions:

- `7zip_LICENSE.txt`
- `Python_LICENSE.txt`
- `PyInstaller_COPYING.txt`
- `pefile_LICENSE.txt`
- `dotNET_LICENSE.txt`, `dotNET_ThirdPartyNotices.txt`
- `WindowsAppSDK_LICENSE.txt`, `WindowsAppSDK_NOTICE.txt`

IFRExtractor RS is distributed under its upstream project terms; obtain any
required upstream notice/license text directly from its repository/release.
For SREP, refer to its upstream distribution; it is an optional third-party
runtime component, not part of the GPL-licensed original source of this
desktop viewer. Third-party MIT-licensed components (pefile, .NET, Windows App
SDK) remain MIT-licensed works.

The in-app About page (`关于本工具`) shows an itemized third-party attribution
list, the official DSH badge, author DeepSeek, project initiator StellNihil,
test device MateBook14s 2023 (HKFG-16), a free-use/no-payment notice, and the
complete GNU GPL version 3 text loaded from `COPYING`. The badge PNG is byte-for-byte the official asset
(SHA-256 `F2C4F5EC9CBE847C0C763545C4D839EFA8485BC74203733D0A0E8259F233C653`).

## Free use and corresponding source

The official build is offered for free use: no payment, subscription or paid
licence key is required. This project statement does not restrict GPL rights;
the GPL itself permits charging for copies. GPL-3.0-or-later also requires that
recipients of binaries can obtain the corresponding source under the same
license. The project's source tree (including build scripts, launcher source,
license notices and the exact bundled-asset rules) is the corresponding source
for this build; redistributors must comply with GPL source and notice duties.

## Author artwork and character illustrations (added in v1.12.0)

The author avatar and full-body illustrations are credited separately in
[`ARTWORK_NOTICES.md`](ARTWORK_NOTICES.md) and are bundled under
`Assets\Artwork\`. The two circular avatars were made by Kling for DeepSeek. The
style-adjusted high-resolution full-body illustration supplied as
`V2全身照.png` replaces the earlier `大肥鱼原装.webp`; the original copyright
ownership is unchanged: BiliBili@ZipZipPipe. It is shown only inside the
hidden author-letter easter egg, not in the public About-page gallery.
These pictures are not part of this project's GPL-licensed original source
code and are not relicensed under the GPL by this notice. See
`ARTWORK_NOTICES.md` for the per-image attribution, supplied-file hashes,
the superseded artwork record and the lossless PNG conversion record.
