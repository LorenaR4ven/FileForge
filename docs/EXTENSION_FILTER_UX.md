# Extension filter clarification — 0.4.0-preview.3

Date: 2026-12-01. Numeric file/update version: 0.4.0.3. Repository remains outside OneDrive. The reported screenshot selected PNG/JPG for both inclusion and exclusion; the existing exclusion-wins rule correctly produced no image matches, but the checkbox-driven editor hid the contradiction.

## Changes

- Fixed **Search these formats** and **Ignore these formats** sections, each retaining its own chips and clear action while collapsed. One category editor opens at a time; presentation changes do not change options.
- Empty inclusion means all formats; empty exclusion means no ignored formats. Header All/None/count indicators, hints and an effective-format summary clarify this.
- Explicit conflict warning identifies overlapping extensions. **Stop ignoring these formats** removes only overlap from Ignore, retaining other exclusions such as PSD. The precedence rule is preserved; no automatic correction or silent rule change.
- Same presentation in Search Options and Filter results; removed the extra legacy result-extension checklist from the view. Post-search changes retain original results/selection, do not rescan, and keep existing visible-selection copy safeguards.
- No Core/Infrastructure implementation, identity visual, dependency, persistence or Phase 05 change.

## Validation

Release build: eight projects, zero warnings/errors. Complete Desktop suite: **109 passed, zero failed/skipped**. Core Unit suite: **64 passed, zero failed/skipped**. Current total executed: **173 passed**, without adding historical or repeated runs. The previous complete-suite baseline is retained separately; Integration/transfer scale benchmarks were not rerun for this presentation-only fix.

Five new Desktop regressions cover fixed roles/empty semantics, expansion without query changes, the exact PNG/JPG overlap, custom extensions/chips, selective resolution retaining PSD and result filtering without a scan or selection loss. The existing native STA smoke now exercises real accordion/resolve-button automation, checks bindings and retains 100/1k/10k Grouped/List virtualization and synthetic copy coverage. Conflict and resolved renders were visually inspected at 300-DIP control width.

Logs/TRX: artifacts/extension-ux/build.log, verified-tests and unit-tests. Review images: artifacts/extension-ux/extension-conflict.png and extension-resolved.png. Existing Google Drive/OneDrive, actual installation/update/uninstall/background menus, cold/remote performance, signing and wider accessibility/DPI production checks remain open.

## Apply and review

Use the new local preview.3 installer with the application closed, over the detected existing location; manual uninstall is not required for a normal owned installation. The update is generated for review, not installed automatically. In both filter locations, select PNG/JPG under Search and the same formats plus PSD under Ignore: confirm the warning, then click Stop ignoring these formats. PNG/JPG remain searchable and PSD remains ignored. Clear Search to search all formats except those still ignored.

No commit/tag/push or installation in the real profile was performed. No corporate content was read, hydrated or copied in this task.

## Distribution verification

The preview.3 portable ZIP and NSIS installer were generated in `artifacts/distribution/v0.4.0-preview.3/win-x64`. All 409 payload hashes passed. Portable startup with a missing DOTNET_ROOT loaded its own runtime, preserved the synthetic Unicode source and exited 0. Installer metadata is user/asInvoker and unsigned. The installer was not executed; no real Registry writes or installed-profile update occurred. Full sizes/hashes and verification: docs/benchmarks/phase04-extension-ux.json. The official SVG SHA-256 remains unchanged.

## User acceptance — 2026-12-09

The user confirmed that the latest version was the filter update and that she tested and approves it. The preview.3 extension-filter UX is accepted. This records reported practical acceptance of that interface, without asserting execution of the wider provider, Explorer, upgrade/uninstall, performance or production matrix. No code, package or version was changed and no build/tests were rerun for this documentation-only record. Phase 04 general validations remain open; no definitive tag, commit, remote publication or Phase 05 was performed.
