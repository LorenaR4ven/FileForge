# FileForge 1.0.0 — stable release

Release authorization and scope acceptance: 2026-12-09. The user tested/approved the preview.3 extension-filter interface, then removed Phase 05 as unnecessary, accepted Phase 06 and explicitly requested the stable GitHub publication. This closes the agreed scope without implementing optional history, presets, favorites or CSV workflows. The delivered search/copy behavior is the approved preview.3 implementation; only release metadata, documentation and Windows numeric-version handling changed.

## Release checks

- Windows Release solution build: eight projects, zero warnings/errors.
- Complete suite: **296 passed, zero failed, one skipped** (64 Core Unit, 123 Integration, 109 Desktop). The skip is directory-symlink creation unavailable without privilege/developer mode. It is retained, not reported as passed.
- Added a synthetic preview.3 (0.4.0.3) → stable (1.0.0) upgrade/uninstall regression preserving personal files. Existing startup/native argument parsing, filters, virtualized Grouped/List, thumbnail cancellation/cache, transfer integrity/conflicts/cancellation and installer ownership tests remain passing.
- Normal project lockfiles updated for 1.0.0; no new application dependency. Existing runtime/tool license notices remain shipped.
- Installer numeric PE version uses four components (1.0.0.0), while product/update/About/package label is 1.0.0. The installed preview version compares lower and can update normally. Informational metadata uses the stable label without embedding an unrelated pre-release source revision.
- Candidate source scan found no credential-pattern hits or ignored build/cache/private files destined for Git. Binaries are release assets, not source-tree commits.

Build/test logs and TRX are retained locally under artifacts/stable-1.0.0. Package hashes, size/manifest/startup verification and release receipts are recorded in docs/benchmarks/release-1.0.0.json and the GitHub Release checksum asset. No installer was run in the real user profile during this release task.

## Known limitations retained

User acceptance is not evidence of environmental checks that were not executed. The following remain documented limitations of the stable scope:

- Real Google Drive Desktop/OneDrive/virtualized-provider completeness, online/offline transitions, authorized hydration/copies, cached thumbnail availability and provider replacement/publication behavior. Synthetic tag/offline tests do not establish real provider compatibility.
- Actual installed Explorer contexts, real update/reinstall/uninstall/shortcut lifecycle beyond the user's reported application use; broad ACL/quota/disk-full, disconnected UNC/SMB/removable media, long paths, case-sensitive NTFS and power-loss behavior.
- Small-file throughput is still slower than basic unflushed copy controls. Existing benchmarks are warm-cache local samples; no new cold-cache/Explorer/IFileOperation/cloud throughput claim is made.
- Unsigned installer, organizational/SmartScreen policy and clean-machine acceptance; wider DPI/accessibility/full interactive matrix. No signing identity or certificate is invented and no system protection is disabled.
- Blocked native filesystem/provider calls can delay cancellation. Completed copies/replacements and created directories remain after cancellation. Source size/time checks are not a filesystem snapshot or a defense against adversarial path replacement.

Historical evidence remains in PHASE04_BETA_VALIDATION.md and EXTENSION_FILTER_UX.md; historical no-publication restrictions were superseded only by the explicit 2026-12-09 stable-release request. Future code changes/publications still require task authorization.

## Distribution and update

Stable release: https://github.com/LorenaR4ven/FileForge/releases/tag/v1.0.0

Assets: FileForge-1.0.0-win-x64-setup.exe, FileForge-1.0.0-win-x64-portable.zip, SHA256SUMS.txt and NSIS-COPYING.txt. Packages include .NET/Core and Windows Desktop runtimes plus license notices; no separate SDK/runtime is required for end users. The source build requires Windows/.NET 10 SDK.

Close FileForge, run the installer as the normal user and retain the detected existing location/options. Manual uninstall is not required for a normal owned installation. Modified/unowned resources cause a safe failure for review. Portable execution does not register integration; keep the extracted directory together. Original source files are never moved, renamed or deleted by FileForge.
