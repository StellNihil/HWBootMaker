# Reproduce BIOS Menu Studio v1.0.0 in the existing HWBootMaker workspace.
# Prerequisites: Python 3.12 with PyInstaller 6.22.3 + pefile (workspace FWAtlas\.builddeps is reused),
# .NET 8 SDK, NuGet access for the first restore, Windows x64.
param([string]$Python = "", [string]$Dotnet = "")
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$hw = Split-Path $root -Parent
$tools = Join-Path $hw '.buildtools'
$fw = Join-Path (Split-Path $hw -Parent) 'FWAtlas'
if (-not $Dotnet) {
    $local = Join-Path $tools 'dotnet\dotnet.exe'
    $Dotnet = if (Test-Path -LiteralPath $local) { $local } else { (Get-Command dotnet -ErrorAction Stop).Source }
}
if (-not $Python) {
    $known = Join-Path $env:USERPROFILE '.dsh\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
    $Python = if (Test-Path -LiteralPath $known) { $known } else { (Get-Command python -ErrorAction Stop).Source }
}
$env:TEMP = Join-Path $tools 'tmp'; $env:TMP = $env:TEMP
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'; $env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_HOME = Join-Path $tools 'home'; $env:NUGET_PACKAGES = Join-Path $tools 'nuget'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $tools 'nuget-http'; $env:NUGET_PLUGINS_CACHE_PATH = Join-Path $tools 'nuget-plugins'
$env:MSBUILDDISABLENODEREUSE = '1'; $env:PYTHONIOENCODING = 'utf-8'
New-Item -ItemType Directory -Force -Path $env:TEMP, "$root\dist", "$root\build\backend", "$root\build\spec" | Out-Null

# 1) Frozen Python backend (FWAtlas core + IFR parser + IFRExtractor + bundled 7-Zip).
$env:PYTHONPATH = "$root\backend;$fw\src;$fw\.builddeps"
& $Python -m PyInstaller --noconfirm --clean --onefile --console --name BIOSMenuCore `
    --distpath "$root\dist" --workpath "$root\build\backend" --specpath "$root\build\spec" `
    --paths "$root\backend;$fw\src;$fw\.builddeps" `
    --add-binary "$root\backend\vendor\ifrextractor.exe;resources" `
    --add-binary "$fw\packaging\vendor\7zip\7z.exe;resources" `
    --add-binary "$fw\packaging\vendor\7zip\7z.dll;resources" `
    "$root\backend\biosmenu_core.py"
if ($LASTEXITCODE -ne 0) { throw "BIOSMenuCore build failed: $LASTEXITCODE" }

# 2) Native WinUI 3 self-contained app.
$project = Join-Path $root 'src\BIOSMenuStudio.Gui\BIOSMenuStudio.Gui.csproj'
$publish = Join-Path $root 'publish\win-x64'
& $Dotnet publish $project -c Release -p:Platform=x64 -r win-x64 --self-contained true --nologo -v:minimal -o $publish
if ($LASTEXITCODE -ne 0) { throw "WinUI publish failed: $LASTEXITCODE" }
# XAML compiler outputs these in bin but this SDK's dotnet publish -o omitted them.
# Missing BIOSMenuStudio.pri causes the unpackaged app to fail before its first window.
$bin = Join-Path $root 'src\BIOSMenuStudio.Gui\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64'
foreach ($rel in 'BIOSMenuStudio.pri', 'App.xbf', 'MainWindow.xbf', 'Assets\app.ico') {
    $src = Join-Path $bin $rel
    if (-not (Test-Path -LiteralPath $src)) { throw "Missing generated XAML artifact: $src" }
    $dst = Join-Path $publish $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dst -Parent) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $publish 'engine') | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'dist\BIOSMenuCore.exe') -Destination (Join-Path $publish 'engine\BIOSMenuCore.exe') -Force
# Frozen HWBootMaker v1.0.0 CLI generates real SREP/Full EFI + config kits into each source's outputs.
$kitCli = Join-Path $hw 'dist\HWBootMaker.exe'
if (-not (Test-Path -LiteralPath $kitCli)) { $kitCli = Join-Path $hw 'engine\HWBootMaker.exe' }
if (-not (Test-Path -LiteralPath $kitCli)) { throw 'Missing frozen HWBootMaker CLI generator.' }
if ((Resolve-Path -LiteralPath $kitCli).Path -ne (Join-Path $publish 'engine\HWBootMaker.exe')) {
    Copy-Item -LiteralPath $kitCli -Destination (Join-Path $publish 'engine\HWBootMaker.exe') -Force
}
Write-Host "Published: $publish"
Get-ChildItem -LiteralPath $publish -File | Where-Object { $_.Name -match '^BIOSMenuStudio\.(exe|dll|pri)$' } |
    ForEach-Object { Write-Host ("{0}  {1} bytes  SHA256 {2}" -f $_.Name, $_.Length, (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash) }
# Ship one native Windows 11 EXE: the launcher embeds this verified publish folder,
# shows an environment notice only on Windows 10, and on Windows 11 prepares only the adjacent
# BIOSMenuStudio_Data folder (runtime cache + Workspace) before a single UAC launch.
& (Join-Path $root 'build_singlefile.ps1') -Version '1.13.0' -ExternalVersion 'V1.0_DS' -RuntimePublish $publish
if ($LASTEXITCODE -ne 0) { throw "Single-file packaging failed: $LASTEXITCODE" }
