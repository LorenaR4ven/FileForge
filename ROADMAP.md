# Roadmap

| Phase | Version | Scope | Status |
|---|---|---|---|
| 00 | foundation | Environment, solution, development rules and documentation | Complete |
| 01 | v0.1.0 | Independent, read-only search engine | Complete; disclosed platform validation remains |
| 02 | v0.2.0 | WPF desktop interface and MVVM | Implemented for review; final visual/environment validation pending |
| 03 | v0.3.0 | File operations | Not started |
| 04 | v0.4.0 | Explorer integration | Not started |
| 05 | v0.5.0 | Productivity | Not started |
| 06 | v1.0.0 | Stable release, packaging and release validation | Not started |

Phase 00 requires environment inspection, a buildable solution and consistent foundational documents. Phase 01 requires single/bulk search, one traversal per operation, all matching modes documented, separated reports, progress/cancellation/incremental results, passing available tests, benchmark tooling and explicit limitations. The final measured evidence is kept in docs/VALIDATION.md and docs/BENCHMARKS.md.

## Phase 01 completion evidence — 2026-11-27

- [x] All seven foundational documents plus development rules reflect the implementation.
- [x] Core and Infrastructure are independent of the future UI; only real current-phase projects exist.
- [x] Single and bulk search support all seven documented modes and requested filters.
- [x] A 100-term traversal test proves one enumeration per directory per operation.
- [x] Input diagnostics, per-term outcomes, unique files/directories, errors, duration and final status are distinct.
- [x] Cancellation, throttled progress and progressive result callbacks are implemented and tested.
- [x] Release build: 0 warnings / 0 errors. Available tests: 77 passed / 0 failed; one unavailable symlink scenario explicitly skipped.
- [x] Reproducible 1k/10k/100k scenarios executed with verified associations; million-file future stress tooling prepared.
- [x] Remaining platform scenarios and operational limits documented in docs/VALIDATION.md; symlink skip is not counted as a passing test.

No mandatory implementation criterion remains open. Completion does not claim validation of unavailable filesystem providers or an installer/desktop release. Administrative closure establishes the local baseline with the initial commit `feat: establish FileForge foundation and core search engine` and local tag `v0.1.0`; no package or remote publication is included.

## Pending environmental validation

Implementation completion is separate from validation of each filesystem environment. Every item below remains pending unless an explicit passing result is recorded in docs/VALIDATION.md.

The user reports initial practical approval of search, Bulk grouping and selection, including a real search on a Google Drive Desktop unit. This establishes a successful initial use case only; streaming/mirroring variants, placeholders, offline behavior and complete provider compatibility remain unverified. Synthetic automation did not reuse that real dataset.

- **Production prerequisite: validate Google Drive Desktop compatibility and virtualized directories before production use in those environments.** Test the provider's streaming and locally mirrored configurations where available, offline/online behavior, online-only placeholders, locally available files, enumeration completeness, metadata access, reparse attributes and recovery after provider unavailability. Compatibility and absence of hydration/content download must not be assumed from ordinary NTFS tests. Use synthetic datasets only; do not change the engine's current reparse policy as part of this administrative closure.
- Validate OneDrive Files On-Demand, other cloud placeholders and provider-specific reparse behavior under the same production prerequisite for their intended environments. Directory reparse subtrees are currently excluded, so searches may omit synchronized or virtualized content. Source roots marked as reparse points are rejected. File reparse results have null size/mtime and their targets are not opened.
- Validate real directory and file symlinks, dangling links and other mount-point configurations with an account permitted to create them. The existing directory-symlink test was skipped due to Windows privilege restrictions; the real junction-cycle test passed. No privilege or system-policy change is part of the completed phases.
- Validate real ACL-denied subtrees, disconnecting SMB/network shares and removable drives. Recoverable failure paths have fault-injection coverage only; this does not establish end-to-end behavior of those providers.
- Validate extended/long UNC paths, case-sensitive NTFS directories and unusual filesystem providers. Existing integration fixtures used standard Windows temporary paths.
- Execute the prepared future stress scenario (1,000,000 files / 5,000 terms) before claiming support at that scale. Current 1k/10k/100k measurements are single runs with warm filesystem caches; cold-cache behavior, repeated-run distributions, provider/network throughput and UI latency remain unmeasured.
- Phase 02 added dispatcher-delivery, ViewModel lifecycle/selection and real-engine presentation tests, plus an STA native window/container smoke test at 100/1k/10k rows. Final interactive follow-up was stopped with the physical Escape key. User visual approval, real multi-monitor/DPI behavior, assistive-technology review and end-to-end shell interactions remain pending; no complete visual-validation claim is made. See docs/DESKTOP_VALIDATION.md for run provenance.

## Known limits and technical risks carried forward

- Results and enumeration metadata are best-effort, not an atomic filesystem snapshot; removed or changed entries may remain represented by cached metadata.
- Cancellation cannot interrupt a blocked native filesystem call. A running regex comparison can continue until its timeout; a timeout disables that term for the rest of the operation and yields partial outcomes.
- Result callbacks run synchronously on the worker thread and can block or throw. Progress observers may queue updates after search completion; future UI code must marshal and bound its updates appropriately.
- All results, matched-term associations, errors and pending directory paths remain in memory. Matching is O(eligible entries × unique terms); larger-scale throughput and memory limits require measurement before optimization.
- Uniqueness is based on lexical absolute paths, case-insensitive on Windows, rather than physical file identifiers. Different hardlink paths remain distinct; case-sensitive Windows directories require explicit validation.
- Reparse replacement races are outside the guarantees of this path-based enumerator; it is not a security sandbox against adversarial changes to the tree.
- NotFound refers only to the selected, traversable scope. Hidden subtrees, disabled recursion, extension filters and excluded reparse subtrees narrow that scope. After errors or cancellation, zero-match terms are Unresolved and positive counts are lower bounds.
- Future million-file evaluation, broader provider tests and WPF integration are pending validation, not evidence of a passed production-readiness assessment. Phase 00/01 administrative closure does not remove these requirements or authorize Phase 02.

## Phase 02 implementation evidence — 2026-11-27

- [x] WPF project builds and starts on Windows; approved dark palette, native chrome, resizing, GridSplitter and independent scrolling are implemented.
- [x] Core/Infrastructure search source remains unchanged; Desktop integrates their existing API and validation/matching semantics.
- [x] Single/Bulk inputs, all seven modes, native folder picker, target/advanced options, arbitrary multi-extension categories/custom formats/chips are available.
- [x] Grouped/List share path-based selection, post-search filters and missing/unresolved outcomes without rescanning. Totals remain tied to the executed report; edits mark the configuration dirty.
- [x] Worker execution, bounded dispatcher batches, progress, cancellation acknowledgement, partial results and diagnostics are implemented. Explicit Windows shell/text-copy actions are isolated from the engine.
- [x] Original tests remain approved; new presentation and synthetic engine-integration tests passed. A full-suite run included the STA WPF smoke. After the user's Computer Use interruption, final logic/integration tests ran without reopening the smoke window. Exact counts and build provenance are in docs/DESKTOP_VALIDATION.md.
- [x] Automated grouped/list container virtualization and scrolling were verified at 100, 1,000 and 10,000 synthetic results. Measurements are initial observations, not general responsiveness guarantees.
- [ ] User approval of the final visual interface. Follow-up Computer Use inspection was interrupted, and it was not resumed through another automation method.
- [ ] Complete intended DPI, keyboard/screen-reader and shell-action environmental validation. Google Drive Desktop/virtualized-provider production prerequisites above remain mandatory.

Phase 02 is implemented and awaits review; it is not visually approved or tagged. The current development source is prepared for GitHub under the user's separate commit/push authorization. This does not imply final visual approval, a v0.2.0 release tag or an installer. Phase 03 has not started and must not start automatically. Later phases require independently tested file-operation safety, Explorer integration, productivity workflows and stable installation/update behavior respectively; details must be agreed when those phases begin.

## Phase 02 UX refinement — current review status

- [x] Compact header/About/location, sidebar collapse/width preservation, Bulk height adjustment, contextual advanced options and Search/Cancel replacement region implemented.
- [x] Shared full-row expansion pattern with separate checkbox, category counts, compact extensions, icon toolbar/selection menu and collapsible active-state filters implemented without new dependencies.
- [x] Grouped row/Ctrl/Shift and checkbox selection share the existing path identity; relative locations and cached category/format vectors preserve absolute action targets and avoid render-time filesystem/provider queries.
- [x] Release build: 7 projects, 0 warnings/errors. Full suite including WPF smoke: 141 passed, 0 failed, 1 unchanged symlink skip. The previous final-build smoke exclusion has been superseded by this complete refinement run.
- [x] Native smoke verified independent expansion/selection, tri-state counters, sidebar width/input preservation, editor resizing, filter/view selection preservation and bounded realized containers at 100/1k/10k results. Actual DPI scale: 1.25.
- [ ] Interactive visual inspection of all ten requested refined states, row/checkbox/keyboard gestures and final user approval. Computer Use was stopped again by physical Escape before the refined-state inspection and was not resumed.
- [ ] Assess the higher measured load/switch times with repeatable same-DPI/layout comparisons. Current observations are documented, not hidden; no claim of performance equivalence or improvement is made.
- [ ] Wider DPI/monitor, accessibility, real shell interaction and virtualized/cloud-provider production matrix remain pending.

See docs/UX_REFINEMENT_VALIDATION.md and its raw JSON. The user subsequently authorized a preview-source commit and push. The v0.2.0 release tag still requires visual approval; Phase 03 remains not started.
