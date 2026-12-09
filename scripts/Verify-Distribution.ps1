param()
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$version=([xml](Get-Content -Raw (Join-Path $projectRoot 'Directory.Build.props'))).Project.PropertyGroup.Version
$releaseLabel=([xml](Get-Content -Raw (Join-Path $projectRoot 'Directory.Build.props'))).Project.PropertyGroup.FileForgeReleaseLabel
$root=Join-Path $projectRoot "artifacts/distribution/v$releaseLabel/win-x64"
$portable=Join-Path $root 'portable'
$package=Get-Content -Raw -LiteralPath (Join-Path $portable 'fileforge-payload.json')|ConvertFrom-Json
foreach($file in $package.Files){$path=[IO.Path]::GetFullPath((Join-Path $portable $file.Path));if(-not $path.StartsWith([IO.Path]::GetFullPath($portable)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Package manifest escaped portable root'};if((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $file.Sha256){throw ('Package hash mismatch: '+$file.Path)}}
$config=Get-Content -Raw -LiteralPath (Join-Path $portable 'FileForge.Desktop.runtimeconfig.json')|ConvertFrom-Json
if(-not $config.runtimeOptions.includedFrameworks){throw 'Publication does not declare included frameworks'}
$installer=Get-Content -Raw -LiteralPath (Join-Path $root 'installer.json')|ConvertFrom-Json
if((Get-FileHash -LiteralPath $installer.Installer -Algorithm SHA256).Hash -ne $installer.InstallerSha256){throw 'Installer hash mismatch'}
Add-Type -TypeDefinition @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class FileForgePackageResources {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern IntPtr LoadLibraryExW(string file,IntPtr zero,uint flags);
 [DllImport("kernel32.dll",SetLastError=true)] private static extern IntPtr FindResourceW(IntPtr module,IntPtr name,IntPtr type);
 [DllImport("kernel32.dll")] private static extern IntPtr LoadResource(IntPtr module,IntPtr resource);
 [DllImport("kernel32.dll")] private static extern IntPtr LockResource(IntPtr resource);
 [DllImport("kernel32.dll")] private static extern uint SizeofResource(IntPtr module,IntPtr resource);
 [DllImport("kernel32.dll")] private static extern bool FreeLibrary(IntPtr module);
 public static string Manifest(string path) {
  var module=LoadLibraryExW(path,IntPtr.Zero,0x22); if(module==IntPtr.Zero)throw new InvalidOperationException("Cannot load PE as data");
  try {var resource=FindResourceW(module,(IntPtr)1,(IntPtr)24);if(resource==IntPtr.Zero)throw new InvalidOperationException("Missing execution manifest");var size=SizeofResource(module,resource);var bytes=new byte[size];Marshal.Copy(LockResource(LoadResource(module,resource)),bytes,0,bytes.Length);return Encoding.UTF8.GetString(bytes);}
  finally {FreeLibrary(module);}
 }
}
"@
$executionManifest=[FileForgePackageResources]::Manifest($installer.Installer)
if($executionManifest -notmatch 'requestedExecutionLevel[^>]*level="asInvoker"'){throw 'Installer requests an unexpected execution level'}
[IO.File]::WriteAllText((Join-Path $root 'installer-execution-manifest.xml'),$executionManifest,[Text.UTF8Encoding]::new($false))
$bytes=[IO.File]::ReadAllBytes($installer.Installer);$pe=[BitConverter]::ToInt32($bytes,0x3c);$optional=$pe+24;$magic=[BitConverter]::ToUInt16($bytes,$optional);$directories=if($magic -eq 0x20b){$optional+112}else{$optional+96};$certificateBytes=[BitConverter]::ToUInt32($bytes,$directories+4*8+4)
if($certificateBytes -ne 0){throw 'Signing state changed; review documentation before distribution'}
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('FileForge-portable-check-'+[guid]::NewGuid().ToString('N'))
$source=Join-Path $testRoot 'Árvore 日本語 com espaços';[IO.Directory]::CreateDirectory($source)|Out-Null
$fixture=Join-Path $source '001-synthetic.txt';[IO.File]::WriteAllText($fixture,'FileForge isolated portable launch fixture',[Text.UTF8Encoding]::new($false));$before=(Get-FileHash -LiteralPath $fixture -Algorithm SHA256).Hash
$start=[Diagnostics.ProcessStartInfo]::new((Join-Path $portable 'FileForge.Desktop.exe'))
$start.UseShellExecute=$false;$start.ArgumentList.Add('--source');$start.ArgumentList.Add($source)
$start.Environment['DOTNET_ROOT']=Join-Path $testRoot 'no-dotnet-installed';$start.Environment['DOTNET_MULTILEVEL_LOOKUP']='0'
$process=[Diagnostics.Process]::Start($start)
try {
 $clock=[Diagnostics.Stopwatch]::StartNew()
 do {if($process.HasExited){throw ('Portable app exited before window creation: '+$process.ExitCode)};Start-Sleep -Milliseconds 100;$process.Refresh()}while($process.MainWindowHandle -eq [IntPtr]::Zero -and $clock.Elapsed.TotalSeconds -lt 15)
 if($process.MainWindowHandle -eq [IntPtr]::Zero){throw 'Portable startup did not create a window in time'}
 $core=@($process.Modules|Where-Object ModuleName -eq 'coreclr.dll')
 if($core.Count -ne 1 -or -not $core[0].FileName.StartsWith([IO.Path]::GetFullPath($portable)+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Portable app did not load its local CoreCLR runtime'}
 $localRuntime=$core[0].FileName
 $closed=$process.CloseMainWindow()
 if(-not $process.WaitForExit(10000)){throw 'Portable smoke did not close normally'}
 if($process.ExitCode -ne 0){throw ('Portable app exit: '+$process.ExitCode)}
 $after=(Get-FileHash -LiteralPath $fixture -Algorithm SHA256).Hash
 if($before -ne $after -or @(Get-ChildItem -LiteralPath $source -File).Count -ne 1){throw 'Synthetic startup source was modified'}
 [ordered]@{Version=$version;PayloadHashesVerified=$package.Files.Count;InstallerLevel='asInvoker (RequestExecutionLevel user)';InstallerSigned=$false;PortableWindowCreated=$true;LocalCoreClr=$localRuntime;DotnetRootSetToMissingFolder=$true;SourceUnicodeAndSpaces=$true;SourcePreserved=$true;ExitCode=$process.ExitCode;RealInstallationExecuted=$false;RealRegistryWrites=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $root 'verification.json')
 Get-Content -Raw -LiteralPath (Join-Path $root 'verification.json')
} finally {
 if(-not $process.HasExited){$process.Kill();$process.WaitForExit()};$process.Dispose()
 $absolute=[IO.Path]::GetFullPath($testRoot);$temp=[IO.Path]::GetFullPath([IO.Path]::GetTempPath())
 if([IO.Path]::GetDirectoryName($absolute) -ne [IO.Path]::TrimEndingDirectorySeparator($temp) -or -not [IO.Path]::GetFileName($absolute).StartsWith('FileForge-portable-check-')){throw 'Unsafe synthetic cleanup path'}
 if((Test-Path -LiteralPath $fixture) -and (Get-FileHash -LiteralPath $fixture -Algorithm SHA256).Hash -eq $before){[IO.File]::Delete($fixture)}
 if([IO.Directory]::Exists($source) -and -not [IO.Directory]::EnumerateFileSystemEntries($source).GetEnumerator().MoveNext()){[IO.Directory]::Delete($source,$false)}
 if([IO.Directory]::Exists($absolute) -and -not [IO.Directory]::EnumerateFileSystemEntries($absolute).GetEnumerator().MoveNext()){[IO.Directory]::Delete($absolute,$false)}
}