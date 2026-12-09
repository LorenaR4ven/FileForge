**Historical first-preview evidence.** Current beta corrections, artifacts and pending practical validation are recorded in [PHASE04_BETA_VALIDATION.md](PHASE04_BETA_VALIDATION.md).

# Phase 04 validation — 2026-11-30

Baseline v0.3.0 was explicitly approved by the user and closed locally at commit 0a1cbd7 / annotated tag v0.3.0. This approval does not certify unexecuted Phase 03 environments. Current implementation: v0.4.0 preview, pending practical installation/Explorer acceptance; no definitive v0.4.0 tag, remote push or Phase 05 work.

## Final build and complete tests

Release solution build: **eight projects, zero warnings and zero errors**. SetupHost is a real installer component; no empty future-phase project was added. Source matching/traversal, transfer execution and official branding files are unchanged from v0.3.0. The original WPF smoke's version assertion was updated to 0.4.0 and its startup focus/prefill checks were expanded.

| Suite | Passed | Failed | Skipped | Total |
|---|---:|---:|---:|---:|
| UnitTests | 44 | 0 | 0 | 44 |
| IntegrationTests | 105 | 0 | 1 | 106 |
| Desktop.Tests, including native WPF smoke | 96 | 0 | 0 | 96 |
| Total | **245** | **0** | **1** | **246** |

All 203 earlier passing cases remain, with 42 added cases. The sole skip is unchanged directory-symlink creation denied by Windows; no privilege/security setting was changed. Build/full-test exit codes: 0. Raw local evidence is in ignored artifacts/phase04/release-build.log and artifacts/phase04/final-tests. The full unfiltered suite also reran prior search, transfer/hash/cancellation and 100/1,000/10,000-file cases.

New automated coverage: no-argument startup; spaces/Unicode/local/external/UNC source strings; malformed/unknown arguments; unavailable source; no automatic engine invocation; editable source; slow startup-validation races; correct input focus in a real STA WPF window; safe static command construction and actual Windows CommandLineToArgvW splitting for selected/background contexts and drive roots. UNC/synced strings are parsing tests, not live provider verification.

Deployment tests use real synthetic temporary files and an in-memory Registry store/environment. They cover install/reinstall/version upgrade, option changes, existing-location/downgrade checks, running-app closure requests without termination, modified/unowned/preexisting files, profile data preservation, obsolete-resource handling, forged/traversal manifests, repository/protected/reserved paths, foreign Registry values, rollback after injected Registry failure, real sharing-denied update/uninstall failures, Unicode custom locations and exclusive cleanup. Ordinary tests never invoke the real HKCU write backend or install into the user profile.

## Package and portable verification

NSIS 3.13 compiled the final installer/uninstaller with **zero compiler warnings/errors**. Five installation pages and two uninstallation pages were generated. The manifest extracted from the PE declares **asInvoker**, matching RequestExecutionLevel user. The certificate table is empty: the installer is unsigned, not represented as certified/trusted.

[Distribution evidence](benchmarks/phase04-distribution.json) records final sizes/hashes. Portable tree: 410 files / 147,153,593 bytes; ZIP: 65,484,919 bytes; installer: 127,385,084 bytes. The payload's 409 file hashes all matched. The portable runtime config declares included Microsoft.NETCore.App and Microsoft.WindowsDesktop.App 10.0.15; no WPF trimming or single-file packing is used.

A temporary synthetic Unicode/spaces source was passed to the published portable EXE with DOTNET_ROOT pointing to a nonexistent folder and multilevel lookup disabled. A real window appeared, its CoreCLR module came from portable/coreclr.dll, the source remained unchanged, and the process closed normally with exit code 0. This proves local-runtime loading in this environment, not every clean-machine/OS prerequisite. No installation or real Registry writes were performed by this probe. Script: scripts/Verify-Distribution.ps1; local report: distribution verification.json.

A separate tiny NSIS fixture created a real .lnk only inside its own temporary directory, with /NoWorkingDir and an intentionally nonexistent future target. The link was created, the target stayed absent and the final harness exit was 0. No Start Menu/Desktop/profile shortcut or app registration was created. This validates shortcut-template mechanics, not end-to-end installed shortcut launching.

The official WPF vector was exported to centered installer bitmaps and visually inspected; colors/geometry/proportions remain intact. Executable/menu/wizard icons reference the existing official ICO. No main-window redesign occurred.

## Corrected intermediate failures

- The initial publish attempt disabled lockfile generation despite existing lockfiles; it failed before producing a valid package. Normal locking was restored and packaging lockfiles/intermediates were isolated. A build attempted while an earlier restore was active temporarily lacked Toolkit references; a complete restore and subsequent builds/tests passed.
- An added trailing-dot installation-name test initially failed because Path.GetFullPath normalized the input before validation. Literal components are now checked before normalization; the regression passes in the final complete suite.
- The first NSIS generation warned that a standard copyright metadata field was absent; the final generation supplies a truthful license reference and has no NSIS warnings. An informational SDK cache IO notice occurred in an intermediate publication; output generation/hash checks succeeded and the final installer rebuild had no such notice.
- The first standalone shortcut harness used an early Quit and returned 2 although its link was created. The harness termination was corrected; the final isolated probe returned 0. This was not execution of the product installer.

No failed intermediate run is counted as final passing evidence.

## Explicitly unexecuted practical matrix

No permission was granted to install/uninstall a FileForge version in the real user profile, so these remain **pending**:

- Actual per-user installation/permissions on a clean Windows environment; native Start Menu and optional desktop shortcut launch.
- Explorer selected-folder and background menu invocation, automatic source prefill from the actual Shell, and explicit search/copy after that invocation.
- Actual installed reinstalls/upgrades while the app is open, recorded Windows Installed apps metadata and uninstallation of the NSIS-installed product.
- Physical removal of registered context keys/shortcuts and preservation of real profile data through that complete installer flow. Synthetic ownership tests do not replace this validation.
- SmartScreen/organizational policy responses for an unsigned installer; no barrier was bypassed. No Explorer restart, HKLM write, global classic-menu policy, file-association change, service/task or startup entry was performed.
- Live UNC/removable/offline drives, cloud/redirection installation paths, reparse/placeholder providers, long paths, disk-full/backup-space/power-loss and adversarial concurrent mutations. GUI responsiveness/focus at all DPI values, monitors and accessibility configurations also remains pending.

All earlier roadmap limitations remain. Google Drive Desktop/OneDrive/virtualized search and transfer compatibility still require separate production validation; parsing a synchronized path or having a successful ordinary NTFS install proves no provider compatibility. No cross-provider atomicity/rollback guarantee is claimed.

User action: authorize or perform the real installer/Explorer/update/uninstall matrix (preferably an isolated Windows VM), review the new integration/distribution and approve v0.4.0 before a definitive tag. The installer and portable package are ready for that review, not claimed production-certified.