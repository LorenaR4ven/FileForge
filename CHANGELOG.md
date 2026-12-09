# Changelog

## 1.0.0 — stable release (2026-12-09)

- User accepted the existing application as stable, removed Phase 05 productivity extras and considered Phase 06 complete.
- Consolidates the approved desktop/branding, file-copy engine, Explorer/setup support, beta corrections and fixed-role extension filters from preview.3. No new search/copy behavior.
- Versions About/packages as 1.0.0; preserves numeric Windows installer metadata and upgrade from preview.3.
- Publishes source and self-contained Windows x64 installer/portable packages on GitHub. Known unexecuted environmental checks remain documented; acceptance is not a claim of universal provider or production validation.

The dated entries below document development history and their original authorization/validation scope.

## 0.4.0 preview — Explorer integration and distribution — 2026-11-30

- Added strict --source startup with existing location/input focus, nonblocking validation and no automatic search; preserved main UI, search/transfer semantics and official branding.
- Added optional classic selected-folder/background Shell verbs with quoted arguments and current-user Registry ownership checks; no HKLM, COM shell extension, file associations or Explorer restart.
- Added self-contained Windows x64 portable publishing and a per-user NSIS installer/uninstaller with official identity, option persistence, shortcuts and installed-app metadata. No publisher/certificate information is invented.
- Added ownership/hash-based deployment, version/location detection, rollback attempts, modified-resource preservation and nonrecursive cleanup of owned empty directories; no forced app closure or automatic internet updater.
- Release build: eight projects, zero warnings/errors. Complete suite: 245 passed, zero failed, one unchanged symlink skip; all 203 earlier cases retained. Portable/hash/asInvoker/unsigned checks passed; exact evidence and corrected intermediate failures are in docs/PHASE04_VALIDATION.md.
- The installer has not been installed/uninstalled in the real user profile; actual Explorer/menu/shortcut/upgrade/uninstall acceptance remains pending. No definitive v0.4.0 tag, remote push or Phase 05 work.

## 0.3.0 — Phase 03 approved — 2026-11-30

- Recorded the user's explicit practical/visual approval and local v0.3.0 closure. Pending environmental validations remain open; no remote push is included.

- Added interface-independent transfer planning/execution in existing Core/Infrastructure projects; existing search source/behavior and approved branding remain unchanged.
- Added real Windows file clipboard references, result-scoped Ctrl+C and on-demand Copy to folder, preserving Copy path and text editing.
- Added four organizations/conflict policies, canonical path deduplication, overlap/multi-term disclosure, safe-path/reparse/identity checks, virtualized preview, stale-plan invalidation and explicit replacement/Ask decisions.
- Added sequential streamed copies with destination-owned temporaries, revalidation, flush/last-write-time preservation, non-overwriting publication or confirmed File.Replace, concurrency rejection, progress/cancellation and filterable reports. Sources are never moved/deleted; completed destinations have no rollback.
- Added synthetic hash/integrity/cancellation/failure/scale tests and expanded native WPF smoke. The final 2026-11-30 Release build passed with seven projects and zero warnings/errors; the complete suite passed 203 cases with zero failures and one existing symlink skip (all 141 baseline cases retained plus 62 added). Canonical-alias hardening is covered by a passing regression. An earlier progress-binding smoke failure was corrected; exact evidence and final results are in docs/PHASE03_VALIDATION.md.
- Verified real FileForge Ctrl+C → Explorer Ctrl+V and the transfer-window preview/copy/report using synthetic files and matching hashes. Provider/production and final practical/visual acceptance remain pending.
- No new dependency, original-file move/delete, persistent history, CSV export, definitive v0.3.0 tag, remote publication or Phase 04 work.

## 0.2.0 — Phase 02 complete — 2026-11-27

### Administrative closure

- Recorded the user's approval of the desktop interface and supplied branding; closed Phase 02 with commit `feat: complete desktop interface and branding` and local tag `v0.2.0`.
- Confirmed the active repository is in Documents/Projetos Lorena/FileForge, outside OneDrive. This closure does not publish remotely or start Phase 03.
- Preserved outstanding provider, accessibility, end-to-end interaction and performance validation in ROADMAP.md. Existing post-branding evidence: Release build, 7 projects, 0 warnings/errors; 141 tests passed, 0 failed, 1 symlink-privilege skip. No rebuild or test rerun was performed for this documentation-only closure.

### Supplied branding

- Replaced the original placeholder brand mark with the supplied SVG in the header and About, preserving its paths, colors and proportions.
- Centralized original/derived identity resources in Desktop/Assets/Branding and generated a ten-resolution transparent ICO for executable, window and taskbar icons. Only derived framing corrects off-page source artwork; the original SVG remains byte-identical.
- Preserved all other UI styling and functionality; added no dependency.

### Source publication

- Added a concise public README and a portable development guide; publication of the current preview source is separately authorized by the user. The subsequent administrative closure records visual approval and the local v0.2.0 tag separately.

### UX refinement

- Simplified header/location/status, moved version information into About, added session-preserving sidebar collapse and Bulk editor resizing, and made advanced options contextual.
- Added reusable 36-DIP disclosure headers with independent checkboxes, right-side vector chevrons and category selection counts; compact extension chips/clearing remain available.
- Replaced textual result actions with a vector toolbar/selection menu and compact, collapsible advanced filters with active-state indication.
- Added grouped whole-row Ctrl/Shift selection on the existing shared path identities, relative locations and cached format-specific application vectors without document/provider IO.
- Added dark scrollbar, input, menu and focus styling. Core/Infrastructure behavior and dependencies are unchanged.
- Release build and complete test suite passed: 141 approved, 0 failed, 1 symlink test skipped. Native WPF smoke covered interaction/virtualization at 100/1k/10k and actual 125% DPI. Timings were higher than the earlier baseline; no equivalence/improvement is claimed.
- Follow-up Computer Use was stopped by physical Escape again; the complete refined-state interactive matrix was not executed during that inspection. The user subsequently approved the interface and branding. Initial real Google Drive Desktop use is recorded as user-reported practical evidence only. No commit, tag or remote publication occurred during that refinement validation; source publication and administrative closure are recorded separately. Phase 03 remains not started.

- Added the English WPF/XAML desktop with CommunityToolkit.Mvvm, graphite/steel/copper resource dictionaries, native chrome, resizable sidebar and PerMonitorV2 manifest.
- Integrated the existing search API without changing Core/Infrastructure search behavior. Added separate Single/Bulk inputs, all match modes, source selection/worker validation and advanced options.
- Added categorized/custom multi-extension selection with partial categories, removable chips and folder-only disabled-state preservation.
- Added shared path-based selection, virtualized Grouped/List projections, local filters, explicit filtered/global selection, report totals, unresolved terms and modified-configuration indicators.
- Added bounded incremental dispatcher batches, progress, cancellation acknowledgement, partial-result reconciliation and readable/copyable diagnostics.
- Added explicit Open/Reveal/Copy path/Properties actions in Desktop services; no transfer/rename/delete, real file clipboard operations or future-phase features.
- Added ViewModel, synthetic real-engine and native STA WPF/container tests. Automated smoke ran at 100/1k/10k results; final interactive follow-up was stopped by the user's physical Escape key. Exact validation provenance and limits are in docs/DESKTOP_VALIDATION.md.
- Added a local launch script. At the initial desktop-validation stage, no tag, implementation commit or remote publication was created. Subsequent approval/closure is recorded above; production provider validation remains pending.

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

## 0.4.0-preview.2 — beta corrections (2026-11-30)

- Shared negative extension/name/parentheses/text/wildcard/Regex filters before search and in existing result projections. Exclusion wins; folders ignore extension/parentheses filters; invalid filters disable copy.
- Search exclusions retain identifiable paths/reasons/terms and distinguish Filtered out from Not found/Unresolved. Original visual-filter reports and selection identities are retained; hidden selection requires explicit copy opt-in.
- Optional product-description prefix extraction preserves zeros and tolerates code-letter spacing without changing strict ProductCode.
- Metadata-only provider classification permits known non-surrogate cloud tags and explicit on-demand reads; unsafe/unknown redirects remain blocked. No real file hydration/copy was performed during investigation.
- Global progress throttling, pooled transfer buffer, fewer redundant ancestry checks, stage timing and compact Quick Copy using the existing planner/executor; durable flush, exclusive temporary publication, source revalidation, cancellation and conflicts retained.
- Visible-row asynchronous thumbnails, two decoders, 512-entry reduced-image LRU, recycled-row cancellation and cloud/unknown-volume Shell-cache-only fallback. No proprietary decoder/package added.
- Separate success styling; contextual include/exclude editors; background verb has no selection model. Upgrade now removes the recognized obsolete background value rather than silently merging it forever.
- New preview label and numeric update version 0.4.0.2; no definitive tag, installation, push or Phase 05.

## 0.4.0-preview.3 — extension filter clarity (2026-12-01)

- Replaced checkbox-driven include/exclude editing with two fixed, named sections, persistent visible chips and one expanded category editor.
- Added overlap warning, effective-format summary and explicit removal of conflicting exclusions while preserving unrelated ignored formats.
- Applied the same presentation before search and to existing results; removed the redundant legacy result checklist. Matching/exclusion precedence and selection/report semantics are unchanged.
- Added five focused regressions and native interaction/render checks for the reported PNG/JPG conflict. No new dependencies, installed-profile changes, tag, commit, remote publication or Phase 05.

## User acceptance — 2026-12-09

- User confirmed testing and approving the latest preview.3 extension-filter interface. Approval recorded in PROJECT.md, ROADMAP.md and docs/EXTENSION_FILTER_UX.md.
- Documentation only; no application/package/version change, repeated technical validation, definitive tag, commit, publication or Phase 05. General environmental validation remains pending.
