# Dot-source from any directory: . ./scripts/Use-DotNet.ps1
$fileForgeRoot = Split-Path -Parent $PSScriptRoot
$fileForgeLocalSdk = Join-Path $fileForgeRoot '.tools/dotnet'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:VSTEST_TELEMETRY_OPTEDIN = '0'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_HOME = Join-Path $fileForgeRoot '.tools/cli'
$env:NUGET_PACKAGES = Join-Path $fileForgeRoot '.tools/packages'
if (Test-Path -LiteralPath (Join-Path $fileForgeLocalSdk 'dotnet.exe')) {
    $env:DOTNET_ROOT = $fileForgeLocalSdk
    $env:PATH = $fileForgeLocalSdk + [IO.Path]::PathSeparator + $env:PATH
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK or place a portable SDK in .tools/dotnet first. See README.md.'
}
