param([ValidateSet('win-x64')][string]$Runtime='win-x64')
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Use-DotNet.ps1')
$version=([xml](Get-Content -Raw (Join-Path $fileForgeRoot 'Directory.Build.props'))).Project.PropertyGroup.Version
$releaseLabel=([xml](Get-Content -Raw (Join-Path $fileForgeRoot 'Directory.Build.props'))).Project.PropertyGroup.FileForgeReleaseLabel
$outputRoot=Join-Path $fileForgeRoot "artifacts/distribution/v$releaseLabel/$Runtime"
$portable=Join-Path $outputRoot 'portable'
if((Test-Path -LiteralPath $portable) -and [IO.Directory]::EnumerateFileSystemEntries($portable).GetEnumerator().MoveNext()){throw 'Publish output already exists. Preserve it or choose a new source version; this script never recursively deletes output.'}
[IO.Directory]::CreateDirectory($portable)|Out-Null
& dotnet publish (Join-Path $fileForgeRoot 'src/FileForge.Desktop/FileForge.Desktop.csproj') --artifacts-path (Join-Path $fileForgeRoot 'artifacts/publish-build') -p:FileForgePackaging=true -c Release -r $Runtime --self-contained true -p:RuntimeFrameworkVersion=10.0.15 -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false -o $portable -m:1 /nodeReuse:false /p:UseSharedCompilation=false
if($LASTEXITCODE -ne 0){throw 'Self-contained desktop publication failed; output is incomplete and must not be distributed.'}
$legal=Join-Path $portable 'licenses';[IO.Directory]::CreateDirectory($legal)|Out-Null
Copy-Item -LiteralPath (Join-Path $fileForgeRoot 'LICENSE') -Destination (Join-Path $legal 'FileForge-MIT.txt')
Copy-Item -LiteralPath (Join-Path $env:NUGET_PACKAGES 'communitytoolkit.mvvm/8.4.0/License.md') -Destination (Join-Path $legal 'CommunityToolkit.Mvvm-MIT.txt')
$runtimePackage=Join-Path $env:NUGET_PACKAGES 'microsoft.netcore.app.runtime.win-x64/10.0.15'
foreach($name in @('LICENSE.TXT','THIRD-PARTY-NOTICES.TXT')){if(Test-Path -LiteralPath (Join-Path $runtimePackage $name)){Copy-Item -LiteralPath (Join-Path $runtimePackage $name) -Destination (Join-Path $legal ('dotnet-'+$name))}}
$desktopRuntime=Join-Path $env:NUGET_PACKAGES 'microsoft.windowsdesktop.app.runtime.win-x64/10.0.15'
foreach($entry in @(@($runtimePackage,'NETCore'),@($desktopRuntime,'WindowsDesktop'))){foreach($notice in @('LICENSE','LICENSE.TXT','THIRD-PARTY-NOTICES.TXT','THIRD_PARTY_NOTICES.TXT')){$sourceNotice=Join-Path $entry[0] $notice;if(Test-Path -LiteralPath $sourceNotice){Copy-Item -LiteralPath $sourceNotice -Destination (Join-Path $legal ($entry[1]+'-'+$notice))}}}
$files=@(Get-ChildItem -LiteralPath $portable -Recurse -File | Sort-Object FullName | ForEach-Object { [ordered]@{Path=[IO.Path]::GetRelativePath($portable,$_.FullName);Sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash} })
$manifest=[ordered]@{ProductId='FileForge.714b3d10-c191-4149-a821-f1dd3f550cb8';Version=$version;Files=$files}
[IO.File]::WriteAllText((Join-Path $portable 'fileforge-payload.json'),($manifest|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
$zip=Join-Path $outputRoot "FileForge-$releaseLabel-$Runtime-portable.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($portable,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
[ordered]@{Version=$version;Runtime=$Runtime;SelfContained=$true;Trimmed=$false;SingleFile=$false;PortableDirectory=$portable;Files=@(Get-ChildItem -LiteralPath $portable -Recurse -File).Count;UncompressedBytes=(Get-ChildItem -LiteralPath $portable -Recurse -File|Measure-Object Length -Sum).Sum;Zip=$zip;ZipBytes=(Get-Item -LiteralPath $zip).Length;ZipSha256=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $outputRoot 'publication.json')
Get-Content -Raw -LiteralPath (Join-Path $outputRoot 'publication.json')