# FileForge

Windows desktop app for finding and copying files in bulk, without relying on Windows Search indexing.

**Stable release: v1.0.0**, approved on 2026-12-09. Phase 05 productivity extras were removed from scope; Phase 06 was accepted by the user.

## Download

- [Windows x64 installer](https://github.com/LorenaR4ven/FileForge/releases/download/v1.0.0/FileForge-1.0.0-win-x64-setup.exe)
- [Portable ZIP](https://github.com/LorenaR4ven/FileForge/releases/download/v1.0.0/FileForge-1.0.0-win-x64-portable.zip)
- [Release notes and checksums](https://github.com/LorenaR4ven/FileForge/releases/tag/v1.0.0)

Both packages include the .NET runtime. Close FileForge before updating; the installer detects the existing per-user location and retains its options. Manual uninstall is not required for a normal owned installation. The installer is unsigned. Portable use does not register Explorer menus or shortcuts.

## Features

- Single/bulk name searches, including Excel lists and preserved leading zeros.
- Contains, Exact, Starts with, Ends with, Product code, Wildcard and bounded Regex matching.
- Fixed **Search these formats** / **Ignore these formats** sections with visible chips, overlap warning and explicit conflict resolution.
- Negative name/parenthesis/pattern filters before search and on existing results; visual filters do not rescan.
- Grouped/list views, shared selection, optional asynchronous thumbnails, progress and cancellation.
- Windows Copy files / Ctrl+C, Quick Copy and Copy & Organize, destination preview/report and Skip / Keep both / Ask / confirmed Replace policies.
- Optional classic Explorer menu for a folder or its background (Windows 11: Show more options).

Search reads names and metadata only. Transfers copy to the confirmed destination; originals are never moved, renamed or deleted. With active result filters, copying defaults to visible selected items. No telemetry, integrated AI, subscription, background service or persistent index.

## Known limitations

Google Drive Desktop, OneDrive and virtualized/cloud folders require environment-specific verification; simulated provider tests do not certify real compatibility. Uncached cloud thumbnails fall back to icons. Small-file copying remains slower than basic unflushed copy controls. Blocked native calls can delay cancellation; completed copies remain after cancellation. Wider Explorer lifecycle, ACL/quota/UNC/long-path, accessibility/DPI, power-loss and unsigned-distribution policy checks remain documented rather than reported as passed.

See [release validation](docs/RELEASE_1.0.0.md), [transfer behavior](docs/TRANSFERS.md), [installation](docs/INSTALLATION.md) and the [roadmap](ROADMAP.md).

## Build from source

Requires Windows and the .NET 10 SDK. No administrator privileges are required.

```powershell
git clone https://github.com/LorenaR4ven/FileForge.git
cd FileForge
dotnet restore FileForge.sln --locked-mode
dotnet build FileForge.sln -c Release --no-restore
dotnet test FileForge.sln -c Release --no-build --no-restore
.\scripts\Start-FileForge.ps1
```

Tests use synthetic fixtures; the Desktop suite opens a temporary WPF window. The search engine and transfer contracts are in Core, filesystem/deployment implementations in Infrastructure, and the WPF UI in Desktop. Reproducible packaging scripts are in scripts/; generated binaries/caches stay out of Git and release downloads carry the built packages.

## License

[MIT](LICENSE). Dependency and bundled-runtime notices are documented in [docs/DEPENDENCIES.md](docs/DEPENDENCIES.md) and included with the packages.
