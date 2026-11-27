# Validation — v0.1.0 baseline

Date: 2026-11-27. This document records the Phase 00/01 baseline; the later Desktop implementation and its separate validation are documented in [DESKTOP_VALIDATION.md](DESKTOP_VALIDATION.md). No file-operation features are claimed.

## Environment and foundation

- Initial workspace was empty; no previous files, configuration or Git repository were overwritten.
- Git 2.55.0.windows.5 available; local repository initialized on main. Administrative closure records the source baseline in the initial commit and local v0.1.0 tag, without remote publication.
- Windows x64, OS version 10.0.26200. The CIM OS-caption query was unavailable in the sandbox; the OS version was verified via PowerShell/.NET runtime information.
- No dotnet command or SDK was initially found in PATH or standard install locations. Official dotnet-install downloaded portable SDK 10.0.404 to the ignored .tools/dotnet directory, without an administrative/system-wide installation. Runtime: 10.0.15. No future UI/installer toolchain was installed.
- The sandbox blocked network DNS for setup and VSTest/testhost communication during the first test attempt. Package download and final VSTest execution succeeded with the environment's tool permission mechanism. This is a development-harness restriction, not an application runtime dependency. Normal PowerShell commands appear in README.md.

## Build

`dotnet build FileForge.sln -c Release --no-restore -m:1 /nodeReuse:false /p:UseSharedCompilation=false`

Succeeded: **5 projects, 0 warnings, 0 errors**. Nullable analysis and TreatWarningsAsErrors enabled. A clean Release rebuild was also performed after switching to the xUnit variant without Microsoft Testing Platform. Runtime projects have empty NuGet dependency graphs. Final test output folders contain no telemetry/Application Insights assemblies.

## Tests

`dotnet test FileForge.sln -c Release --no-build --no-restore -m:1 /nodeReuse:false --logger trx --results-directory artifacts/test-results`

| Project | Passed | Failed | Skipped | Total |
|---|---:|---:|---:|---:|
| FileForge.UnitTests | 44 | 0 | 0 | 44 |
| FileForge.IntegrationTests | 33 | 0 | 1 | 34 |
| Total | **77** | **0** | **1** | **78** |

Final command exit code: 0. TRX files are local artifacts in artifacts/test-results (ignored by Git). The most recent final run reported 113 ms for unit tests and 180 ms for integration tests, excluding runner startup; these test timings are not engine benchmarks.

Coverage includes all seven match modes; supplied ProductCode examples and explicit boundaries; leading zeros; Unicode/accent/case options; exact extension and dotted-directory rules; wildcard anchoring/escaping; raw input/empty/duplicate diagnostics; regex syntax identity, invalid patterns and timeouts; multiple extensions; recursive/nonrecursive scans; files/directories/both; multiple terms per unique result; missing terms; identical names in different subdirectories; absolute/relative paths and metadata; invalid/missing/non-directory roots; pre- and mid-search cancellation; progress throttling/final snapshot; callback exception propagation; open/MoveNext/metadata failures; and consistent report totals.

The internal observed directory source proves each directory is enumerated exactly once for a 100-term bulk search. Synthetic inaccessible/disconnected/disappearing entry failures prove recovery and Unresolved outcomes without depending on machine ACL/network state. They are fault-injection tests, not proof of real SMB or ACL behavior.

Real Windows tests verified hidden files/subtree filtering and a file locked with FileShare.None: names and metadata remained searchable without content reads or changes. A real junction pointing to its own ancestor was returned once, never traversed, and rejected as a source root. This junction test ran without administrative setup.

**One explicit skip:** DirectorySymlinkLoopIsReportedWithoutTraversalAndCannotBeRoot. Windows denied symbolic-link creation because the session lacks the required privilege/developer-mode permission. The test records its skip reason; it is not presented as passed. No Windows privilege, developer-mode or system policy setting was changed to force a positive result.

## Benchmarks

Small, daily and large scenarios executed with exact association checks and no errors. Measurements and JSON evidence are in [BENCHMARKS.md](BENCHMARKS.md). The future million-file stress scenario is prepared but unmeasured.

## Remaining platform validation and known limits

- Real directory/file symbolic links under an account with appropriate creation permission; dangling links; other mount-point configurations. Junction cycle handling has been tested as described above.
- Real ACL-denied subtrees, disconnecting SMB/network shares and removable drives. Recovery paths are fault-injection tested, but these providers were not available for end-to-end validation.
- **Production prerequisite:** validate Google Drive Desktop (streaming and locally mirrored configurations where available), OneDrive Files On-Demand, other cloud placeholders, virtualized directories and provider-specific reparse behavior before production use in those environments. Check offline/online enumeration, metadata, completeness and hydration behavior with synthetic fixtures. Directory reparse subtrees are deliberately not searched; compatibility or absence of provider-triggered hydration/content downloads has not been established by these tests. The complete pending matrix and carried-forward limits are recorded in ROADMAP.md.
- Extended/long UNC paths, case-sensitive NTFS directories and unusual filesystem providers. Standard Windows temporary paths were exercised.
- Files may disappear/change after cached enumeration metadata was captured. Results are a best-effort view, not an atomic snapshot. Cached results can describe an entry that no longer exists at completion.
- Cancellation cannot interrupt a currently blocked native filesystem call. One in-progress regex comparison can run until its configured timeout. Progress events may queue if an observer's context is busy; callbacks must not block the worker unnecessarily.
- Unique entries use lexical absolute paths, not physical file IDs. Hardlink paths remain distinct; malicious reparse replacement races are outside the guarantees of this path-based enumerator.
- Full results, term associations and errors are retained in memory. Current comparison complexity is O(entries × unique terms). Million-entry memory/throughput needs measurement before further optimization.

These limitations and unavailable platform tests are disclosed as required; no positive result is invented. Phase 01's features and all tests executable in this environment are complete. The remaining platform matrix belongs to continued validation, not hidden feature work or automatic Phase 02 implementation.
