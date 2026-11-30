# Roadmap

| Phase | Version | Scope | Status |
|---|---|---|---|
| 00 | foundation | Environment, solution, development rules and documentation | Complete |
| 01 | v0.1.0 | Independent, read-only search engine | Complete; disclosed platform validation remains |
| 02 | v0.2.0 | WPF desktop interface and MVVM | Complete; interface/branding approved; technical/environmental validation tracked below |
| 03 | v0.3.0 | Copy operations | Complete; user practical/visual approval received; provider validation pending |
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
- Phase 02 added dispatcher-delivery, ViewModel lifecycle/selection and real-engine presentation tests, plus an STA native window/container smoke test at 100/1k/10k rows. Final interactive follow-up was stopped with the physical Escape key. The user subsequently approved the interface and branding. Real multi-monitor/DPI behavior, assistive-technology review and end-to-end shell interactions remain pending; no complete technical-validation claim is made. See docs/DESKTOP_VALIDATION.md for run provenance.

## Known limits and technical risks carried forward

- Results and enumeration metadata are best-effort, not an atomic filesystem snapshot; removed or changed entries may remain represented by cached metadata.
- Cancellation cannot interrupt a blocked native filesystem call. A running regex comparison can continue until its timeout; a timeout disables that term for the rest of the operation and yields partial outcomes.
- Result callbacks run synchronously on the worker thread and can block or throw. Progress observers may queue updates after search completion; future UI code must marshal and bound its updates appropriately.
- All results, matched-term associations, errors and pending directory paths remain in memory. Matching is O(eligible entries × unique terms); larger-scale throughput and memory limits require measurement before optimization.
- Uniqueness is based on lexical absolute paths, case-insensitive on Windows, rather than physical file identifiers. Different hardlink paths remain distinct; case-sensitive Windows directories require explicit validation.
- Reparse replacement races are outside the guarantees of this path-based enumerator; it is not a security sandbox against adversarial changes to the tree.
- NotFound refers only to the selected, traversable scope. Hidden subtrees, disabled recursion, extension filters and excluded reparse subtrees narrow that scope. After errors or cancellation, zero-match terms are Unresolved and positive counts are lower bounds.
- Future million-file evaluation and broader provider tests remain pending. Phase 02 has implemented WPF integration with passing automated tests; full native workflow, DPI and accessibility validation remains incomplete. Phase closure is not evidence of a passed production-readiness assessment.

## Phase 02 implementation evidence — 2026-11-27

- [x] WPF project builds and starts on Windows; approved dark palette, native chrome, resizing, GridSplitter and independent scrolling are implemented.
- [x] Core/Infrastructure search source remains unchanged; Desktop integrates their existing API and validation/matching semantics.
- [x] Single/Bulk inputs, all seven modes, native folder picker, target/advanced options, arbitrary multi-extension categories/custom formats/chips are available.
- [x] Grouped/List share path-based selection, post-search filters and missing/unresolved outcomes without rescanning. Totals remain tied to the executed report; edits mark the configuration dirty.
- [x] Worker execution, bounded dispatcher batches, progress, cancellation acknowledgement, partial results and diagnostics are implemented. Explicit Windows shell/text-copy actions are isolated from the engine.
- [x] Original tests remain approved; new presentation and synthetic engine-integration tests passed. A full-suite run included the STA WPF smoke. After the user's Computer Use interruption, final logic/integration tests ran without reopening the smoke window. Exact counts and build provenance are in docs/DESKTOP_VALIDATION.md.
- [x] Automated grouped/list container virtualization and scrolling were verified at 100, 1,000 and 10,000 synthetic results. Measurements are initial observations, not general responsiveness guarantees.
- [x] User approval of the final interface and supplied branding received on 2026-11-27. Earlier interrupted automated inspection remains a historical limitation, not a pending approval.
- [ ] Complete intended DPI, keyboard/screen-reader and shell-action environmental validation. Google Drive Desktop/virtualized-provider production prerequisites above remain mandatory.

Phase 02 is complete with the user's approval of the interface and branding. Administrative closure uses commit `feat: complete desktop interface and branding` and local annotated tag `v0.2.0`; this closure includes no remote push or installer. The active Git worktree is Documents/Projetos Lorena/FileForge, outside OneDrive; the old OneDrive path is not the active repository. Technical/environmental acceptance remains limited by the explicit pending items above and below. At the Phase 02 closure, Phase 03 had not started. The user subsequently authorized Phase 03 copy operations; its current review status is recorded below. Phase 04 must not start automatically. Later phases require independently tested file-operation safety, Explorer integration, productivity workflows and stable installation/update behavior respectively; details must be agreed when those phases begin.

## Phase 02 UX refinement — closure and technical follow-up

- [x] Compact header/About/location, sidebar collapse/width preservation, Bulk height adjustment, contextual advanced options and Search/Cancel replacement region implemented.
- [x] Shared full-row expansion pattern with separate checkbox, category counts, compact extensions, icon toolbar/selection menu and collapsible active-state filters implemented without new dependencies.
- [x] Grouped row/Ctrl/Shift and checkbox selection share the existing path identity; relative locations and cached category/format vectors preserve absolute action targets and avoid render-time filesystem/provider queries.
- [x] Release build: 7 projects, 0 warnings/errors. Full suite including WPF smoke: 141 passed, 0 failed, 1 unchanged symlink skip. The previous final-build smoke exclusion has been superseded by this complete refinement run.
- [x] Native smoke verified independent expansion/selection, tri-state counters, sidebar width/input preservation, editor resizing, filter/view selection preservation and bounded realized containers at 100/1k/10k results. Actual DPI scale: 1.25.
- [x] Interface and branding approved by the user for Phase 02 closure. Supplied SVG geometry/colors/proportions, ten ICO resolutions, shared header/About resources and native executable/window icons have recorded integration checks in src/FileForge.Desktop/Assets/Branding/README.md.
- [ ] Execute/document the complete ten-state end-to-end interaction matrix and physical row/checkbox/keyboard gestures. Earlier Computer Use inspection was interrupted; visual approval does not imply these checks were executed.
- [ ] Assess the higher measured load/switch times with repeatable same-DPI/layout comparisons. Current observations are documented, not hidden; no claim of performance equivalence or improvement is made.
- [ ] Wider DPI/monitor, accessibility, real shell interaction and virtualized/cloud-provider production matrix remain pending.

Latest existing post-branding validation: Release build, 7 projects, 0 warnings/errors; 141 passed, 0 failed, 1 symlink-privilege skip. No build or tests were rerun for administrative closure; existing recorded evidence was reviewed. See docs/UX_REFINEMENT_VALIDATION.md, its raw JSON and src/FileForge.Desktop/Assets/Branding/README.md. Controlled performance acceptance and the production provider matrix remain open; they must not be reported as passed. Phase 03 was subsequently authorized separately; see its current implementation and validation status below.

## Phase 03 — copy operations, pending acceptance

Authorized by the supplied Phase 03 specification after the approved v0.2.0 baseline. Source version is 0.3.0 preview. Implementation is available for practical/visual review, not a definitive tagged production release.

- [x] Separate Core transfer contracts/models and Infrastructure planning/execution; search matching/traversal source unchanged.
- [x] Windows Copy files / CF_HDROP / Ctrl+C and preserved Copy path/text editing, shared Grouped/List selection and explicit clipboard feedback.
- [x] On-demand themed transfer window, hidden-selection warning/scope choice, four organizations, four conflict policies, virtualized/filterable preview/report and stale-plan rejection.
- [x] Files/directories/empty directories, original search-root structure, first matching term/order/leading zeros, duplicate/overlap disclosure and no directory-reparse traversal.
- [x] Sequential asynchronous copy, exclusive destination temporaries, source/target revalidation, conservative concurrency blocking, progress/cancellation and retained partial results; no source mutation, delete-first replacement or rollback.
- [x] Final full-suite evidence (2026-11-30): seven Release projects, zero warnings/errors; 203 passed, zero failed, one unchanged symlink skip. All 141 baseline cases retained plus 62 added. Canonical-alias deduplication regression and complete native smoke passed. Exact provenance is in docs/PHASE03_VALIDATION.md.
- [x] Real 100/1,000/10,000 small-file transfers with every output hash checked; 64 MiB copy, cancelled 16 MiB copies, local sharing failures and real junction/hard-link cases. Native WPF responsiveness/10,000-row preview virtualization tested.
- [x] Real Ctrl+C → Explorer Ctrl+V test (two synthetic files, hashes equal); real preview/confirmed transfer/report through the main window (two files, zero failures).
- [x] User practical/visual approval of the new transfer surfaces and workflows received on 2026-11-30; local v0.3.0 commit/tag authorized. This is not evidence of unexecuted environmental tests.
- [ ] Validate **Google Drive Desktop transfer compatibility and virtualized directories before production use**, separately from search: streaming/mirroring, placeholders, online/offline transitions, hydration and completeness. OneDrive/provider matrix remains mandatory. Current transfer service intentionally rejects reparse/offline/recall-marked entries.
- [ ] Real ACL, disk-full/quota, disconnected UNC/SMB/removable destinations, long/UNC paths, case-sensitive NTFS, provider replacement/power-loss behavior, broader accessibility/DPI and complete interactive conflict matrix.
- [ ] Assess in-memory plan/report limits and small-file throughput under representative workload. The 10,000-file observed execution took about 116.7 seconds on 2026-11-27 and 49.5 seconds in the final 2026-11-30 run; neither is a general responsiveness/throughput guarantee or a controlled improvement claim. Plan creation took about 6.9 seconds in the final run. Raw summaries are retained in docs/benchmarks/phase03-transfer.json.

Source data and last-write time checks are not a filesystem snapshot. Destination ACL/owner, attributes, alternate streams, directory timestamps and other backup metadata are not explicitly cloned. Blocked native calls can delay cancellation; unknown crash leftovers are not automatically removed. Existing destination files remain until a completed temporary is ready; no provider-wide atomicity claim is made. Created directories and completed copies/replacements remain after cancellation. All inherited environmental/performance limitations above remain open unless specific passing evidence supersedes them.

See docs/TRANSFERS.md and docs/PHASE03_VALIDATION.md. Subsequent administrative closure records the user approval, commit and local tag v0.3.0. No push was authorized. Phase 04 proceeds only under the separately supplied specification.
