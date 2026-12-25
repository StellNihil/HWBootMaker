# Rebuild HWBootMaker.exe. In this workspace it reuses FWAtlas\.builddeps
# (PyInstaller 6.22.3 + pefile) and the sibling FWAtlas Python engine.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fw = Join-Path (Split-Path $root -Parent) 'FWAtlas'
$py = Join-Path $env:USERPROFILE '.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
if (-not (Test-Path -LiteralPath $py)) { throw 'Edit $py at top of build_release.ps1 to your Python 3.10+ interpreter.' }
if (-not (Test-Path -LiteralPath (Join-Path $fw 'src\fwatlas\analyzer.py'))) { throw 'Sibling FWAtlas source is required.' }
$deps = Join-Path $fw '.builddeps'
if (-not (Test-Path -LiteralPath (Join-Path $deps 'PyInstaller'))) {
    New-Item -ItemType Directory -Force -Path $deps | Out-Null
    & $py -m pip install --target $deps --index-url https://pypi.org/simple --disable-pip-version-check pyinstaller==6.22.3 pefile==2024.8.26
    if ($LASTEXITCODE -ne 0) { throw 'pip install failed' }
}
$assets = Join-Path $root 'packaging\assets'
$env:PYTHONPATH = "$root\src;$fw\src;$deps"
$dist = Join-Path $root 'dist'
$work = Join-Path $root 'build\pyinstaller'
$spec = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $dist,$spec | Out-Null
& $py -m PyInstaller --noconfirm --clean --onefile --console --name HWBootMaker `
    --distpath $dist --workpath $work --specpath $spec --paths "$root\src;$fw\src;$deps" `
    --add-binary "$assets\7zip\7z.exe;resources/7zip" `
    --add-binary "$assets\7zip\7z.dll;resources/7zip" `
    --add-data "$assets\7zip\License.txt;resources/7zip" `
    --add-data "$assets\srep\BOOTX64.EFI;resources/srep" `
    --add-data "$assets\tool31\BOOTX64.EFI;resources/tool31" `
    --add-data "$assets\tool31\BIOSSTATE.EFI;resources/tool31" `
    --add-data "$assets\tool31\BIOSAUTO.EFI;resources/tool31" `
    --add-data "$assets\tool31\README_TOOL.txt;resources/tool31" `
    (Join-Path $root 'hwbootmaker_entry.py')
if ($LASTEXITCODE -ne 0) { throw 'PyInstaller failed' }
$f = Get-Item -LiteralPath (Join-Path $dist 'HWBootMaker.exe')
Write-Output ("Built {0} bytes SHA256 {1}" -f $f.Length, (Get-FileHash -Algorithm SHA256 -LiteralPath $f.FullName).Hash)
