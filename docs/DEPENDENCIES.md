# Dependencies and licensing

Reviewed on 2026-11-27 before selecting each package set. FileForge source is MIT-licensed (LICENSE). Core, Infrastructure and the benchmark executable have **no external runtime NuGet dependencies**. Desktop adds only the approved MVVM Toolkit below. .NET 10 LTS/BCL is the platform; SDK 10.0.404 / runtime 10.0.15 was used locally. The SDK is an ignored development tool, not an application component.

## Phase 02 runtime dependency

| Package | Version | License | Need / maintenance / compatibility |
|---|---|---|---|
| CommunityToolkit.Mvvm | 8.4.0 | MIT | Required by the Phase 02 stack; provides ObservableObject and sync/async commands without a visual framework or DI container. Microsoft/.NET Foundation-maintained, net8.0/netstandard targets usable from net10.0-windows. MIT allows free commercial use with its notice obligations |

The downloaded package's .nuspec license expression was verified as MIT, and the exact graph/hash is locked in Desktop/packages.lock.json. This package has no resolved transitive runtime package dependencies in this project. Source: [official NuGet package and license](https://www.nuget.org/packages/CommunityToolkit.Mvvm/8.4.0), [Microsoft toolkit documentation](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/). WPF/XAML and native folder/shell APIs are platform components, not additional third-party packages.

## Direct test dependencies

| Package | Version | License | Necessity and maintenance |
|---|---|---|---|
| xunit.v3.mtp-off | 3.2.2 | Apache-2.0 | Required xUnit v3 tests; maintained upstream, pinned stable v3 API. Variant excludes Microsoft Testing Platform and its telemetry dependencies |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | VSTest discovery/execution of xUnit v3; maintained upstream adapter supporting v3 |
| Microsoft.NET.Test.Sdk | 18.0.2 | MIT | `dotnet test` host; maintained Microsoft VSTest release, serviced patch of 18.0 |

All are development-only (`PrivateAssets=all`) and compatible with net10.0. MIT and Apache-2.0 permit free commercial use with their notice/license obligations. No subscription or hosted service is required. Newer upstream versions exist; versions are pinned for reproducibility, not claimed to be the latest. NuGet restore performed its vulnerability audit without warnings for this resolved graph.

Primary sources: [xUnit package, dependencies and Apache license](https://www.nuget.org/packages/xunit.v3.mtp-off/3.2.2), [adapter and license](https://www.nuget.org/packages/xunit.runner.visualstudio/3.1.5), [Microsoft SDK and MIT license](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.0.2), [.NET support policy](https://dotnet.microsoft.com/platform/support/policy).

## Resolved transitive test graph

The complete versions and package hashes are checked into each test project's `packages.lock.json`. License expressions below were also checked in downloaded `.nuspec` manifests:

| Packages | Version | License |
|---|---|---|
| xunit.v3.assert, xunit.v3.common, xunit.v3.core.mtp-off, xunit.v3.extensibility.core, xunit.v3.runner.common, xunit.v3.runner.inproc.console | 3.2.2 | Apache-2.0 |
| xunit.analyzers | 1.27.0 | Apache-2.0 |
| Microsoft.TestPlatform.TestHost, Microsoft.TestPlatform.ObjectModel, Microsoft.CodeCoverage | 18.0.2 | MIT |
| Microsoft.Bcl.AsyncInterfaces | 6.0.0 | MIT |
| Microsoft.Win32.Registry | 5.0.0 | MIT |
| Newtonsoft.Json | 13.0.3 | MIT |

Registry support was initially a transitive testing-tool dependency. Phase 04 setup now calls the .NET BCL Microsoft.Win32.Registry APIs only through its restricted HKCU deployment backend; normal desktop startup/search/copy does not register integration. Newtonsoft.Json belongs only to the test platform; application-side benchmark output uses System.Text.Json. No test telemetry extension or Application Insights package belongs to the final dependency graph. Use scripts/Use-DotNet.ps1 to opt out of SDK/test-runner telemetry.

No third-party WPF visual framework, BenchmarkDotNet, persistence package or matching library has been added. Phase 04 uses NSIS only as an isolated build tool and installer technology, as recorded below. Built-in Stopwatch and synthetic fixtures are sufficient for measurements.

The Phase 02 UX refinement adds no package dependency. Its action geometries and file-category vectors are original application assets covered by the repository's MIT license; no proprietary format/vendor icon pack, thumbnail provider or shell icon extraction component is included.

## Phase 03

Copy planning/execution, clipboard formats, file streams, Windows file-identity checks and native conflict/folder windows use existing .NET 10/WPF/Windows APIs. No external dependency was added; the existing MIT CommunityToolkit.Mvvm remains the only Desktop runtime NuGet dependency. Existing dependency licenses and lockfiles are unchanged.

## Phase 04 distribution/build dependencies

No new managed application runtime NuGet dependency was added. Microsoft.Win32.Registry is a .NET BCL API used only by explicit setup. The self-contained Windows x64 payload bundles Microsoft.NETCore.App.Runtime.win-x64 and Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.15, under the MIT/platform redistribution notices shipped in portable/licenses. The existing CommunityToolkit.Mvvm 8.4.0 MIT notice is also included.

NSIS 3.13 is a development-only portable compiler, pinned to the official archive SHA-256 BA63DFFC4410EE89193E1CB5A41989991BD77C61068DA17E3156D136B7B0B3D8. Its core/standard plug-ins and the selected zlib compression use zlib/libpng licensing, permitting commercial use; NSIS-COPYING.txt accompanies the generated artifacts. LZMA/bzip2 compression is not selected. Sources: [official release](https://nsis.sourceforge.io/Download), [official licensing](https://nsis.sourceforge.io/License), [per-user execution level](https://nsis.sourceforge.io/Docs/Chapter4.html#4.8.1.37).

The SDK restores Microsoft.NET.ILLink.Tasks 10.0.15 (MIT, verified in its downloaded .nuspec) for setup-helper single-file bundling/analysis. It is build tooling, not a desktop runtime package; WPF trimming remains disabled. Packaging-specific lockfiles/intermediates are isolated in ignored artifacts. The branded BMP export uses built-in Windows PowerShell/WPF, not an added image library. No proprietary installer service, paid component, telemetry or runtime update service is introduced.

## Phase 04 beta correction

No new NuGet/runtime dependency was added. Negative matching uses existing BCL Regex with finite timeouts; thumbnails use Windows WIC/WPF, Shell image cache and native metadata APIs already supplied by Windows/.NET. No PSD/AI/INDD reader, image package or paid service is bundled. Existing CommunityToolkit.Mvvm 8.4.0 (MIT), runtime redistribution notices and NSIS licensing remain unchanged. Benchmark-only CopyFileEx and bounded Parallel controls use existing platform APIs.
