# Development guide

## Stack and projects

FileForge uses C#/.NET 10, WPF/XAML and CommunityToolkit.Mvvm. Core defines search contracts and matching; Infrastructure implements filesystem enumeration; Desktop owns presentation and explicit Windows shell actions. See [ARCHITECTURE.md](../ARCHITECTURE.md).

## Setup

Install the .NET 10 SDK on Windows. Alternatively, place an official portable SDK in `.tools/dotnet` (ignored by Git), then dot-source `scripts/Use-DotNet.ps1`. That helper selects the local SDK, sets DOTNET_ROOT, opts out of development-tool telemetry and keeps caches in `.tools`.

```powershell
. ./scripts/Use-DotNet.ps1
dotnet restore FileForge.sln --locked-mode --disable-parallel -m:1
dotnet build FileForge.sln -c Release --no-restore -m:1
dotnet test FileForge.sln -c Release --no-build --no-restore -m:1
./scripts/Start-FileForge.ps1
```

Close the running app before rebuilding. Use `./scripts/Start-FileForge.ps1 -Build` to rebuild and launch. The framework-dependent executable is generated at `src/FileForge.Desktop/bin/Release/net10.0-windows/FileForge.Desktop.exe`; it needs the .NET 10 Windows Desktop runtime. No installer is included.

The full suite opens a short-lived WPF smoke window. To run logic/integration tests without it, append `--filter 'FullyQualifiedName!~WpfSmokeTests'`. That filtered run is not a complete-suite result.

## Engine API

Reference Infrastructure and Core to use the engine without WPF:

```csharp
using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

var engine = new FileSearchEngine();
var request = SearchRequest.Bulk(
    @"C:\SyntheticDataset", "044\n044 L\t1294",
    new SearchOptions { Mode = MatchMode.ProductCode, Extensions = new[] { ".png", ".ai" } });
var report = await engine.SearchAsync(request, cancellationToken: cancellationToken);
```

The caller supplies `cancellationToken`. Use `SearchRequest.Single` for one term, or construct `SearchRequest` with a string collection. Result callbacks run on the worker; desktop code must marshal UI updates. Errors/cancellation preserve partial matches and mark unmatched terms Unresolved. See [matching rules](MATCHING.md).

## Benchmarks

After a Release build:

```powershell
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- small
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- daily
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- large
```

The optional `stress` scenario generates 1,000,000 synthetic files and has not been measured. The harness checks match associations and cleans only its guarded temporary fixture. It writes fixtures; the production search engine remains read-only.

Measured results and limits: [engine benchmarks](BENCHMARKS.md), [desktop validation](DESKTOP_VALIDATION.md), [UX refinement validation](UX_REFINEMENT_VALIDATION.md). Google Drive Desktop/OneDrive and virtualized-provider validation remain prerequisites for production use in those environments.

## Source publication

The user separately authorized publishing the development source to GitHub after the UX refinement. The user subsequently approved the interface and branding and requested Phase 02 closure with a local v0.2.0 tag. That closure adds no remote push or installer and does not authorize Phase 03. The v0.1.0 baseline history is retained. Outstanding technical/environmental validation is tracked in ROADMAP.md.

## Phase 03 review

Version 0.3.0 preview adds copying; see [transfer behavior](TRANSFERS.md) and [Phase 03 validation](PHASE03_VALIDATION.md). The complete suite includes synthetic disk scales of 100/1,000/10,000 files and native transfer-window tests. Set FILEFORGE_TRANSFER_METRICS to an ignored local JSON prefix and FILEFORGE_TRANSFER_UI_METRICS to a local JSON path to record a new run. The user must approve practical/visual review before a definitive v0.3.0 tag; no remote push or Phase 04 is authorized.

## Phase 04 packages

Use scripts/Publish-FileForge.ps1, scripts/Build-Installer.ps1 and scripts/Verify-Distribution.ps1 for self-contained Windows x64 artifacts. Tested: SDK 10.0.404, pinned runtime 10.0.15, pinned NSIS 3.13; see INSTALLATION.md for inputs, options, license notices, exact output files and safe regeneration. Packaging intermediates and lockfiles are separate from normal builds. The verification probe opens/closes only a temporary synthetic portable instance and performs no real install/Registry write.

Complete Release tests now include startup/Windows argument parsing, native focus and deployment against synthetic files plus an in-memory Registry backend. Real installation, Explorer menus and uninstall must be explicitly authorized before running against the user profile. Never use an actual personal dataset for deployment tests. No definitive v0.4.0 tag, remote publication or Phase 05 work is authorized.
