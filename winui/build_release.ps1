# Reproduce the self-contained native WinUI 3 build used for HWBootMaker v1.1.0.
# Requirements: Windows x64, .NET 8 SDK (or pass -Dotnet), NuGet network access.
# The project-local portable SDK at ..\.buildtools\dotnet is used when present.
param([string]$Dotnet = "")
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$hw = Split-Path $root -Parent
$tools = Join-Path $hw '.buildtools'
if (-not $Dotnet) {
    $local = Join-Path $tools 'dotnet\dotnet.exe'
    if (Test-Path -LiteralPath $local) { $Dotnet = $local }
    else { $Dotnet = (Get-Command dotnet -ErrorAction Stop).Source }
}
$env:TEMP = Join-Path $tools 'tmp'
$env:TMP = $env:TEMP
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_HOME = Join-Path $tools 'home'
$env:NUGET_PACKAGES = Join-Path $tools 'nuget'
$env:NUGET_HTTP_CACHE_PATH = Join-Path $tools 'nuget-http'
$env:NUGET_PLUGINS_CACHE_PATH = Join-Path $tools 'nuget-plugins'
$env:MSBUILDDISABLENODEREUSE = '1'
New-Item -ItemType Directory -Force -Path $env:TEMP, $env:DOTNET_CLI_HOME, $env:NUGET_PACKAGES, $env:NUGET_HTTP_CACHE_PATH | Out-Null
$project = Join-Path $root 'src\HWBootMaker.Gui\HWBootMaker.Gui.csproj'
$publish = Join-Path $root 'publish\win-x64'
& $Dotnet publish $project -c Release -p:Platform=x64 -r win-x64 --self-contained true --nologo -v:minimal -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed: $LASTEXITCODE" }

# The SDK's XAML compiler emits these to the Release bin directory. In this
# environment dotnet publish did not copy them into -o; without HWBootMaker.pri
# the unpackaged app exits with 0xC000027B. Copy generated resources explicitly.
$releaseBin = Join-Path $root 'src\HWBootMaker.Gui\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64'
foreach ($rel in 'HWBootMaker.pri', 'App.xbf', 'MainWindow.xbf', 'Assets\app.ico') {
    $src = Join-Path $releaseBin $rel
    if (-not (Test-Path -LiteralPath $src)) { throw "Missing XAML build artifact: $src" }
    $dest = Join-Path $publish $rel
    New-Item -ItemType Directory -Force -Path (Split-Path $dest -Parent) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dest -Force
}
New-Item -ItemType Directory -Force -Path (Join-Path $publish 'engine') | Out-Null
$cli = Join-Path $hw 'dist\HWBootMaker.exe'
if (-not (Test-Path -LiteralPath $cli)) { $cli = Join-Path $hw 'engine\HWBootMaker.exe' }
if (-not (Test-Path -LiteralPath $cli)) { throw "Missing frozen CLI engine (dist or engine folder)." }
$engineDest = Join-Path $publish 'engine\HWBootMaker.exe'
if ((Resolve-Path -LiteralPath $cli).Path -ne (Join-Path $publish 'engine\HWBootMaker.exe')) {
    Copy-Item -LiteralPath $cli -Destination $engineDest -Force
}
Write-Host "Published: $publish"
Get-ChildItem -LiteralPath $publish -File | Where-Object { $_.Name -match '^HWBootMaker\.(exe|dll|pri)$' } |
    ForEach-Object { Write-Host ("{0}  {1} bytes  SHA256 {2}" -f $_.Name, $_.Length, (Get-FileHash -Algorithm SHA256 -LiteralPath $_.FullName).Hash) }
