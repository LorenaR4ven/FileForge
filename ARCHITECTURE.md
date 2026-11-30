# Architecture

## Projects and dependency direction

```text
FileForge.Core                     (BCL only)
    ^
FileForge.Infrastructure           (Core + System.IO)
    ^
FileForge.IntegrationTests         (xUnit)

FileForge.UnitTests --> Core       (xUnit)
FileForge.Benchmarks --> Infrastructure + Core
FileForge.Desktop --> Core + Infrastructure + CommunityToolkit.Mvvm
FileForge.Desktop.Tests --> Desktop (xUnit / Windows)
```

Core contains immutable public request/options/result/report records, input validation/normalization, name matchers and IFileSearchEngine. Infrastructure implements directory traversal and handles filesystem failures. IDirectorySource is an internal, minimal test seam, not a public filesystem framework. No DI container, mediator, repository layer or UI dependency is needed.

Desktop now references Core and Infrastructure. Phase 03 adds separate transfer contracts/services to existing Core/Infrastructure projects. Installer, move/delete operations, Explorer context-menu integration and persistence remain excluded.

## Desktop presentation boundary

Desktop targets net10.0-windows/UseWPF and uses CommunityToolkit.Mvvm ObservableObject, RelayCommand and AsyncRelayCommand. MainViewModel owns lifecycle/state, immutable executed-request association and authoritative final engine reports. SearchConfigurationViewModel owns input/options; ExtensionSelectorViewModel owns categorized/custom formats; ResultsViewModel owns shared ResultItemViewModel identities, ordered term groups, projection filters and global selection. Views are split into MainWindow, SearchConfigurationView, ExtensionSelectorView and ResultsView, with narrowly scoped view code for keyboard, folder dialogs and native table selection.

ISourceValidator performs root attribute validation in Task.Run; regex validation reuses Core matching/validation on a worker. No native path validation runs on the UI thread. This does not make blocked native provider calls cancellable.

BufferedSearchRunner wraps the existing IFileSearchEngine without changing it: a bounded channel holds at most 2,048 pending results and applies worker backpressure. The pump delivers at most 512 results per batch, with a 75 ms delay between deliveries, through IUiDispatcher. Only the latest progress snapshot is retained. Final report reconciliation includes any result counted by the engine just before cancellation interrupted callback delivery. MainViewModel prevents concurrent searches; Cancelling persists until the operation acknowledges cancellation.

BatchCollection resets each projection once per batch. GroupedRows is a flat header/result sequence inside a recycling VirtualizingStackPanel. The unique List uses DataGrid row/column virtualization and native numeric/date sort keys. It deliberately avoids nested scroll viewers or expanded per-group item panels that would defeat virtualization. All projections reuse the same per-path item and checkbox state; no projection triggers a filesystem scan. Group selection includes every match for that term, including filtered-out results. Filtered/global selection commands are explicitly labeled.

WPF resources separate semantic palette/type/spacing tokens, control styles and result templates. Native window chrome and PerMonitorV2 are retained. WindowsResultActions is the only shell/clipboard boundary: explicit Open/Reveal/text copy/Properties are user actions outside the read-only search engine. Shell failures are shown without terminating the application. Phase 02 introduced no file transfer. Phase 03 adds copying through separate services/window; registry editing, persistent history and future-phase integration remain excluded.

Desktop tests inject dispatcher, source validator, engine and shell boundaries. A real-engine synthetic integration test and a separate STA WPF smoke/container test complement presentation unit tests. See docs/DESKTOP_VALIDATION.md for historical run provenance and metrics. The user has approved the interface and branding; outstanding technical validation remains tracked in ROADMAP.md.

### Phase 02 UX refinement

WorkspaceViewModel keeps sidebar visibility/width, Bulk editor height and About visibility separate from search configuration. DisclosureHeader/DisclosureExpander are small native WPF controls whose templates place expansion and selection in sibling hit targets; neither interaction invokes the other. The same header pattern is used in the virtualized grouped projection and configuration/filter regions.

ResultsViewModel adds contextual filter/action state and row-selection gestures over the existing per-path items. Selection changes notify checkbox/group/summary state without resetting the flat or unique collections. Ctrl toggling and Shift ranges use the current expanded file-row order; shared occurrences still select a single global identity. List retains native Extended selection bridged to that identity. No expansion, selection or local filter invokes the engine.

FileIconCatalog classifies extension/type metadata; FileIconConverter caches frozen DrawingImage vectors by category. There are no shell association queries, thumbnails, per-file filesystem calls or cloud downloads in rendering. Relative Location derives only from SearchResult.RelativePath, with Root for directly contained entries. All shell/copy actions still receive the unchanged SearchResult.AbsolutePath.

Icons.xaml, Disclosure.xaml and ScrollBars.xaml separate reusable vectors, 36-DIP expansion rows, independent selection and dark scrollbar templates from generic controls. No new package or engine source change is required. The full refinement run and non-equivalent timing comparison are documented in docs/UX_REFINEMENT_VALIDATION.md.

## Search lifecycle

1. Snapshot caller-owned collections; execute the operation with Task.Run on a worker thread.
2. Trim and normalize terms, retain input diagnostics, identify duplicates, compile regex/wildcard matchers once and validate options/source. Invalid patterns reject the whole request before traversal.
3. Use a depth-first stack of directories and lazy, nonrecursive enumeration for each directory. Open each directory once; compare every eligible name with the prepared terms in that pass. Never run a scan per term.
4. Count all yielded entries as inspected, including entries later excluded by filters. The source root itself is not counted or returned. Hidden subtrees and reparse subtrees are excluded from traversal.
5. Normalize each candidate name once. Retrieve size/mtime only for matching entries using metadata cached by enumeration. Never open document contents. Reparse entries have null size/mtime to avoid querying targets.
6. Deduplicate lexical absolute paths (OrdinalIgnoreCase on Windows), increment term associations and synchronously deliver each result to onResult. Same names at different paths remain separate results. Hardlinks at different paths remain separate entries; physical file identity is not queried.
7. Throttle progress to 100 ms by default, plus initial/final snapshots. Build the final read-only report from the same counters used for delivery.

## Cancellation and observers

CancellationToken is checked between directories, entries and batches of 32 comparisons. Pre-cancellation returns a Cancelled report, rather than a cancelled Task. An OS enumeration call already blocked on a disconnected network cannot be interrupted by a managed token; cancellation takes effect when control returns. No aggressive parallel IO.

onResult runs synchronously on the worker thread and provides natural backpressure. It must be fast; marshal to the UI through the existing bounded Desktop adapter. IProgress implementations choose their own scheduling; Progress<T> captures its construction context, and queued handlers may execute after SearchAsync completes. Observer exceptions propagate to the caller and are not filesystem errors.

## Errors and report semantics

Invalid requests return InvalidRequest with diagnostics and zero inspected entries. Recoverable IO/security errors are recorded with path/code/message and scanning continues through sibling subtrees. Enumeration failure ends only that directory's iterator. Failed metadata entries are skipped or retain partial/null metadata if already matched. A regex timeout disables that term for the remaining operation and records one error for it.

Completed means the selected scope finished without errors. CompletedWithErrors and Cancelled retain partial matches. Zero-match terms become NotFound only for Completed; otherwise they are Unresolved. Positive counts in partial reports are lower bounds. No-term inputs and invalid patterns are represented separately from valid terms. Normal exclusions (hidden, recursion off, reparse subtrees, extensions) define the search scope, so NotFound is never a claim about excluded locations.

## Complexity and limits

Current comparisons are O(inspected eligible entries × unique terms), with hashing for duplicate input/path elimination. Memory is O(inputs + matched associations + results + errors + pending directories); results remain in the final report even when also delivered progressively. These are intentional v0.1.0 tradeoffs. Million-entry operations with many matches may consume substantial memory. Benchmark before introducing Aho-Corasick or parallel traversal.

See docs/MATCHING.md for naming rules and docs/VALIDATION.md for tested and pending environments. Directory trees can change between attribute checks and traversal; this is a name-based enumerator, not a filesystem snapshot or a security sandbox against adversarial junction replacement.

## Branding resource boundary

Assets/Branding in Desktop centralizes the original SVG, reframed SVG, frozen WPF DrawingImage and multi-resolution ICO. The UI uses the compiled vector resource; the executable and native Window.Icon use the ICO. No SVG runtime library, provider query, new package or search-engine change is introduced. Derived resources retain original geometry/fills and only normalize the export's off-page artwork framing.

## Phase 03 copy boundary

Core/Transfers defines immutable request/plan/item/progress/report models, ITransferPlanner, ITransferExecutor and an asynchronous ConflictResolver. Infrastructure/Transfers/FileTransferService implements both contracts without WPF. Its side-effect-free planner snapshots selection and original term order, expands selected directories iteratively, rejects reparse/offline/recall entries and unsafe paths, reserves conflict names and records overlaps/inaccessible entries. Issued plans have read-only row collections, service-instance provenance and one-use execution tickets.

Execution runs off the UI thread with one sequential file stream pair, 128 KiB buffers and a same-directory CreateNew temporary. It flushes data, verifies source size/mtime, preserves file last-write time and only then publishes by non-overwriting File.Move or confirmed File.Replace. Replacement has no delete-first fallback. Target ancestors/conflicts are rechecked before streaming and publication. A process semaphore and named Windows-session semaphore reject competing FileForge transfers; they do not coordinate external tools or other Windows sessions.

TransferViewModel invalidates preview on destination, organization, policy, scope or selection changes; a revision check discards previews completed after edits. The modal TransferWindow reuses palette, branding, controls and virtualization; it has no permanent main-window panel. ConflictWindow returns explicit Skip/Keep both/Replace/Cancel decisions with optional apply-to-remaining. Report rows distinguish skipped, failed and not processed. WindowsFileClipboard validates metadata off-dispatcher and publishes CF_HDROP plus Preferred DropEffect=Copy on the STA thread. The existing result selection identity and Copy path action are retained; text controls keep Ctrl+C.

The search engine's matching/traversal source is unchanged. See docs/TRANSFERS.md for limits and docs/PHASE03_VALIDATION.md for measured evidence. These are checked path-based operations, not a filesystem transaction/security sandbox; provider-specific atomicity is not claimed.
