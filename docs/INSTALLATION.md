# FileForge distribution and Explorer integration

**Current stable release: v1.0.0**, authorized on 2026-12-09. Download the installer/portable ZIP from [GitHub Releases](https://github.com/LorenaR4ven/FileForge/releases/tag/v1.0.0). The current local build root is artifacts/distribution/v1.0.0/win-x64. See [stable release validation](RELEASE_1.0.0.md). The preview sections below are historical; the existing install/update/uninstall procedures remain applicable.

**Current beta:** 0.4.0-preview.2 (numeric update version 0.4.0.2). Packages and current validation: [beta report](PHASE04_BETA_VALIDATION.md). Update over the detected 0.4.0 installation; manual uninstall is not required. Development did not install the update.

The sizes/hashes below document the previous preview, not preview.2.

Phase 03 was practically/visually approved and closed at local tag v0.3.0, commit 0a1cbd7. This new preview adds startup integration and distribution; it does not change search/copy semantics. No installer was installed/uninstalled in the real user profile during development.

## End-user packages

The local output directory is `artifacts/distribution/v0.4.0-preview/win-x64`:

- `FileForge-0.4.0-preview-win-x64-setup.exe`: 127,385,084 bytes (121.48 MiB).
- `FileForge-0.4.0-preview-win-x64-portable.zip`: 65,484,919 bytes (62.45 MiB).
- `portable/`: 410 files, 147,153,593 bytes (140.34 MiB), including licenses and the package manifest.

Windows x64 is the initial target. The app includes .NET/Core and Windows Desktop runtimes 10.0.15; no SDK or separately installed .NET runtime is required by this self-contained package. The WPF app is neither trimmed nor single-file. A separate setup helper is self-contained/single-file for embedding in NSIS and is not a desktop search component. The helper can use normal .NET temporary extraction caches; arbitrary temp folders are not cleaned by the product uninstaller.

The installer is **unsigned**. Windows/SmartScreen or organizational controls may warn or block it. No signing certificate/publisher was invented; installed-app metadata intentionally omits Publisher. No security protection was disabled or bypassed. Clean-machine/organizational policy behavior remains unvalidated.

For portable use, extract the ZIP into a dedicated accessible directory and launch `FileForge.Desktop.exe`. Keep the full extracted directory together. Portable execution does not register Explorer commands, installed-app metadata or shortcuts. To remove a portable copy, handle only the extracted application files; keep personal files separately.

## Install, update and uninstall

Run the installer as the normal user only when installation in that Windows profile is explicitly authorized. The wizard has Welcome, location, options, progress and completion pages. Default location: `%LOCALAPPDATA%\Programs\FileForge`; a dedicated accessible custom subdirectory is allowed. System/profile roots, the development repository and reparse/offline installation paths are rejected.

Defaults: Explorer integration on; Start Menu shortcut on; desktop shortcut off. No Windows startup service/task, automatic updater or file association is installed. The official logo/ICO are used. Shortcuts have no dependency on the installer's temporary working directory. Installed-app information and the two classic verbs are per-user only.

Run a newer installer to update the same detected location, or the same version to reinstall. Existing version/location/options are detected; downgrades and silently changing a registered installation to another location are refused. Close the installed app when prompted and retry; setup never terminates it or Explorer. Development/portable instances elsewhere are not automatically closed. Personal settings outside the package are not touched. A modified owned file that would be overwritten causes a safe failure rather than silent replacement.

Use Windows Installed apps → FileForge → Uninstall, or the installed `Uninstall.exe`. The uninstaller checks its location and ownership manifest. Only listed files whose SHA-256 still matches are removed; modified/unknown files remain. Only installer-created empty directories are eligible for removal. No recursive deletion of a custom installation tree is performed. Shortcuts/Registry resources must belong to the exact FileForge identity/location. Unknown values/subkeys or another application's ownership block changes. Missing/tampered ownership records do not authorize cleanup; do not manually remove the manifest to repair an installation.

Updates back up owned resources before replacement and attempt rollback on failure. External changes, access denial, disk failure or process termination can prevent complete rollback; failures are reported and never presented as success. Uninstall can be incomplete after an IO failure and should be reviewed/retried; unknown/modified files are deliberately retained. This is not a filesystem transaction or a security boundary against a malicious same-user process.

## Classic Explorer menu and startup

Optional **Search with FileForge** applies only to a selected folder and a folder's background. On Windows 11, look under **Show more options** (the classic menu); the modern COM/MSIX menu is not implemented or forced globally. No file-type wildcard verb or multi-source selection is registered.

Registration is restricted to these exclusive HKCU keys:

- `Software\Classes\Directory\shell\FileForge`
- `Software\Classes\Directory\Background\shell\FileForge`
- `Software\Microsoft\Windows\CurrentVersion\Uninstall\FileForge`

The installed executable is quoted and receives `--source` with `%1\.` or `%V\.` as one quoted argument. The dot suffix keeps a trailing drive-root backslash from escaping the closing quote, then .NET normalizes the path. The Shell launches an independent executable, with no FileForge DLL loaded into Explorer, no single-instance IPC and no automatic Explorer restart.

Startup with `--source` fills Search Location and focuses the search input, without starting a search or changing the folder. Unicode, spaces, local/external paths and UNC strings are supported. Invalid/unknown arguments or unavailable folders show a message while keeping the app usable. Source metadata validation runs off-dispatcher; existing reparse/provider search limitations remain. The user can edit the location and starts Search explicitly.

Real invocation through both registered menu contexts and subsequent searches/transfers remains pending; synthetic argument/control tests do not certify the real Explorer/profile flow.

## Reproduce the packages

Tested toolchain: Windows x64, .NET SDK 10.0.404, .NET runtime packs 10.0.15, NSIS 3.13. Runtime publication is explicitly pinned to 10.0.15. The source's normal compatible SDK policy remains; use the tested toolchain when comparing builds. Archives/PE timestamps can differ; byte-for-byte reproducibility across arbitrary machines is not claimed.

From the existing repository, run `scripts/Publish-FileForge.ps1`, then `scripts/Build-Installer.ps1`, then `scripts/Verify-Distribution.ps1` in PowerShell. The first publishes the self-contained app, licenses, relative SHA-256 payload manifest and ZIP. The second obtains the pinned portable compiler under ignored `.tools`, publishes the setup helper, exports the existing WPF logo to installer BMPs and compiles NSIS. The third checks package hashes, execution level/signing and a temporary synthetic portable launch with its own local CoreCLR.

The NSIS archive is pinned by SHA-256 `BA63DFFC4410EE89193E1CB5A41989991BD77C61068DA17E3156D136B7B0B3D8`; unexpected downloads are rejected. Original/vector branding is unchanged. Compiler, caches, packages and generated artifacts are never source files. Publish refuses to overwrite a nonempty output tree: preserve/rename an old generated output before reproducing it. Publication uses separate intermediate directories and ignored packaging lockfiles so single-file build tooling does not pollute Core's normal dependency graph.

Scripts download only build dependencies; the installed app contains no automatic internet updater. Nothing is published remotely. Actual results/pending environments: [Phase 04 validation](PHASE04_VALIDATION.md).