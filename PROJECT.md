# FileForge

Current release: **v1.0.0 stable**. On 2026-12-09 the user approved the current application, removed Phase 05 as unnecessary, accepted Phase 06 and explicitly authorized GitHub publication. This release consolidates the approved preview.3 behavior; no new search/copy feature is added. Phase 00–04 implementations are retained. Unexecuted provider, Explorer lifecycle, performance and platform checks remain known limitations in ROADMAP.md and docs/RELEASE_1.0.0.md.

FileForge is a Windows desktop application for locating, checking, organizing and transferring large batches of files, with classic Explorer integration. It replaces one-off PowerShell search scripts without depending on Windows Search indexing.

## Principles

Local-first, offline-first, open-source-first. No integrated AI, telemetry, mandatory external services, subscriptions or administrative requirement in normal use. Development package restoration requires a connection once; the engine has no networking or external runtime packages.

## Current scope

Independent C#/.NET 10 search library: single and bulk name searches; files/directories/both; seven matching modes; extension, recursion, case, accent and hidden filters; input diagnostics; unique results, per-term outcomes, error reports, progress, cancellation and incremental results. Search is metadata-only and read-only.

WPF/XAML Desktop adds an English dark interface with CommunityToolkit.Mvvm, native folder selection, independent Single/Bulk inputs, categorized/custom multi-extension selection, asynchronous execution, grouped/list virtualized views, shared selection, local result filters, diagnostics and explicit Windows shell actions. The approved matching/traversal behavior is retained.

Phase 03 adds independent transfer planning/execution, four destination organizations, four conflict policies, a virtualized preview/report window, streamed sequential copying, progress/cancellation and same-directory exclusive temporary files. No source move/delete is implemented. See docs/TRANSFERS.md and docs/PHASE03_VALIDATION.md.

Phase 04 adds strict source-folder launch, two optional classic Explorer verbs, Windows x64 self-contained publishing and a per-user NSIS setup/uninstaller with ownership-aware updates. See docs/INSTALLATION.md and docs/PHASE04_VALIDATION.md.

Bulk input accepts newline/tab text, Excel column pastes and string collections. Every selected subtree is traversed once per operation. Search has no persistent cache/index.

## Deferred scope

Modern Windows 11/MSIX/COM integration, machine-wide Registry changes, automatic updates, move/rename/delete of originals, persistence/history/presets/favorites, CSV export, multiple source roots, databases, content search, persistent indexing and a full theme customization system remain excluded. Clipboard supports explicit textual path/diagnostic copies and Windows file-drop references for Copy files; later Explorer operations are outside FileForge transfer reports. System.Text.Json is used by measurement tooling, not persistence. No future-only dependencies are installed.

## Acceptance

The documentation, independent projects, all matching modes, single-pass traversal, differentiated reports, streaming/progress/cancellation, passing executable tests, reproducible benchmarks and documented limitations are required. See ROADMAP.md for evidence and actual completion status.

The authorized Phase 04 beta correction adds negative filters, explicit code-prefix extraction, provider-aware metadata classification, safe visible-selection defaults, optional bounded thumbnails, compact Quick Copy and diagnosed transfer optimizations. See docs/PHASE04_BETA_VALIDATION.md. Practical completeness, Google Drive hydration/copy, installed background menu and production performance remain separately validated prerequisites; no Phase 05 is authorized.
