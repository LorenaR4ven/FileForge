# FileForge

Target delivery: **v0.1.0**, Phase 00 (foundation) and Phase 01 (core engine).

FileForge will be a Windows desktop application for locating, checking, organizing and transferring large batches of files, with future Explorer integration. It replaces one-off PowerShell search scripts without depending on Windows Search indexing.

## Principles

Local-first, offline-first, open-source-first. No integrated AI, telemetry, mandatory external services, subscriptions or administrative requirement in normal use. Development package restoration requires a connection once; the engine has no networking or external runtime packages.

## Current scope

Independent C#/.NET 10 search library: single and bulk name searches; files/directories/both; seven matching modes; extension, recursion, case, accent and hidden filters; input diagnostics; unique results, per-term outcomes, error reports, progress, cancellation and incremental results. Search is metadata-only and read-only.

Bulk input accepts newline/tab text, Excel column pastes and string collections. Every selected subtree is traversed once per operation. Search has no persistent cache/index.

## Deferred scope

WPF/XAML, CommunityToolkit.Mvvm, Explorer integration, Registry changes, NSIS, file operations, clipboard integration, persistence/history/presets, databases, content search and persistent indexing are excluded from this delivery. System.Text.Json is used only by the benchmark harness for measurements. No future-only dependencies are installed.

## Acceptance

The documentation, independent projects, all matching modes, single-pass traversal, differentiated reports, streaming/progress/cancellation, passing executable tests, reproducible benchmarks and documented limitations are required. See ROADMAP.md for evidence and actual completion status.
