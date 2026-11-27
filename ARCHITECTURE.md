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
```

Core contains immutable public request/options/result/report records, input validation/normalization, name matchers and IFileSearchEngine. Infrastructure implements directory traversal and handles filesystem failures. IDirectorySource is an internal, minimal test seam, not a public filesystem framework. No DI container, mediator, repository layer or UI dependency is needed.

Future Desktop will reference Core and Infrastructure; it is intentionally absent now. Installer, file operations, Windows integration and persistence directories are also absent until they have real implementations.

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

onResult runs synchronously on the worker thread and provides natural backpressure. It must be fast; marshal to the UI explicitly in a future desktop adapter. IProgress implementations choose their own scheduling; Progress<T> captures its construction context, and queued handlers may execute after SearchAsync completes. Observer exceptions propagate to the caller and are not filesystem errors.

## Errors and report semantics

Invalid requests return InvalidRequest with diagnostics and zero inspected entries. Recoverable IO/security errors are recorded with path/code/message and scanning continues through sibling subtrees. Enumeration failure ends only that directory's iterator. Failed metadata entries are skipped or retain partial/null metadata if already matched. A regex timeout disables that term for the remaining operation and records one error for it.

Completed means the selected scope finished without errors. CompletedWithErrors and Cancelled retain partial matches. Zero-match terms become NotFound only for Completed; otherwise they are Unresolved. Positive counts in partial reports are lower bounds. No-term inputs and invalid patterns are represented separately from valid terms. Normal exclusions (hidden, recursion off, reparse subtrees, extensions) define the search scope, so NotFound is never a claim about excluded locations.

## Complexity and limits

Current comparisons are O(inspected eligible entries × unique terms), with hashing for duplicate input/path elimination. Memory is O(inputs + matched associations + results + errors + pending directories); results remain in the final report even when also delivered progressively. These are intentional v0.1.0 tradeoffs. Million-entry operations with many matches may consume substantial memory. Benchmark before introducing Aho-Corasick or parallel traversal.

See docs/MATCHING.md for naming rules and docs/VALIDATION.md for tested and pending environments. Directory trees can change between attribute checks and traversal; this is a name-based enumerator, not a filesystem snapshot or a security sandbox against adversarial junction replacement.
