# FileForge

A Windows desktop app for finding and reviewing files and folders in bulk, without relying on Windows Search indexing.

**Status:** v0.3.0 — Phase 03 copy operations completed with user practical/visual approval. The v0.2.0 interface and branding remain approved. Provider/production validation remains pending.

## Features

- Single and bulk searches, including lists pasted from Excel.
- Contains, Exact, Starts with, Ends with, Product code, Wildcard and Regex matching.
- Multiple file extensions, custom formats and search options.
- Grouped and list views with shared selection and local result filters.
- Progress, cancellation, partial results and search diagnostics.
- Local-first and offline-first, with no telemetry or mandatory external services.

The search engine reads names and metadata only. Separate Phase 03 services copy selected files/folders to a confirmed destination; originals are never moved, renamed or deleted.

## Run locally

Phase 03 preview changes are currently local and unpublished; use the existing worktree for this review. Cloning GitHub retrieves the last published baseline until a later authorized publication.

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

Cloud and virtualized folders, including Google Drive Desktop and OneDrive, require provider-specific validation. Directory reparse points are not traversed. Controlled performance follow-up, broader DPI/accessibility and end-to-end shell validation remain pending. Phase 03 is approved; environmental validation remains pending. Phase 04 has separate authorization.

## Copy operations

Select results, then use **Copy files** / Ctrl+C for Explorer-compatible file references, or **Copy to folder** to configure and preview a transfer. Text fields keep their normal Ctrl+C behavior; **Copy path** remains available. A new destination is created only when execution is confirmed.

Organization: Single folder, Group by search term, Group by extension (files only), or Preserve original structure. Conflicts: Skip (default), Keep both, Ask, or explicitly confirmed Replace. Cancel retains already completed copies/replacements; there is no rollback. Originals are never moved/deleted.

See [transfer behavior and limits](docs/TRANSFERS.md) and [Phase 03 validation](docs/PHASE03_VALIDATION.md). Cloud search compatibility does not establish copy compatibility.

## License

[MIT](LICENSE). Dependency licenses are listed in [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md).
