# FileForge v0.1.0

Independent, read-only Windows file search engine. Locate files and directories in a single filesystem traversal using one or many string terms, without Windows Search indexing, document-content reads or external services. The desktop interface is planned for v0.2.0 and is not part of this delivery.

## Requirements and setup

Windows, Git and **.NET 10 LTS SDK**. The engine itself requires no administrative privileges or NuGet runtime dependencies. Tests use xUnit v3, VSTest adapter and Microsoft Test SDK. The first package restore needs NuGet access; cached builds/tests and all searches work offline.

On the initial development machine no SDK was installed, so a portable official SDK was placed in `.tools/dotnet`, ignored by Git. For another machine install the SDK from [Microsoft](https://dotnet.microsoft.com/download/dotnet/10.0), or use the [official dotnet-install script](https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script) with `-Channel 10.0 -InstallDir .tools/dotnet -NoPath`. No SDK binaries are part of source control.

From the repository root in PowerShell:

```powershell
. ./scripts/Use-DotNet.ps1
dotnet restore FileForge.sln --locked-mode --disable-parallel -m:1
dotnet build FileForge.sln -c Release --no-restore -m:1
dotnet test FileForge.sln -c Release --no-build --no-restore -m:1 --logger trx --results-directory artifacts/test-results
```

The helper opts out of development-tool telemetry, selects a local SDK when available, sets DOTNET_ROOT for test executables, and confines CLI/package caches to `.tools`. There is no FileForge telemetry code. Packages are locked in `packages.lock.json`.

## Use the engine from C#

Reference `src/FileForge.Infrastructure/FileForge.Infrastructure.csproj` and Core (transitive). There is no production CLI or desktop executable yet. The public API works independently of UI:

```csharp
using FileForge.Core.Models;
using FileForge.Infrastructure.Search;

var engine = new FileSearchEngine();
using var cancellation = new CancellationTokenSource();
var options = new SearchOptions
{
    Mode = MatchMode.ProductCode,
    Extensions = new[] { ".png", ".ai" },
    ResultTypes = ResultTypes.Both
};

var request = SearchRequest.Bulk(@"C:\SyntheticDataset", "044\n044 L\t1294", options);
var report = await engine.SearchAsync(request,
    progress: new Progress<SearchProgress>(p => Console.WriteLine($"Inspected: {p.InspectedElements}")),
    onResult: result => Console.WriteLine(result.AbsolutePath),
    cancellationToken: cancellation.Token);

Console.WriteLine($"{report.Summary.Status}: {report.Summary.UniqueFiles} files; {report.Summary.FoundTerms} terms");

// Single search:
var single = await engine.SearchAsync(SearchRequest.Single(@"C:\SyntheticDataset", "044", options));
// Programmatic bulk input: new SearchRequest(source, new[] { "044", "001294" }, options).
```

Callbacks run on the worker thread unless your IProgress implementation marshals them. Cancel through the token source; partial reports preserve results and use Unresolved for zero-match terms after errors/cancellation. See [matching rules](docs/MATCHING.md) and [architecture](ARCHITECTURE.md) for exact semantics and limitations.

## Reproduce benchmarks

```powershell
. ./scripts/Use-DotNet.ps1
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- small
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- daily
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- large
# Future stress run: replace large with stress (1,000,000 files / 5,000 terms).
```

The harness creates and cleans only its own guarded temporary synthetic dataset, prints JSON measurements, checks every match association and returns nonzero on a mismatch. It performs writes solely to generate fixtures; the production search engine remains read-only.

## Real structure

```text
FileForge.sln, global.json, Directory.Build.props, NuGet.Config
src/
  FileForge.Core/             Models, Contracts, Matching, Validation
  FileForge.Infrastructure/   Search, Properties
tests/
  FileForge.UnitTests/
  FileForge.IntegrationTests/
benchmarks/FileForge.Benchmarks/
scripts/Use-DotNet.ps1
docs/                        Matching, dependencies, validation, benchmarks
AGENTS.md, PROJECT.md, ARCHITECTURE.md, ROADMAP.md, DESIGN.md, CHANGELOG.md
```

Read [validation](docs/VALIDATION.md), [benchmarks](docs/BENCHMARKS.md), [dependencies](docs/DEPENDENCIES.md) and [roadmap](ROADMAP.md) for measured outcomes and pending platform validation. No WPF, installer, Registry integration, file operations or persistence implementation has been started.

**Before production use with Google Drive Desktop or virtualized/synchronized directories, validate the intended provider and configuration.** Compatibility, complete enumeration and absence of provider-triggered hydration have not been established. The engine excludes directory reparse subtrees and rejects reparse source roots; see the pending validation matrix in [ROADMAP.md](ROADMAP.md).
