param()
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Use-DotNet.ps1')
$version=([xml](Get-Content -Raw (Join-Path $fileForgeRoot 'Directory.Build.props'))).Project.PropertyGroup.Version
$releaseLabel=([xml](Get-Content -Raw (Join-Path $fileForgeRoot 'Directory.Build.props'))).Project.PropertyGroup.FileForgeReleaseLabel
$nativeVersion=[Version]$version
$fileVersion='{0}.{1}.{2}.{3}' -f $nativeVersion.Major,$nativeVersion.Minor,[Math]::Max(0,$nativeVersion.Build),[Math]::Max(0,$nativeVersion.Revision)
$outputRoot=Join-Path $fileForgeRoot "artifacts/distribution/v$releaseLabel/win-x64"
$payload=Join-Path $outputRoot 'portable'
if(-not(Test-Path -LiteralPath (Join-Path $payload 'fileforge-payload.json'))){throw 'Run Publish-FileForge.ps1 first; the portable payload must be complete.'}
& (Join-Path $PSScriptRoot 'Get-NSIS.ps1')
$compiler=Join-Path $fileForgeRoot '.tools/nsis/nsis-3.13/makensis.exe'
$hostOutput=Join-Path $outputRoot 'setup-host'
& dotnet publish (Join-Path $fileForgeRoot 'src/FileForge.SetupHost/FileForge.SetupHost.csproj') --artifacts-path (Join-Path $fileForgeRoot 'artifacts/publish-build') -p:FileForgePackaging=true -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.15 -p:PublishSingleFile=true -p:PublishTrimmed=false -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o $hostOutput -m:1 /nodeReuse:false /p:UseSharedCompilation=false
if($LASTEXITCODE -ne 0){throw 'Self-contained setup-host publication failed.'}
$images=Join-Path $outputRoot 'installer-branding'
& powershell.exe -NoProfile -NonInteractive -STA -File (Join-Path $PSScriptRoot 'Render-InstallerBranding.ps1') -OutputDirectory $images
if($LASTEXITCODE -ne 0){throw 'Existing vector branding export failed.'}
Copy-Item -LiteralPath (Join-Path $fileForgeRoot '.tools/nsis/nsis-3.13/COPYING') -Destination (Join-Path $outputRoot 'NSIS-COPYING.txt')
$installer=Join-Path $outputRoot "FileForge-$releaseLabel-win-x64-setup.exe"
& $compiler /V3 "/DVERSION=$version" "/DFILE_VERSION=$fileVersion" "/DRELEASE_LABEL=$releaseLabel" "/DOUTPUT=$installer" "/DHOST=$(Join-Path $hostOutput 'FileForge.SetupHost.exe')" "/DPAYLOAD=$payload" "/DBRAND=$(Join-Path $fileForgeRoot 'src/FileForge.Desktop/Assets/Branding')" "/DIMAGES=$images" (Join-Path $fileForgeRoot 'packaging/FileForge.nsi')
if($LASTEXITCODE -ne 0){throw 'NSIS compilation failed; no valid installer release is claimed.'}
[ordered]@{Version=$version;Installer=$installer;InstallerBytes=(Get-Item -LiteralPath $installer).Length;InstallerSha256=(Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash;Compiler='NSIS 3.13';Compression='zlib';RequestExecutionLevel='user';Signed=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $outputRoot 'installer.json')
Get-Content -Raw -LiteralPath (Join-Path $outputRoot 'installer.json')