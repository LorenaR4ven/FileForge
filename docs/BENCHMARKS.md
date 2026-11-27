# Initial benchmarks — v0.1.0

Measured on 2026-11-27 with the benchmark harness included in this source tree, Release/net10.0, SDK 10.0.404, .NET runtime 10.0.15, Windows build 26200, x64, 16 logical processors. Dataset location: local Windows temporary directory. One measured operation per scenario; these are initial observations, not statistical benchmarks or release performance targets.

## Results

| Scenario | Files | Terms | Inspected entries | Search time | Dataset creation | Peak process working set | Accuracy | Errors |
|---|---:|---:|---:|---:|---:|---:|---|---:|
| Small | 1,000 | 10 | 1,010 | 11.4789 ms | 248.2238 ms | 34,320,384 bytes | passed | 0 |
| Daily | 10,000 | 100 | 10,100 | 86.9565 ms | 3,540.4012 ms | 57,090,048 bytes | passed | 0 |
| Large | 100,000 | 1,000 | 100,100 | 1,851.0841 ms | 24,324.6413 ms | 153,718,784 bytes | passed | 0 |
| Future stress | 1,000,000 | 5,000 | — | not executed | — | — | not measured | — |

All executed operations ended Completed, found every expected term and returned every file exactly once. Inspected entries include the generated directories. Raw JSON: [small](benchmarks/small.json), [daily](benchmarks/daily.json), [large](benchmarks/large.json).

The million-file scenario is prepared explicitly for future stress evaluation, but was not executed in this initial baseline. No estimate is presented as a measured result. No arbitrary speed threshold has been set. The current data does not justify introducing specialized matching algorithms or aggressive IO parallelism in Phase 01.

## Methodology and precision

Each zero-length file is named `{code:D6} - Product {index:D7}.dat`, with `code = index % termCount`, spread across up to 100 batch directories. Every term must match exactly `fileCount / termCount` files. ProductCode matching uses the default case/accent/recursion settings and a .dat extension filter. The harness verifies completed status, entry count, unique files, found terms, per-term counts, exactly one matched term per file and that term's ground-truth filename prefix. Thus both false positive and missing associations fail the run (exit 1). There is no document-content IO in the search.

Creation, process startup and cleanup are excluded from SearchMilliseconds. A nonrecursive scan warms runtime paths; it does not read the generated child files. Filesystem caches are naturally warm from fixture generation. Antivirus, hardware, filesystem/provider and concurrent system load can affect measurements. Peak working set includes fixture generation and the entire harness process, not just incremental search allocations. No cold-cache, network, cloud-provider, repeated-run distribution or UI latency claims are made.

## Reproduce

```powershell
. ./scripts/Use-DotNet.ps1
dotnet build FileForge.sln -c Release --no-restore -m:1
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- small
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- daily
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- large
# Optional future stress evaluation:
dotnet run --project benchmarks/FileForge.Benchmarks -c Release --no-build -- stress
```

The harness creates only its own random FileForge-bench-* temporary tree and checks its absolute parent/name before recursive cleanup in finally. Ctrl+C requests cancellation. All fixtures are synthetic; no personal/corporate datasets are scanned. O(entries × terms) comparisons and retention of the full matched report are material considerations for future million-file evaluation.
