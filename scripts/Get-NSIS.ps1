param()
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$tools=Join-Path $projectRoot '.tools/nsis'
$compiler=Join-Path $tools 'nsis-3.13/makensis.exe'
if(Test-Path -LiteralPath $compiler){ & $compiler /VERSION; if($LASTEXITCODE -ne 0){throw 'Existing NSIS compiler failed'}; return }
[IO.Directory]::CreateDirectory($tools)|Out-Null
$archive=Join-Path $tools 'nsis-3.13.zip'
& curl.exe -L --fail --max-time 120 --output $archive 'https://pilotfiber.dl.sourceforge.net/project/nsis/NSIS%203/3.13/nsis-3.13.zip'
if($LASTEXITCODE -ne 0){throw 'NSIS download failed; obtain the official 3.13 portable archive and verify its hash.'}
$expected='BA63DFFC4410EE89193E1CB5A41989991BD77C61068DA17E3156D136B7B0B3D8'
if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expected){throw 'NSIS archive hash mismatch; nothing extracted/executed.'}
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$tools,$true)
& $compiler /VERSION
if($LASTEXITCODE -ne 0){throw 'NSIS compiler failed'}