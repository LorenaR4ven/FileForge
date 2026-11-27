# Changelog

## 0.2.0 — implementation awaiting visual approval — 2026-11-27

### Source publication

- Added a concise public README and a portable development guide; publication of the current preview source is separately authorized by the user. Visual approval and the v0.2.0 tag remain pending.

### UX refinement

- Simplified header/location/status, moved version information into About, added session-preserving sidebar collapse and Bulk editor resizing, and made advanced options contextual.
- Added reusable 36-DIP disclosure headers with independent checkboxes, right-side vector chevrons and category selection counts; compact extension chips/clearing remain available.
- Replaced textual result actions with a vector toolbar/selection menu and compact, collapsible advanced filters with active-state indication.
- Added grouped whole-row Ctrl/Shift selection on the existing shared path identities, relative locations and cached format-specific application vectors without document/provider IO.
- Added dark scrollbar, input, menu and focus styling. Core/Infrastructure behavior and dependencies are unchanged.
- Release build and complete test suite passed: 141 approved, 0 failed, 1 symlink test skipped. Native WPF smoke covered interaction/virtualization at 100/1k/10k and actual 125% DPI. Timings were higher than the earlier baseline; no equivalence/improvement is claimed.
- Follow-up Computer Use was stopped by physical Escape again; refined-state interactive inspection and final user approval remain pending. Initial real Google Drive Desktop use is recorded as user-reported practical evidence only. No commit, v0.2.0 tag, remote publication or Phase 03 work.

- Added the English WPF/XAML desktop with CommunityToolkit.Mvvm, graphite/steel/copper resource dictionaries, native chrome, resizable sidebar and PerMonitorV2 manifest.
- Integrated the existing search API without changing Core/Infrastructure search behavior. Added separate Single/Bulk inputs, all match modes, source selection/worker validation and advanced options.
- Added categorized/custom multi-extension selection with partial categories, removable chips and folder-only disabled-state preservation.
- Added shared path-based selection, virtualized Grouped/List projections, local filters, explicit filtered/global selection, report totals, unresolved terms and modified-configuration indicators.
- Added bounded incremental dispatcher batches, progress, cancellation acknowledgement, partial-result reconciliation and readable/copyable diagnostics.
- Added explicit Open/Reveal/Copy path/Properties actions in Desktop services; no transfer/rename/delete, real file clipboard operations or future-phase features.
- Added ViewModel, synthetic real-engine and native STA WPF/container tests. Automated smoke ran at 100/1k/10k results; final interactive follow-up was stopped by the user's physical Escape key. Exact validation provenance and limits are in docs/DESKTOP_VALIDATION.md.
- Added a local launch script. No v0.2.0 tag, implementation commit or remote publication; visual approval and production provider validation remain pending.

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
