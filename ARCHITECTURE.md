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

Desktop now references Core and Infrastructure. Phase 03 adds separate transfer contracts/services to existing Core/Infrastructure projects. Phase 04 adds per-user installation and classic Explorer commands. Move/delete operations, in-process shell extensions and persistence remain excluded.

## Desktop presentation boundary

Desktop targets net10.0-windows/UseWPF and uses CommunityToolkit.Mvvm ObservableObject, RelayCommand and AsyncRelayCommand. MainViewModel owns lifecycle/state, immutable executed-request association and authoritative final engine reports. SearchConfigurationViewModel owns input/options; ExtensionSelectorViewModel owns categorized/custom formats; ResultsViewModel owns shared ResultItemViewModel identities, ordered term groups, projection filters and global selection. Views are split into MainWindow, SearchConfigurationView, ExtensionSelectorView and ResultsView, with narrowly scoped view code for keyboard, folder dialogs and native table selection.

ISourceValidator performs root attribute validation in Task.Run; regex validation reuses Core matching/validation on a worker. No native path validation runs on the UI thread. This does not make blocked native provider calls cancellable.

BufferedSearchRunner wraps the existing IFileSearchEngine without changing it: a bounded channel holds at most 2,048 pending results and applies worker backpressure. The pump delivers at most 512 results per batch, with a 75 ms delay between deliveries, through IUiDispatcher. Only the latest progress snapshot is retained. Final report reconciliation includes any result counted by the engine just before cancellation interrupted callback delivery. MainViewModel prevents concurrent searches; Cancelling persists until the operation acknowledges cancellation.

BatchCollection resets each projection once per batch. GroupedRows is a flat header/result sequence inside a recycling VirtualizingStackPanel. The unique List uses DataGrid row/column virtualization and native numeric/date sort keys. It deliberately avoids nested scroll viewers or expanded per-group item panels that would defeat virtualization. All projections reuse the same per-path item and checkbox state; no projection triggers a filesystem scan. Group selection includes every match for that term, including filtered-out results. Filtered/global selection commands are explicitly labeled.

WPF resources separate semantic palette/type/spacing tokens, control styles and result templates. Native window chrome and PerMonitorV2 are retained. WindowsResultActions is the only shell/clipboard boundary: explicit Open/Reveal/text copy/Properties are user actions outside the read-only search engine. Shell failures are shown without terminating the application. Phase 02 introduced no file transfer. Phase 03 adds copying through separate services/window; machine-wide Registry editing, persistent history and future-phase integration remain excluded.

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

## Phase 04 startup and deployment boundary

StartupArguments is a strict Desktop parser for no arguments or one --source folder. MainViewModel prefills existing configuration and validates metadata off-dispatcher; MainWindow focuses the existing input. No startup scan, shell evaluation, single-instance IPC or permanent new UI component is introduced. Delayed validation cannot replace a message from a user-initiated search.

Infrastructure/Deployment adds manifest/version/ownership models, InstallationManager, an IInstallationRegistry boundary and a process probe. Installation records only payload SHA-256 files, exact own shortcut locations and created directories. Dedicated-root/reparse/repository checks run before writes; unknown/modified collisions block overwrite. Updates back up owned files, publish through exclusive temporaries, remove only proven obsolete resources and attempt file/Registry rollback on failure. Uninstall hashes each recorded resource and removes only matching files plus empty owned directories; unknown or modified files remain. This is best-effort rollback, not an atomic install across filesystems/Registry.

UserInstallationRegistry is testable through IUserRegistryStore. Its Windows store permits only three exclusive HKCU keys in Registry64 view. Identity/location/known-subtree checks prevent shared/foreign key deletion. Context commands quote the installed EXE and %1/%V with a dot suffix for drive-root safety. No COM extension enters Explorer.

FileForge.SetupHost is the real console installer helper, embedded self-contained in the NSIS installer/uninstaller and requesting asInvoker. It runs only explicit setup commands, coordinates setup instances in the current Windows session and returns distinct failure/running-app codes. Normal Desktop startup never calls this backend. NSIS owns the per-user wizard, temporary payload/shortcut templates and uninstaller generation; InstallationManager owns protected deployment and records. Build scripts publish the untrimmed self-contained WPF app, licenses, portable ZIP, pinned compiler and installer. See docs/INSTALLATION.md and docs/PHASE04_VALIDATION.md.

## Beta correction delta

NameFilter in Core is the shared pure predicate for pre-search and visual exclusions. SearchOptions snapshots all caller-owned filter arrays. Reports retain SearchExclusion paths/reasons/term associations separately from errors; zero results attributable to predicates use FilteredOut, while incomplete scans remain Unresolved. Strict matching is preserved; the explicit prefix option compiles a bounded code matcher once.

Infrastructure.IO.ProviderEntries reads reparse tags using metadata-only FindFirstFileW and distinguishes recognized cloud tags from name-surrogate and unknown tags. Search may enumerate recognized cloud directories without opening contents. Transfers allow normal explicit reads of offline/recall sources; destinations remain checked. Provider exceptions produce explicit diagnostics. Path checks are still name-based and do not constitute an adversarial filesystem snapshot.

ThumbnailService belongs only to Desktop. It verifies physical-volume identity (QueryDosDevice, not DriveType alone), attributes and ancestors before local content decoding. Google Drive here reports Fixed/FAT32, so that report alone is insufficient. Other storage uses IShellItemImageFactory with INCACHEONLY | THUMBNAILONLY; unknown/missing thumbnails fall back. Cache holds up to 512 frozen images <=64x64, converted to 32bpp (8 MiB decoded pixels plus object overhead); two decoders, cancellation and inherited UI state preserve recycling.

The sequential transfer engine retains durable Flush(true), conflict rechecks and exclusive temporary publication; pooled buffering, global 100ms progress and boundary ancestry validation avoid redundant work. LastPlanningTimings/LastExecutionTimings are in-memory diagnostics, not telemetry. Quick Copy omits detailed presentation rows but retains the complete safety plan. Native CopyFileEx and limited parallel controls do not replace the engine without equivalent integrity/cancellation evidence.

The per-user background verb omits MultiSelectModel. The real Registry backend now removes only the recognized obsolete Single value when replacing the validated owned node; unexpected obsolete values fail closed. Preview label 0.4.0-preview.2 maps to numeric update/file version 0.4.0.2, allowing upgrade from installed 0.4.0.

## Extension editor clarification — preview.3

ExtensionFiltersViewModel composes the existing include/exclude ExtensionSelectorViewModels, coordinates editor expansion without changing query state, derives conflicts/effective formats and exposes explicit overlap resolution. ExtensionFiltersView is shared by search options and post-search filtering. SearchConfigurationViewModel and ResultsViewModel retain their existing include/exclude selector accessors and Core option snapshots; only Desktop presentation/composition changes. No new dependency or Core/Infrastructure behavior change is introduced. This supersedes the preview.2 checkbox-driven shared editor.

## Stable release boundary — 1.0.0

The 2026-12-09 user decision removes Phase 05 from scope and accepts the existing application/Phase 06 for stable publication. Runtime behavior is the approved preview.3 implementation; release work changes only version/documentation and the NSIS numeric PE-version input (four components). Existing installation version comparison accepts 1.0.0 as newer than 0.4.0.3. Source is committed to Git; generated Windows x64 installer/portable packages, checksum and NSIS license are distributed through GitHub Releases. Environmental limitations remain explicitly documented and are not new architecture scope.
