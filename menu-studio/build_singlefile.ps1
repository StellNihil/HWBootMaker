param(
    [string]$Version = '1.13.0',
    [string]$RuntimePublish = '',
    [string]$ExternalVersion = ''
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($RuntimePublish)) { $RuntimePublish = Join-Path $root 'publish\win-x64' }
$RuntimePublish = (Resolve-Path -LiteralPath $RuntimePublish).Path
foreach ($required in 'BIOSMenuStudio.exe','BIOSMenuStudio.dll','BIOSMenuStudio.pri','engine\BIOSMenuCore.exe','engine\HWBootMaker.exe') {
    if (-not (Test-Path -LiteralPath (Join-Path $RuntimePublish $required))) { throw "Runtime publish is missing $required" }
}
$buildDir = Join-Path $root 'build\singlefile'
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null
$payload = Join-Path $buildDir 'BIOSMenuStudioPayload.zip'
if (Test-Path -LiteralPath $payload) { Remove-Item -LiteralPath $payload -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($RuntimePublish, $payload, [IO.Compression.CompressionLevel]::Optimal, $false)
$payloadHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $payload).Hash.ToLowerInvariant()
$innerExeHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $RuntimePublish 'BIOSMenuStudio.exe')).Hash.ToLowerInvariant()
$payloadHashFile = Join-Path $buildDir 'BIOSMenuStudioPayload.sha256'
$innerHashFile = Join-Path $buildDir 'BIOSMenuStudioInnerExe.sha256'
[IO.File]::WriteAllText($payloadHashFile, $payloadHash, [Text.Encoding]::ASCII)
[IO.File]::WriteAllText($innerHashFile, $innerExeHash, [Text.Encoding]::ASCII)
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw 'Microsoft .NET Framework 4.x C# compiler not found.' }
$source = Join-Path $root 'src\BIOSMenuStudio.Launcher\Launcher.cs'
$manifest = Join-Path $root 'src\BIOSMenuStudio.Launcher\app.manifest'
$icon = Join-Path $root 'src\BIOSMenuStudio.Gui\Assets\app.ico'
$releaseName = if ([string]::IsNullOrWhiteSpace($ExternalVersion)) { "BIOSMenuStudio_v$Version" } else { "BIOSMenuStudio_$ExternalVersion" }
$releaseDir = Join-Path (Split-Path $root -Parent) "release\$releaseName"
New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
$output = Join-Path $releaseDir 'BIOSMenuStudio.exe'
if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Force }
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32manifest:$manifest /win32icon:$icon `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    /resource:"$payload,BIOSMenuStudioPayload.zip" /resource:"$payloadHashFile,BIOSMenuStudioPayload.sha256" /resource:"$innerHashFile,BIOSMenuStudioInnerExe.sha256" `
    /out:$output $source
if ($LASTEXITCODE -ne 0) { throw "Launcher compilation failed: $LASTEXITCODE" }
$info = Get-Item -LiteralPath $output
$finalHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $output).Hash.ToLowerInvariant()
$sidecar = Join-Path (Split-Path $root -Parent) "release\$releaseName.sha256"
[IO.File]::WriteAllText($sidecar, ($finalHash + '  BIOSMenuStudio.exe' + "`n"), [Text.Encoding]::ASCII)
if (Test-Path -LiteralPath "$output.sha256") { Remove-Item -LiteralPath "$output.sha256" -Force }
Write-Output "single_exe=$output"
Write-Output "single_exe_bytes=$($info.Length)"
Write-Output "single_exe_sha256=$finalHash"
Write-Output "payload_bytes=$((Get-Item -LiteralPath $payload).Length)"
Write-Output "payload_sha256=$payloadHash"
Write-Output "inner_exe_sha256=$innerExeHash"
