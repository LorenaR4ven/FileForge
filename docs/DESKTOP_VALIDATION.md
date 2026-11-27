# Desktop validation — v0.2.0 implementation

Date: 2026-11-27. Windows x64 build 26200; SDK 10.0.404 / runtime 10.0.15. This is the historical initial desktop-validation record. The user subsequently approved the interface and branding for Phase 02 closure; technical/environmental pending items are tracked in ROADMAP.md. This document distinguishes implementation, automated window checks and human visual approval.

**Historical initial Phase 02 record:** the UX refinement now has a later complete-suite run (including WPF smoke) and a separate timing/interaction report in [UX_REFINEMENT_VALIDATION.md](UX_REFINEMENT_VALIDATION.md). Its passing full run supersedes the earlier final-build smoke exclusion below; previous observations are retained for provenance/comparison.

## Build and engine preservation

Release solution build succeeded with **7 projects, 0 warnings and 0 errors**. The WPF project targets net10.0-windows and produces FileForge.Desktop.exe. Nullable checks/TreatWarningsAsErrors remain enabled. Core and Infrastructure source files were not modified; only the shared solution version moved to 0.2.0 and two real projects were added.

No administrator privilege, heavy visual framework, file transfer implementation, registry mutation, remote service or telemetry was added. CommunityToolkit.Mvvm 8.4.0 is the only new direct runtime package, MIT-licensed; its license manifest and locked dependency graph were checked.

## Automated tests and exact run provenance

| Run | Unit | Engine integration | Desktop | Total passed | Failed | Ignored |
|---|---:|---:|---:|---:|---:|---:|
| Full suite, including visible STA WPF smoke | 44 | 33 | 44 | 121 | 0 | 1 |
| Presentation repeat after combo/category/selection refinements, including STA smoke | — | — | 44 | 44 | 0 | 0 |
| Final build: all logic/integration tests, visible WPF smoke intentionally excluded | 44 | 33 | 44 | 121 | 0 | 1 |

The final code contains **45 Desktop tests**, including one WPF smoke case. One additional nonnumeric-regex-timeout test was added after the 44-case presentation repeat. The final nonvisual run includes that new test and excludes the WPF smoke; it is not claimed as a full final-build suite. The smoke passed on the immediately preceding UI revision, before the final timeout-text binding/validation and failed-operation unresolved-counter refinements. Across these records, 122 distinct cases have passing evidence and the symlink case remains skipped, but these were not all rerun together on the final build.

The one ignored engine test is unchanged: Windows denied directory symbolic-link creation. Real junction cycle handling remains approved. TRX artifacts: artifacts/phase02-tests and artifacts/phase02-final-tests (ignored by Git). All recorded test command exit codes were 0. At this initial stage, the final-build UI-smoke rerun was not performed. The later complete-suite refinement and post-branding runs supersede that limitation, without changing these historical counts.

Presentation tests cover parameter/regex/timeout validation, independent Single/Bulk input and defaults, multi/custom extension normalization, category partial/clear behavior, chips, folder-only preservation, view switching, per-path identity across multiple terms, local extension/name/term/outcome/type filters, visible/global/hidden selection, collapse/expand, new-search reset, executed-request association, final states/report totals, real buffered progress, concurrency prevention, cancellation acknowledgement, partial/final reconciliation, recoverable warnings, fatal failures and explicit shell-action failure reporting. A real FileSearchEngine test uses only a temporary synthetic file tree with guarded cleanup.

The STA smoke opens a real WPF MainWindow, loads both result projections, checks relevant disabled controls, scrolls to the final virtualized item, preserves selection through view/filter changes, resizes to 900×620 and checks binding diagnostics. It is an automated structural test, not proof of complete visual/accessibility correctness.

## Grouped/List scale observations

Latest passing STA repeat, Release, 1240×820 logical pixels, 100 term groups, synthetic in-memory data. Actual realized ListBoxItem/DataGridRow counts are measured through the visual tree; they are not estimates.

| Unique results | Logical grouped rows | Realized grouped containers | Realized list rows | Grouped load | Switch to List |
|---|---:|---:|---:|---:|---:|
| 100 | 200 | 12 | 11 | 153.2798 ms | 6.5364 ms |
| 1,000 | 1,100 | 12 | 10 | 174.8835 ms | 7.0206 ms |
| 10,000 | 10,100 | 12 | 10 | 256.5513 ms | 10.8292 ms |

Raw output: [desktop-virtualization.json](benchmarks/desktop-virtualization.json). One operation per scale, including layout/dispatcher activity; these are not statistical distributions, engine scan timings, arbitrary targets or guarantees on another machine. Final timeout/counter refinements were not remeasured after interactive inspection was stopped. Batches and filters still rebuild in-memory projections; very large result/association counts can consume memory and UI time despite container virtualization.

## Native visual inspection and interruption

The application was started successfully using scripts/Start-FileForge.ps1. Initial Computer Use inspection captured the native window/accessibility tree and found selected combo values showing record representations, plus tri-state interaction refinements. Choice display labels, explicit filter labels, category/group toggles and table checkbox synchronization were corrected; presentation/STA tests were repeated successfully. A final build with stricter numeric timeout text handling was compiled and launched.

The follow-up Computer Use call reported that the user stopped it with the **physical Escape key**. No further Computer Use or substitute input automation was performed. The already generated application was left available for manual review; no claim is made that the final visual revision or a complete interactive search workflow was inspected. Final test execution deliberately omitted the window-opening smoke. The synthetic manual dataset is in artifacts/desktop/manual-data (ignored by Git), with 100 files and one folder; it was generated for review but not interactively searched after the interruption.

## Pending validation and operational limits

- Final appearance is now approved by the user. Technical pending: complete Single/Bulk interactive workflows, extension picker, context menu/native folder picker, Ctrl/Shift/keyboard focus and screen-reader usability. Shell boundaries have fake-service tests; actual associated-app opening, Explorer selection, Properties and clipboard behavior need end-to-end review.
- The initial final-build full-suite/UI smoke gap was superseded by later refinement/post-branding runs (141 passed, 0 failed, 1 skipped), including native smoke at 125% DPI. Broader DPI/multiple-monitor scaling and smaller-display ergonomics remain pending; passing at one DPI is not proof on all displays.
- Google Drive Desktop streaming/mirroring, OneDrive Files On-Demand and virtualized/provider directories require real validation before production use. Reparse directories are not traversed; provider hydration/completeness has not been proven. The full environmental matrix remains in ROADMAP.md.
- Native blocked filesystem calls remain non-interruptible; a cancellation request stays Cancelling until acknowledged. Current regex comparison may run until its configured finite timeout.
- Engine and UI retain results/associations in memory. Flat grouping avoids thousands of simultaneous controls but does not remove O(entries × terms) engine comparisons or in-memory projection costs.
- Error diagnostics expose local paths only within the application or explicit textual copy; no automatic transmission occurs. Result opening can invoke an associated application only after an explicit user command.
- No tag, implementation commit or remote publication was created during this initial validation. Later source publication and approved Phase 02 closure/local v0.2.0 tag are recorded in CHANGELOG.md. Phase 03 remains not started.

## Reproduce

From the repository root: dot-source scripts/Use-DotNet.ps1, restore with locked mode, then build Release and run `dotnet test FileForge.sln -c Release --no-build --no-restore -m:1`. This unfiltered command includes the visible native WPF smoke. For logic-only checks, append `--filter 'FullyQualifiedName!~WpfSmokeTests'`. To save fresh smoke metrics, set FILEFORGE_UI_METRICS to an explicit local JSON output path before the run.

Start the interactive application with `./scripts/Start-FileForge.ps1`; add -Build after edits. Use only synthetic datasets for technical follow-up. Visual approval has been received; Phase 03 requires a separate user request.
