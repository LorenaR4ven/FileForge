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

Registry support is a transitive testing-tool dependency; FileForge does not call Registry APIs. Newtonsoft.Json belongs only to the test platform; application-side benchmark output uses System.Text.Json. No test telemetry extension or Application Insights package belongs to the final dependency graph. Use scripts/Use-DotNet.ps1 to opt out of SDK/test-runner telemetry.

No third-party WPF visual framework, NSIS, BenchmarkDotNet, persistence package or matching library has been added. Built-in Stopwatch and synthetic fixtures are sufficient for measurements.

The Phase 02 UX refinement adds no package dependency. Its action geometries and file-category vectors are original application assets covered by the repository's MIT license; no proprietary format/vendor icon pack, thumbnail provider or shell icon extraction component is included.

## Phase 03

Copy planning/execution, clipboard formats, file streams, Windows file-identity checks and native conflict/folder windows use existing .NET 10/WPF/Windows APIs. No external dependency was added; the existing MIT CommunityToolkit.Mvvm remains the only Desktop runtime NuGet dependency. Existing dependency licenses and lockfiles are unchanged.
