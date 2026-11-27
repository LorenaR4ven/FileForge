# Changelog

## 0.1.0 — 2026-11-27

- Created .NET 10 Core, Infrastructure, xUnit unit/integration and benchmark projects.
- Added single and bulk search without Windows Search indexing; one traversal per operation.
- Added Contains, Exact, StartsWith, EndsWith, ProductCode, Wildcard and bounded Regex matching.
- Added string-preserving input diagnostics, extension/type/hidden/recursion/case/accent filters, unique results and per-term reports.
- Added worker-thread execution, cancellation, throttled progress, incremental results and recoverable-error diagnostics.
- Added synthetic fixtures, reproducible benchmark scenarios and project/development/architecture documentation.
- Validated Release builds with no warnings/errors; 77 tests passed and one symbolic-link test explicitly skipped due to Windows privilege restrictions. A real junction cycle test passed.
- Measured ProductCode scans over 1,000, 10,000 and 100,000 synthetic files; all expected associations verified without errors.
- Deferred desktop UI, file operations, installer, persistence and Explorer integration according to scope.
- Completed administrative source review, strengthened ignore rules, corrected benchmark provenance wording and consolidated pending environmental validation/known limits in the roadmap. Google Drive Desktop and virtualized directory compatibility require validation before production use in those environments.
- Established the initial local Git baseline and v0.1.0 tag without remote publication; no search-engine behavior changed during administrative closure.
