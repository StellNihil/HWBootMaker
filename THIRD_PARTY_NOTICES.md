# Third-party components / notices

HWBootMaker bundles a static firmware analyzer, boot files, and (in the
WinUI 3 release) a self-contained native Microsoft desktop runtime.
Third-party components retain their own licenses; no warranty is provided.

| Component | Version / source | Purpose |
|---|---|---|
| Python runtime | 3.12 via PyInstaller | CLI engine runtime (PSF license) |
| PyInstaller bootloader | 6.22.3 | CLI one-file packaging (GPL with bootloader exception) |
| pefile | 2024.8.26 | read-only PE parsing (MIT) |
| 7-Zip | console exe/dll bundled with FWAtlas | static extraction of vendor update packages |
| SREP | 0.1.4c, SHA-256 53375D86...F7DCD6 | unsigned third-party runtime patcher |
| BIOS Tool v3.1 EFI files | this project, SHA-256s in README | optional full-profile launcher/readers |
| FWAtlas engine | this project v1.0.0 | static extraction / UEFI inventory / candidate discovery |
| .NET Runtime / .NET SDK | 8.0, Microsoft, MIT | self-contained WinUI desktop runtime |
| Windows App SDK / WinUI 3 | 1.8.260921001, Microsoft, MIT | native Windows UI, XAML and windowing |
| Windows SDK BuildTools | 10.0.28000.3231, Microsoft | build-time SDK assets |

Relevant license texts and Microsoft notices are included in the release
`licenses/` directory. SREP is a community project; it has not endorsed this
tool. Running SREP is optional and at the user's risk, normally requiring
Secure Boot OFF.
