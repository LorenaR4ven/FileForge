# FileForge

A Windows desktop app for finding and reviewing files and folders in bulk, without relying on Windows Search indexing.

**Status:** v0.2.0 — Phase 02 complete; desktop interface and branding approved. Production/environmental validation remains pending; see the roadmap.

## Features

- Single and bulk searches, including lists pasted from Excel.
- Contains, Exact, Starts with, Ends with, Product code, Wildcard and Regex matching.
- Multiple file extensions, custom formats and search options.
- Grouped and list views with shared selection and local result filters.
- Progress, cancellation, partial results and search diagnostics.
- Local-first and offline-first, with no telemetry or mandatory external services.

The search engine reads names and metadata only. File transfer, rename and deletion are not implemented.

## Run locally

Requires Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/LorenaR4ven/FileForge.git
cd FileForge
dotnet restore FileForge.sln --locked-mode
.\scripts\Start-FileForge.ps1 -Build
```

Close any running FileForge window before rebuilding. No administrator privileges are required.

## Build and test

```powershell
dotnet build FileForge.sln -c Release --no-restore
dotnet test FileForge.sln -c Release --no-build --no-restore
```

The full test suite includes a short-lived WPF window and uses synthetic datasets.

## Project

- `src/` — Core engine, filesystem infrastructure and WPF desktop.
- `tests/` — Unit, integration and presentation tests.
- `benchmarks/` — Reproducible synthetic benchmarks.
- `docs/` — Matching rules, dependencies, measurements and validation.

See the [development guide](docs/DEVELOPMENT.md), [roadmap](ROADMAP.md), [architecture](ARCHITECTURE.md) and [latest validation report](docs/UX_REFINEMENT_VALIDATION.md).

Cloud and virtualized folders, including Google Drive Desktop and OneDrive, require provider-specific validation. Directory reparse points are not traversed. Controlled performance follow-up, broader DPI/accessibility and end-to-end shell validation remain pending. Phase 03 has not started.

## License

[MIT](LICENSE). Dependency licenses are listed in [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md).
