# Copy operations — v0.3.0 preview

Phase 03 adds copying only. The search engine remains metadata-only/read-only. Originals are not moved, renamed, deleted or overwritten. The user approved the new transfer surfaces/workflows on 2026-11-30. Environmental production prerequisites remain pending.

## Windows clipboard

Select results in Grouped or List, then use Copy files, the context-menu action or Ctrl+C within the results workspace. The application validates existence/metadata on a worker, deduplicates canonical paths and publishes Windows CF_HDROP references with Preferred DropEffect=Copy on the UI STA thread. Paste in Explorer with Ctrl+V. Copy path remains textual; text fields retain their native Ctrl+C. Clipboard access failures appear in the existing message area.

The confirmation counts references placed on the clipboard. It is not a transfer-completion report: subsequent Explorer copying, its decisions, errors and progress are managed by Windows. Cut/Ctrl+X is not implemented for result files.

## Copy to folder

The result toolbar/context-menu action opens a modal configuration window only on demand. It shows selected files/folders, associated terms, known size and the count hidden by current filters. Choose all selected items (default) or only visible selected items. Selection identity remains shared between Grouped and List.

Paste an absolute local or UNC destination or use the native folder picker. The destination may not exist yet. Configuration and preview do not create files/directories. Preview operation enumerates selected directory contents and shows source, planned destination, size, action and warnings in a virtualized table. Filter details to conflicts/unavailable entries or skipped entries. Edit the configuration without losing values; destination, organization, policy, scope or selection edits invalidate the preview. A late-completing preview cannot replace newer settings.

Organization choices:

- Single folder (default): files directly in destination; a selected directory retains its own name/internal tree.
- Group by search term: first associated term in original executed-search order; leading zeros and valid characters retained. Multiple associations are disclosed and do not duplicate a copy. Invalid/reserved Windows names or case-normalized folder collisions are unavailable, not silently sanitized.
- Group by extension: upper-case extension folder; No extension for extensionless files. Unavailable when the chosen scope includes directories, with an explanation.
- Preserve original structure: relative to the executed search root, even after the main Search Location field is edited.

Selected directories include nested/hidden regular entries and empty directories. Selected descendants already covered by a selected directory are explicit overlap/Skip rows. A directory cannot be copied into itself. Reparse/offline/recall entries and reparse ancestors are rejected rather than followed. Unenumerated/inaccessible entries are disclosed; this is a partial plan, not proof of complete provider coverage.

## Conflicts and confirmation

Skip existing files is the default. Keep both reserves an available numbered name for the new copy, retaining existing files. Ask opens a compact decision window with Skip, Keep both, Replace, Apply to all remaining file conflicts and Cancel operation. Replace policy requires explicit confirmation of the preview's potential replacement count. File/directory type conflicts never authorize deleting/replacing a directory; they are retained and disclosed/skipped.

Conflicts are rechecked before streaming and final publication. Newly appearing or changed conflicts under Replace require another decision; an already explicitly applied-to-remaining decision can cover later file conflicts. Without a resolver, unresolved conflicts are skipped. Same-path and supported Windows hard-link identity checks prevent copying onto the source. A service-issued plan can execute once only; a new preview is required to retry. All-skip/unavailable previews have no executable action and remain reviewable without IO.

The final action is Copy files with the executable preview count. Copying is sequential, off-dispatcher, with per-file bytes, total element progress, total written bytes, elapsed time and calculated speed when available. Competing FileForge transfers are rejected within a process and the current Windows session; other tools/Windows sessions are not locked out.

## Integrity, cancellation and reports

Each file is streamed into an exclusive CreateNew `.fileforge-<guid>.tmp` in its destination directory. Source size/last-write time are checked before and after reading and again before publication. Data is flushed; file last-write time is copied. Only then is the definitive name published using a non-overwriting move or explicitly authorized File.Replace. There is no delete-first replacement fallback. Source streams permit readers but deny concurrent writers/deletion on providers honoring Windows sharing rules.

Cancel stops new transfers and requests cancellation of the current stream. The UI stays Cancelling until acknowledgement; a blocked native filesystem call/flush may not interrupt immediately. Cleanup is limited to the temporary created by that iteration. Cleanup failures report its path; crashes/provider disconnects can leave a temporary. Unknown leftovers are never automatically deleted. Already copied/replaced files and newly created empty directories remain; there is no rollback.

The compact report has actual per-item outcomes, planned count, copied files, created directories (including destination/organization ancestors), skips, renames, replacements, failures, not-processed items, written bytes and elapsed time. Bytes written include partial writes to subsequently discarded temporaries; they are not the byte size of completed copies only. Details can be filtered; Open destination, Copy report and Close are explicit actions. No persistent history/CSV export is added.

## Limits and required production validation

- Metadata-only planning cannot prove effective write permission without attempting execution. Free space is an estimate from DriveInfo where available; it does not reserve space or establish provider quota/availability.
- Only file data and file last-write time are explicitly copied. Creation/access times, directory timestamps, owner/ACLs, attributes, alternate data streams, hard-link topology, EFS and sparse/compression semantics are not explicitly preserved. New files may inherit destination permissions; File.Replace can retain platform-defined destination metadata. Do not use as a metadata-complete backup tool.
- No end-to-end provider atomicity is claimed. File.Replace/flush/rename capabilities depend on filesystem/provider; unsupported replacement fails without an unsafe delete fallback. Power loss, external mutations and adversarial reparse/identity races are outside a filesystem-transaction guarantee.
- Path containment/identity is lexical and case-insensitive, supplemented by Windows file IDs where available. Case-sensitive directories and providers without reliable identity require separate validation. Extended device-prefix paths are rejected; ordinary long/UNC paths still need environmental coverage.
- Reparse, offline and recall-marked entries are intentionally unsupported by the transfer service. Ordinary synced files may still invoke provider behavior. **Google Drive Desktop streaming/mirroring, OneDrive Files On-Demand and virtualized directory transfer compatibility require independent validation before production use. Search compatibility proves no transfer guarantee.**
- Plans/reports/results remain in memory. UI virtualization bounds visual containers, not total planning memory. Small-file scale measurements include conservative per-file flush/validation cost and are not throughput guarantees for larger files, networks or cloud providers.

See [Phase 03 validation](PHASE03_VALIDATION.md) and the root roadmap for actual passing evidence and outstanding environments. Phase 04 and definitive v0.3.0 tagging require separate approval.