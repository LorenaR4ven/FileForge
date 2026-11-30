# Phase 03 implementation and validation

Documentation date: 2026-11-30. Baseline: approved v0.2.0 / 23655ac. Current source version: 0.3.0 preview; new transfer interface/practical approval remains pending. No definitive v0.3.0 tag, commit or remote publication is included. Phase 04 has not started.

## Build and suites

The 2026-11-27 full Release build succeeded with seven projects, zero warnings and zero errors. Its complete suite passed 202 cases (44 Unit, 79 Integration, 79 Desktop), zero failures and one unchanged directory-symlink privilege skip. This retained all 141 previously passing cases and added 61 transfer/presentation cases. The original WPF smoke assertion was updated only for version 0.3.0 and expanded with transfer-window checks.

The final 2026-11-30 Release build passed with **seven projects, zero warnings and zero errors**, after canonical-alias deduplication hardening. The **complete unfiltered suite passed 203 cases, zero failed and one skipped (204 total)**:

| Project | Passed | Failed | Skipped | Total |
|---|---:|---:|---:|---:|
| UnitTests | 44 | 0 | 0 | 44 |
| IntegrationTests | 80 | 0 | 1 | 81 |
| Desktop.Tests, including native WPF smoke | 79 | 0 | 0 | 79 |
| Total | **203** | **0** | **1** | **204** |

All 141 baseline passing cases remain, plus 62 added cases. The skip remains Windows denial of directory-symlink creation; real junction and hard-link tests passed. Build/test exit codes were 0. Raw logs/TRX and generated fixtures are ignored local artifacts under artifacts/phase03/review-tests and artifacts/phase03/review-release-build.log. No result is inferred from an earlier source revision.

An earlier focused WPF smoke failed/timed out because ProgressBar.Value attempted a TwoWay binding to read-only ProgressPercent. The binding was corrected to OneWay. The corrected smoke and the subsequent complete 2026-11-27 suite passed. The earlier failed run remains local provenance, not hidden or counted as a final passing case.

## Executed transfer coverage

All tests use synthetic temporary trees with guarded cleanup. Passing coverage includes all four organizations; leading zeros/original term order; multiple associations; duplicate and overlapping selections; extensionless files; empty/nested directories; invalid/reserved names and case collisions; Skip/Keep both/Ask/Replace with explicit confirmation/apply-to-remaining/Cancel; existing, post-preview and during-stream conflicts; source/destination identity including a real hard link; rejected inside-source destination and file/directory replacement; changed/missing source; actual sharing-denied read/replace failures; partial cancellation; owned-temporary cleanup with an unrelated temporary retained; originals/existing destinations preserved; one-use/forged plans; and competing service instances. A real junction cycle and reparse destination ancestors are rejected without traversal.

Presentation tests cover setting/selection/scope invalidation, stale asynchronous previews, hidden selections, extension grouping disabled for directories, real-search root snapshots despite edited Search Location, service reports, cancellation acknowledgement and clipboard validation/failure paths. The final rerun also passed the canonical-alias duplicate regression: lexical spellings containing a/../ segments cannot trigger redundant Keep both transfers.

A 64 MiB synthetic file was copied with byte-progress assertions and source/destination SHA-256 equality. Cancellation tests interrupt 16 MiB synthetic files both with and without an existing replacement target, preserve source hashes/existing contents and leave no owned temporary. No ACL/security policy was changed or administrator runtime requirement introduced.

## Native Windows observations

- 2026-11-27: real FileForge result selection, Ctrl+C and Explorer Ctrl+V copied two 41-byte synthetic files. Explorer showed both entries; SHA-256 matched and both original files remained. FileForge reported clipboard references only, not Explorer transfer completion. Local evidence: clipboard-explorer.json.
- 2026-11-30: real main-window Copy to folder action opened the new modal; pasted destination accepted. Configuration and completed preview left the destination absent (checked on disk). Copy files (2) then produced a Completed report: two files copied, one destination directory created, 82 bytes written, zero failures/skips/replacements. Both output SHA-256 values matched originals. Local evidence: native-manual-copy.json.
- Corrected native STA smoke executed a real 100-file copy in the bound transfer window, checked report/selection, and observed UI dispatcher timer ticks during execution. A separate 10,000-row synthetic preview verified bounded realized DataGrid containers and scrolling to the final row. These preview rows were structural fixtures; the separate disk scale tests below perform actual copies.
- The 2026-11-27 full-suite native run used actual 125% DPI: 55 dispatcher heartbeats, seven realized rows for 10,000 preview items, 100 real files copied. The final 2026-11-30 run repeated the smoke successfully at 125% DPI: 30 heartbeats, seven realized preview rows and 100 real files copied. Wider DPI/monitor/accessibility coverage remains pending. No display setting was changed.

## Controlled small-file measurements

Each scale uses fresh local temporary NTFS source/destination trees, default Single folder/Skip, one sequential copy, 39-byte synthetic text files and flushed destination temporaries. Timings include service scheduling/validation/planning or execution respectively, excluding fixture construction, post-copy SHA-256 checks and cleanup. Every copied file was hash-verified. No cold-cache control, statistical distribution, concurrent-workload isolation or cross-provider performance claim is made.

Recorded 2026-11-27 complete-suite observations:

| Files | Bytes | Plan (ms) | Copy (ms) | Hashes verified | Failures |
|---:|---:|---:|---:|---:|---:|
| 100 | 3,900 | 73.8277 | 943.5508 | 100 | 0 |
| 1,000 | 39,000 | 752.8364 | 10,588.4887 | 1,000 | 0 |
| 10,000 | 390,000 | 7,956.1097 | 116,662.9977 | 10,000 | 0 |

These small-file timings are material and not hidden. Per-file safety checks/flushes and machine workload affect them; there is no claimed equivalence to Explorer or the Phase 02 search UI baseline. Final 2026-11-30 complete-suite observations (canonical-deduplication revision):

| Files | Bytes | Plan (ms) | Copy (ms) | Hashes verified | Failures |
|---:|---:|---:|---:|---:|---:|
| 100 | 3,900 | 64.1424 | 424.7661 | 100 | 0 |
| 1,000 | 39,000 | 780.5100 | 5,933.2291 | 1,000 | 0 |
| 10,000 | 390,000 | 6,864.7818 | 49,511.4584 | 10,000 | 0 |

Raw retained measurement summaries: [phase03-transfer.json](benchmarks/phase03-transfer.json). Differences between dated runs are observations, not a controlled optimization claim. SHA-256 equality is a test assertion, not an added runtime full-content hash/backup guarantee.

## Unexecuted or limited validation

- Google Drive Desktop streaming/mirroring, cloud placeholders, OneDrive Files On-Demand and provider-triggered hydration/recall: **production prerequisites**, independent of search compatibility. Reparse/offline/recall-marked transfers are rejected; comprehensive provider behavior is not certified.
- Real ACL-denied trees, disk-full/quota transitions, disconnected UNC/SMB/removable destinations, ordinary long UNC paths, case-sensitive NTFS and unusual filesystems. Sharing failures are real local tests, not proof of all ACL/network cases.
- Per-provider replacement atomicity, power-loss behavior, forced process termination and hostile concurrent filesystem changes. Cleanup can fail after disconnect; its path is reported. Completed copies/replacements and created directories have no automatic rollback.
- Broader interactive Ask/Replace keyboard/mouse matrix, all accessibility tools, multiple monitors/DPI values and large-file progress at production workloads. Automated service and native smoke coverage do not substitute user acceptance.
- No metadata-complete backup guarantee: only data and file last-write time explicitly preserved; see TRANSFERS.md. No million-file transfer validation or performance guarantee.

## Reproduce and review

From the existing repository, dot-source scripts/Use-DotNet.ps1, build Release and run the complete solution tests as documented in DEVELOPMENT.md. The full suite includes native WPF windows and disk scale fixtures. For new metrics, set FILEFORGE_TRANSFER_METRICS to a local output prefix and FILEFORGE_TRANSFER_UI_METRICS to a local JSON path before the full suite. No real user dataset is needed.

Launch with scripts/Start-FileForge.ps1. Synthetic manual source is artifacts/phase03/manual/source; search 001 and use Copy files or Copy to folder. Choose a new destination or an explicit conflict policy for existing fixture outputs. The user must review the new transfer surfaces/workflows and approve v0.3.0 before a definitive tag. Phase 04 remains outside scope.
## Subsequent approval and local closure — 2026-11-30

The user explicitly approved the Phase 03 interface and copy workflows. Local commit/tag v0.3.0 is authorized. The approval does not claim execution of the outstanding provider, ACL, network, accessibility or other environmental matrix above. Phase 04 is separately authorized by its supplied specification; no remote publication is authorized.
