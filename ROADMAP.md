# Roadmap

Current release: **v1.0.0 stable**, authorized on 2026-12-09. The user accepted the existing application and Phase 06, and removed Phase 05 from scope. Earlier dated sections below are historical evidence; their no-publication restrictions were superseded by this explicit release authorization. Unexecuted technical checks remain documented limitations, not claimed passes.

| Phase | Version | Scope | Status |
|---|---|---|---|
| 00 | foundation | Environment, solution, development rules and documentation | Complete |
| 01 | v0.1.0 | Independent, read-only search engine | Complete; disclosed platform validation remains |
| 02 | v0.2.0 | WPF desktop interface and MVVM | Complete; interface/branding approved; technical/environmental validation tracked below |
| 03 | v0.3.0 | Copy operations | Complete; user practical/visual approval received; provider validation pending |
| 04 | included in v1.0.0 | Classic Explorer integration, distribution and beta corrections | Accepted within stable scope on 2026-12-09; known environmental limitations retained |
| 05 | removed | Optional productivity features | Removed from scope by user decision on 2026-12-09; not implemented |
| 06 | v1.0.0 | Stable release, packaging and release validation | Complete by user acceptance on 2026-12-09; release checks recorded separately |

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

## Phase 04 — v0.4.0 preview, pending practical acceptance

- [x] Phase 03 user approval recorded; local commit 0a1cbd7 and annotated tag v0.3.0 created without push. Inherited validation limitations are unchanged.
- [x] Strict --source startup, existing location prefill/input focus, worker validation, editable source and no automatic search; unknown arguments are messages, not executable commands.
- [x] Two optional classic Explorer verbs (selected directory/background), per-user exclusive HKCU keys, correct quoted %1/%V handling, official icon and independent processes. No modern menu/COM DLL, wildcard file association, HKLM change or Explorer restart.
- [x] Per-user NSIS wizard, local/existing installation detection, retained options, Start Menu/desktop shortcuts, installed-app metadata, update/reinstall and ownership-aware uninstall through a real self-contained setup helper.
- [x] SHA-256 payload/ownership validation, safe dedicated roots, modified/unowned resource preservation, backup/rollback attempts and explicit failure reporting. No recursive custom-directory removal or forced process termination.
- [x] Windows x64 self-contained portable ZIP and NSIS installer generated with reproducible scripts. Official branding/source fidelity retained. Installer is unsigned and requests user/asInvoker.
- [x] Final Release build: eight projects, zero warnings/errors. Complete suite: 245 passed, zero failed, one unchanged symlink skip; all 203 baseline cases retained plus 42 added.
- [x] All 409 payload hashes verified; real portable startup with a missing DOTNET_ROOT loaded portable/coreclr.dll, preserved the synthetic Unicode source and exited 0. Actual Windows command splitting and native WPF focus passed. A temporary-only NSIS shortcut fixture passed without touching profile shortcuts or app Registry.
- [ ] Actual per-user installation/upgrade/reinstall/uninstall, Start Menu/desktop launching, both real Explorer menu contexts, explicit search/copy from Explorer and installed-app metadata removal. These require explicit real-environment authorization or an isolated Windows environment; no such product install/uninstall was performed.
- [ ] User practical/visual approval of v0.4.0; definitive tag withheld. Signed distribution/SmartScreen and clean-machine/organizational policy behavior remain unvalidated.
- [ ] Live UNC/removable/cloud/redirection/long-path/ACL/quota/disk-full/power-loss and wider accessibility/DPI matrices. Google Drive Desktop/OneDrive/virtualized search/copy validation remains a separate mandatory production prerequisite.

Final artifact sizes: installer 127,385,084 bytes (121.48 MiB); portable ZIP 65,484,919 bytes (62.45 MiB); portable tree 147,153,593 bytes (140.34 MiB). Details, hashes and provenance: docs/INSTALLATION.md, docs/PHASE04_VALIDATION.md and docs/benchmarks/phase04-distribution.json. No remote publication or Phase 05 implementation is included.

## Phase 04 beta corrections — 0.4.0-preview.2, practical acceptance pending

- [x] Actual repository confirmed outside OneDrive; original uncommitted Phase 04 work preserved. No commit/tag/push or Phase 05 initiated.
- [x] Existing HKCU selected/background commands and installed executable inspected read-only; both are present. Background-specific selection metadata and obsolete-value migration corrected; native quote/Unicode tests retained. Actual installed Explorer behavior is not certified.
- [x] Reference-format/parenthesis cases, strict vs opt-in description-code extraction, independent negative filters, explicit exclusion diagnostics and visible-only copy defaults implemented.
- [x] Metadata-only classification distinguishes recognized cloud tags from redirects. Plain offline/recall sources may be read by explicit transfer; links/unknown redirects remain blocked. Historical v0.3.0 blanket restriction above is superseded for these recognized cases.
- [x] Optional visible-row thumbnails with bounded cache/concurrency and cancellation; virtualized/unknown storage remains cache-only. Actual Google Drive reports Fixed/FAT32, without reparse on sampled directories; that is not evidence of local file content availability.
- [x] Controlled alternating previous-binary/current measurements on the same local synthetic datasets; integrity checks, detailed timings, progress throttling, pooled buffer, fewer repeated path checks and compact preview implemented. Durable flush retained.
- [ ] Practical search completeness against the user's expected file list; current reference fixtures do not prove every real product variation is recovered.
- [ ] **Mandatory before production: Google Drive Desktop/OneDrive/virtualized directories** — recursive metadata completeness, provider tags, offline/unavailable transitions, local vs on-demand state, authorized hydration/read/copy, destination publication/replacement behavior and cached-thumbnail availability. No real corporate content read/copy or corporate write was performed.
- [ ] Small-file throughput remains materially slower than basic File.Copy/CopyFileEx controls. Cold-cache, Explorer/IFileOperation, network/cloud and controlled equivalent-safety parallel measurements remain pending; no broad speed-up claim is authorized.
- [ ] Actual preview.2 installation/upgrade/reinstall/uninstall, preservation of real options/shortcuts/unknown files and background-menu behavior in both Windows classic contexts. Setup was generated, not installed; practical update requires separate authorization.
- [ ] All inherited ACL, quota/disk-full, disconnected UNC/SMB/removable media, long paths, case-sensitive NTFS, provider/power-loss, clean-machine unsigned/SmartScreen policy, wider DPI/accessibility and full interactive-state matrix remain open.
- [ ] User approval of preview.2; definitive v0.4.0 tag and Phase 05 withheld. Read docs/PHASE04_BETA_VALIDATION.md for current build/tests/artifact evidence and reproducible validation steps.

Final beta evidence: Release eight projects / zero warnings/errors; 290 passed, zero failed, one symlink-privilege skip. Final Desktop/affected-integration reruns passed without duplicate counting. Portable and NSIS preview.2 packages generated; 409 payload hashes, native self-contained startup, source preservation and asInvoker verified. No installer execution or real Registry writes occurred. See docs/PHASE04_BETA_VALIDATION.md and docs/benchmarks/phase04-beta-distribution.json. Practical acceptance remains open.

## Extension filter clarification — preview.3 (2026-12-01)

- [x] Fixed search/ignore sections, visible chips, accordion category editing and explicit conflict warning/resolution implemented in both search and result filters.
- [x] Reported PNG/JPG overlap covered; resolving it preserves unrelated PSD exclusion, original results and shared selection without rescanning.
- [x] Release build: eight projects, zero warnings/errors. Complete Desktop suite: 109 passed, zero failed/skipped; Core unit suite: 64 passed, zero failed/skipped. Five new Desktop cases; native WPF conflict action, fixed labels, accordion, bindings and existing virtualization/copy smoke passed.
- [x] User practical approval of the preview.3 extension-filter interface received on 2026-12-09. The user confirmed testing and approving the latest filter version.
- [ ] All inherited Drive/provider, installed Explorer/update/uninstall, performance, signing, accessibility/DPI and production validations remain pending; this approval does not certify those environments.

Review renders: artifacts/extension-ux/extension-conflict.png and extension-resolved.png. Current-run scope is documented in docs/EXTENSION_FILTER_UX.md; no new transfer benchmark or full Integration suite rerun was needed for this Desktop-only logic change.

Preview.3 portable/NSIS artifacts are available locally. All 409 payload hashes and self-contained native startup passed; synthetic source preserved, exit 0. No installer execution, real Registry writes, remote publication or definitive tag. Evidence: docs/benchmarks/phase04-extension-ux.json.

Approval scope (2026-12-09): preview.3 extension-filter UX is accepted. Phase 04 remains open for its documented general validations; no new build/test run, code change, release/tag, commit, push or Phase 05 was authorized or performed for this administrative record.

## Stable closure — 2026-12-09

The user removed Phase 05 as unnecessary and accepted Phase 06, explicitly authorizing the current application as v1.0.0 stable on GitHub. This administrative scope decision supersedes historical no-publication restrictions; it does not claim pending environmental tests passed. No productivity extras were implemented. The approved preview.3 search/copy behavior and branding are preserved.

- [x] Product/About/package version 1.0.0 and numeric Windows PE version 1.0.0.0 prepared; synthetic preview.3 → stable upgrade/uninstall regression preserves personal files.
- [x] Release solution build: eight projects, zero warnings/errors. Complete suite: 296 passed, zero failed, one unchanged symlink-privilege skip.
- [x] Self-contained portable ZIP and NSIS installer generated. All 409 payload hashes, local-runtime startup with missing DOTNET_ROOT, synthetic source preservation, normal exit and user/asInvoker metadata passed. No actual installer execution or real Registry writes.
- [x] Source candidates reviewed for ignored caches/build/private files and credential patterns. Binary downloads are release assets; source Git remains free of generated packages.
- [x] README/download instructions, changelog, project scope and release notes updated; Phase 05 removed and Phase 06 accepted complete.

Known provider/search completeness, remote/cold-cache throughput, installed Explorer/lifecycle, ACL/quota/UNC/long-path/power-loss, signing and wider accessibility/DPI limitations remain open as documented limitations of the accepted release scope. They are not silently converted to passing checks. Current evidence: docs/RELEASE_1.0.0.md and docs/benchmarks/release-1.0.0.json.
