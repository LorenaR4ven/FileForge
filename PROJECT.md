# FileForge

Current implementation: **v0.2.0**, Phase 02 (desktop interface and branding), complete with the user's visual approval. Outstanding technical/environmental validation is tracked in ROADMAP.md; completion does not certify production readiness. Phase 00/01 baseline remains available at local tag v0.1.0, commit f2ad8a0.

FileForge will be a Windows desktop application for locating, checking, organizing and transferring large batches of files, with future Explorer integration. It replaces one-off PowerShell search scripts without depending on Windows Search indexing.

## Principles

Local-first, offline-first, open-source-first. No integrated AI, telemetry, mandatory external services, subscriptions or administrative requirement in normal use. Development package restoration requires a connection once; the engine has no networking or external runtime packages.

## Current scope

Independent C#/.NET 10 search library: single and bulk name searches; files/directories/both; seven matching modes; extension, recursion, case, accent and hidden filters; input diagnostics; unique results, per-term outcomes, error reports, progress, cancellation and incremental results. Search is metadata-only and read-only.

WPF/XAML Desktop adds an English dark interface with CommunityToolkit.Mvvm, native folder selection, independent Single/Bulk inputs, categorized/custom multi-extension selection, asynchronous execution, grouped/list virtualized views, shared selection, local result filters, diagnostics and explicit Windows shell actions. The engine's matching/traversal implementation is unchanged.

Bulk input accepts newline/tab text, Excel column pastes and string collections. Every selected subtree is traversed once per operation. Search has no persistent cache/index.

## Deferred scope

Explorer context-menu integration, Registry changes, NSIS, file transfer/rename/delete, real file clipboard operations, persistence/history/presets/favorites, CSV export, multiple source roots, databases, content search, persistent indexing and a full theme customization system remain excluded. Clipboard support is limited to explicit textual path/diagnostic copies. System.Text.Json is used by measurement tooling, not persistence. No future-only dependencies are installed.

## Acceptance

The documentation, independent projects, all matching modes, single-pass traversal, differentiated reports, streaming/progress/cancellation, passing executable tests, reproducible benchmarks and documented limitations are required. See ROADMAP.md for evidence and actual completion status.
