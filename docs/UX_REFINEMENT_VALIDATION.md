# Phase 02 UX refinement — implementation and validation

Date: 2026-11-27. Version: 0.2.0. SDK 10.0.404 / runtime 10.0.15, Windows x64 build 26200. This records refinement validation before source publication. The user subsequently approved the interface and branding and requested Phase 02 closure with local tag v0.2.0. Approval does not imply execution of pending technical checks. No build/tests were rerun for administrative closure; Phase 03 remains not started.

## Scope and completed changes

- Reusable DisclosureHeader/DisclosureExpander: full-width expansion target, right-side 16-DIP vector chevron, minimum 36-DIP height, independent checkbox, native focus/toggle semantics and subtle hover/pressed feedback. Category counters preserve full/partial/empty selection.
- Compact brand/About/source bar, icon-only folder picker, session-only sidebar collapse with saved width, Bulk editor height grip, compact nonzero-only input diagnostics and contextual Exact/Regex options. Search and active Cancel share a stable action region, including the collapsed rail.
- Grouped/List icon controls, separate Select menu scopes, contextual clear/expand/collapse commands, compact name search, collapsible advanced result filters with active-state indication and retained selection.
- Whole grouped file-row selection with Ctrl toggles and Shift ranges over current expanded row order. Selection changes do not reset the result projections. Shared checkbox identity, native List extended selection, explicit double-click opening and per-group/global/filtered scopes remain.
- Relative parent locations derived from engine metadata (Root for direct children); absolute paths retained for tooltips and Open/Reveal/Copy path/Properties. Cached frozen application vectors distinguish image/document/sheet/archive/video/audio/folder/AI/PSD/INDD/CDR/design/code/presentation categories, with generic fallback. No thumbnails, native icon extraction or render-time filesystem/provider requests.
- Dark scrollbars, copper control focus/selection, smaller permanent summaries and contextual footer. Technical explanations remain in tooltips/documentation; real warnings/errors remain visible.

Core and Infrastructure source/matching/traversal behavior were not changed. No dependency was added. Native per-file Windows association icons were deliberately replaced by original cached application vectors, an allowed alternative that avoids provider IO or hydration risks.

## Build

Final Release build: **7 projects, 0 warnings, 0 errors**, command exit 0. A prior attempt failed because the previous interactive FileForge process held the apphost executable open; it was closed normally before the successful build. Close a running application before rebuilding it.

## Full automated suite

`dotnet test FileForge.sln -c Release --no-build --no-restore -m:1 /nodeReuse:false --logger trx --results-directory artifacts/ux-refinement/tests`

| Project | Passed | Failed | Skipped | Total |
|---|---:|---:|---:|---:|
| UnitTests | 44 | 0 | 0 | 44 |
| IntegrationTests | 33 | 0 | 1 | 34 |
| Desktop.Tests (including WPF smoke) | 64 | 0 | 0 | 64 |
| Total | **141** | **0** | **1** | **142** |

Command exit: 0. The unchanged skip is directory-symlink creation denied by Windows. Unlike the earlier Phase 02 final-build logic-only run, this refinement executed the **complete current suite including the native STA WPF smoke**, after all executable source changes. Local TRX artifacts are ignored by Git.

Added/updated tests cover compact counts, mode-relevant advanced options and retained values, extension category counters, disclosure/check independence, tri-state transitions, session layout/input preservation, editor resizing, metadata-only icon mapping/frozen cache reuse, relative locations/absolute action targets, row/Ctrl/Shift and checkbox identities, projection-reset prevention on selection, active filters and contextual commands/status. Existing engine/presentation/regression tests remain approved.

The expanded WPF smoke opens a native window and uses its own controls/automation peers to verify actual header/check targets and state binding, category partial states, Bulk resize grip, sidebar width restore, About, grouped selection, filter closure and Grouped/List preservation. It scrolls to the last synthetic row in both views, checks realized-container bounds, resizes to 900×620 and verifies binding diagnostics. This is a structural/control integration test, not a completed human visual inspection or physical Ctrl/Shift/keyboard test.

## Measured UI/container comparison

One measured operation per scale, Release, window 1240×820 logical pixels, 100 term groups and synthetic in-memory results. Prior raw data: [desktop-virtualization.json](benchmarks/desktop-virtualization.json). Current raw data: [ux-virtualization.json](benchmarks/ux-virtualization.json).

| Results | Prior grouped load | Current grouped load | Change | Prior List switch | Current List switch |
|---|---:|---:|---:|---:|---:|
| 100 | 153.2798 ms | 201.3206 ms | +31.3% | 6.5364 ms | 59.5884 ms |
| 1,000 | 174.8835 ms | 310.0500 ms | +77.3% | 7.0206 ms | 22.3852 ms |
| 10,000 | 256.5513 ms | 521.5538 ms | +103.3% | 10.8292 ms | 84.7690 ms |

| Results | Logical grouped rows | Prior/current grouped containers | Prior/current List containers | Current DPI scale |
|---|---:|---:|---:|---:|
| 100 | 200 | 12 / 16 | 11 / 16 | 1.25 |
| 1,000 | 1,100 | 12 / 15 | 10 / 15 | 1.25 |
| 10,000 | 10,100 | 12 / 15 | 10 / 15 | 1.25 |

**The measured times increased. No equivalence, improvement or absence of a relevant performance regression is claimed.** The previous run did not record DPI; the current run records 125%, uses a denser/different layout, richer header/icon templates and realizes more rows. Neither run is a repeated, controlled same-DPI A/B comparison. These differences limit attribution; they do not erase the observed increase. A controlled repeat/profile and a user assessment of responsiveness remain pending before declaring the performance acceptance criterion met. Container virtualization itself remained bounded: 15 realized grouped/List rows for 10,000 results, rather than materializing the whole collection.

The ~15-second Desktop test duration includes added UI-control/automation checks and other presentation tests; it is not a search or rendering benchmark. Engine search benchmarks were not rerun because engine source/algorithm was unchanged.

## Interactive inspection and Google Drive evidence

The previous app window was observed and closed normally to release its executable; it contained the user's already completed real search. No real dataset was reused for automated testing, no personal/corporate document contents were opened and no new real-drive search was initiated.

After the passing full suite, the refined application was launched for inspection. The first follow-up Computer Use window-discovery call reported **physical Escape pressed by the user**. No further Computer Use calls or substitute input automation were performed. That interruption remains part of the validation provenance; the user subsequently approved the interface and branding.

The complete recorded ten-state end-to-end interaction matrix remains **pending**, not passed by automation: fresh startup; Single; Bulk; expanded extensions; grouped results; List; advanced filters; collapsed sidebar; running search; errors/missing terms. The automated smoke structurally exercised several of these configurations, and the user subsequently provided visual approval separately; this is not execution evidence for the complete matrix. Mouse row/checkbox hit behavior, actual Ctrl/Shift/keyboard focus, native picker/context menu and complete searching/error workflows still need end-to-end review.

The user explicitly reported initial practical approval of the search engine, Bulk grouping and selection, including a real search on a Google Drive Desktop unit. This is recorded as user-reported initial practical validation only. It does not prove compatibility with all streamed/mirrored files, online-only placeholders, provider-triggered hydration, offline transitions, permissions or reparse configurations. The production prerequisites in ROADMAP.md remain mandatory.

## Remaining limits and handoff

- User visual approval of the interface and branding has been received; local v0.2.0 closure is authorized. The complete ten-state end-to-end interaction matrix remains pending after the interrupted automated inspection. Approval does not claim these checks passed.
- Investigate/repeat the higher measured times under controlled equivalent conditions; absence of a relevant responsiveness regression is not yet established.
- Actual 125% DPI was exercised by the native smoke; additional DPI values, per-monitor transitions, accessibility tooling and physical keyboard interaction remain unvalidated. No system display setting was changed.
- The engine still retains results/associations/errors in memory and performs O(entries × terms) matching. UI projections also retain data; bounded visual containers do not remove all projection/selection/layout cost.
- Blocked native source calls remain non-interruptible; Cancelling waits for acknowledgement. Existing reparse/provider restrictions and partial-report semantics are unchanged.

Launch with `./scripts/Start-FileForge.ps1` from the repository root. For rebuilding, first close the running window and use `./scripts/Start-FileForge.ps1 -Build`. To reproduce metrics, set FILEFORGE_UI_METRICS to a local JSON path before the unfiltered full test command above. Synthetic manual fixtures from the initial desktop work remain under artifacts/desktop/manual-data and are not versioned.
