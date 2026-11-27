param([switch]$Build)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Use-DotNet.ps1')
$desktopProject = Join-Path $fileForgeRoot 'src/FileForge.Desktop/FileForge.Desktop.csproj'
$desktopExe = Join-Path $fileForgeRoot 'src/FileForge.Desktop/bin/Release/net10.0-windows/FileForge.Desktop.exe'
if ($Build -or -not (Test-Path -LiteralPath $desktopExe)) {
    dotnet build $desktopProject -c Release -m:1
    if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed.' }
}
# WPF is intentionally visible; this is the interactive application requested by the user.
Start-Process -FilePath $desktopExe
