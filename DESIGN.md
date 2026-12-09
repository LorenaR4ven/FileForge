# Desktop design — Phase 02 UX refinement

The approved direction for v0.2.0 is industrial, restrained and professional: graphite/steel surfaces, copper accents, silver text and Windows 11 conventions. The user approved the implemented interface and supplied branding for Phase 02 closure on 2026-11-27. This approval is separate from the technical/environmental validation below.

| Token | Value |
|---|---|
| Background / Graphite | #17191C |
| Surface / Steel | #24272B |
| Accent / Copper | #D59A62 |
| Primary text / Silver | #F0F0F0 |
| Secondary text | #A0A4AA |
| Border | #3B3D42 |
| Success | #83C6A1 |
| Error | #E3978D |

Palette.xaml holds semantic brushes, Segoe UI typography and spacing/radius tokens; Controls.xaml holds reusable input/action/focus/menu styles, Disclosure.xaml holds the expansion pattern, and ScrollBars.xaml provides dark vertical/horizontal scrolling. Icons.xaml supplies application-owned vector action geometries. ResultTemplates.xaml provides shared group/file row templates. No new dependency, visual framework, thumbnail loading, gradients or decorative shadows are used. Resource dictionaries prepare future theme replacement without implementing customization.

The main window retains native chrome, resizing/maximizing and Snap behavior. The header contains the icon/name, sidebar toggle and About icon only. About holds version/license/read-only information. The location bar has a folder glyph, full-width editable path and icon-only folder picker with Browse for folder tooltip. Default size: 1240×820 logical pixels; minimum: 860×580. The manifest retains PerMonitorV2 and asInvoker execution.

## Reusable interaction standards for this round

- DisclosureHeader has a minimum 36-DIP row, a 16-DIP right-side vector chevron and a full-width expansion ToggleButton with hover/pressed/focus feedback and a hand cursor. Selection, when available, is a separate sibling checkbox hit target at least 32 DIPs wide. Clicking the name toggles expansion only; clicking the checkbox changes selection only. Both are keyboard-focusable native button controls. DisclosureExpander reuses this pattern for file types, extension categories, advanced options, result extensions, diagnostics and unmatched-term regions. Result groups use the same header directly in the flat virtualized list.
- Category details display selected/total counts. Complete, partial and empty states remain distinct. File types starts compact with a filter icon and All file extensions or a selected count; chips remain removable outside the collapsed categories. Clear extensions appears only when selections exist.
- Action icons are vector geometries inside 36×36-DIP buttons (32 minimum for compact chips), normally rendered at 18 DIPs. Tooltips, accessible names and copper active/focus states are mandatory. Toolbar actions are grouped by small vertical separators; the two selection scopes remain explicit menu items rather than ambiguous combined behavior.
- TextBox, ComboBox, checkbox, segmented controls, menus and tooltips use graphite/steel surfaces with copper interaction states. Vertical and horizontal scrollbar templates use dark tracks and contrasting hoverable thumbs; no white track or decorative gradients are introduced.
- The sidebar collapses to a 48-DIP action rail while preserving its previous width and every input/selection. It reopens at the saved session width, bounded to 240–520 DIPs; GridSplitter resizing remains. Bulk text height is adjustable with a vertical grip, bounded to 100–600 DIPs. Layout changes do not mark search configuration dirty.
- Search is the copper primary action with a search icon. Cancel occupies that same fixed-height region only while an operation is active, including Cancelling; the collapsed rail retains the current Search/Cancel action. No inactive Cancel placeholder is shown.

Single Search defaults to Contains and List; Bulk Search defaults to Product code and Grouped. Inputs and per-mode match settings remain separate during the session. Compact counters omit zero duplicates/empty entries and omit the counter entirely for blank input. Matching explanations and technical reparse information are tooltips rather than permanent paragraphs. Advanced options are closed initially; regex timeout appears only in Regex, Exact extension handling only in Exact file-capable searches. Folder-only searches disable extensions without clearing them. An irrelevant regex text field cannot silently invalidate a literal search: non-Regex requests use the existing finite default timeout while retaining the user's Regex text for that mode.

Search options and post-search filters remain separate. Name filtering stays as a compact field; searched-term/outcome/type/extension filters are in a collapsible region. Its header indicates active advanced filters even when closed. Closing it never clears filters or selection. Totals use compact icon/value/label combinations; their tooltip contains counting context and the executed source/options/term summary. Configuration-changed warnings remain visible. Hidden selected counts appear only when nonzero; Ready does not display unused search counters.

Grouped results retain a flat virtualized sequence of headers and shared result rows, not nested item panels. Headers show total files/folders/items and a visible count only when it differs; missing/unresolved states remain explicit. Whole file rows support selection, Ctrl toggles, Shift ranges and independent checkboxes. Selection changes update shared state without resetting either result projection. Double-click remains an explicit open action, never a selection side effect. Native Extended DataGrid selection is retained for List.

File names have visual priority, comfortable 36-DIP minimum rows and truncation/full-path tooltips. Location displays the parent of the engine-provided relative path, or Root; internal operations retain the absolute path. Frozen cached vector images distinguish images, documents, sheets, archives, video, audio, folders, AI, PSD, INDD/IDML, CDR and other design/development/presentation formats, with a generic fallback. Classification uses extension/type metadata only. Native per-file icon extraction was deliberately avoided to prevent provider IO or hydration during rendering.

Keyboard: Enter in Single, Ctrl+Enter in Bulk, regular Enter/newline in Bulk, Ctrl+A only within the results work area (text editing keeps its native shortcuts), Space to toggle a focused grouped file, native Ctrl/Shift table selection, keyboard focus indicators and accessible control names/tooltips. Shell actions are explicit and never triggered by enumeration.

The refinement's complete suite passed, including expanded native WPF interaction/container tests at 100, 1,000 and 10,000 synthetic results, 900×620 resize and the actual 125% DPI environment. Compared with the previous baseline, measured load/switch times increased; the old run did not record DPI and the new layout realizes more rows. No performance equivalence or improvement is claimed. Follow-up Computer Use was again stopped by the physical Escape key before the refined states could be interactively inspected; no further Computer Use actions were taken. The user subsequently approved the interface and branding. The complete ten-state end-to-end interaction matrix, broader DPI/assistive-technology review and controlled assessment of the higher timings remain pending; visual approval does not count as execution of these checks. See docs/UX_REFINEMENT_VALIDATION.md.

## Supplied FileForge identity

The header, About and Windows application/window/taskbar icons now use the user-supplied SVG, centralized under src/FileForge.Desktop/Assets/Branding. Its original #FA6002 orange, black fill and path proportions are retained; they do not replace any graphite/copper UI token. The original SVG is preserved exactly; derived vector/icon resources reframe artwork that lies outside the source page viewBox. The header remains 20x20 DIPs and About places the same 20x20 mark beside its existing title. No other UI style or behavior was changed. See that folder's README for source fidelity and ICO resolutions.

## Phase 03 transfer surfaces

The approved main layout and branding are retained. Only two 36-DIP vector actions are added to the result toolbar/context menu: Copy files and Copy to folder; both require selection. Ctrl+C applies inside the results workspace, with the existing text-editing guard. Clipboard feedback uses the existing message area.

Copy to folder opens an owner-centered graphite/copper window (1020×740, minimum 820×600), with selection/hidden-selection summary, all-versus-visible scope, editable destination/native picker, organization and conflict choices, and Preview operation. The same virtualized table presents preview actions or final outcomes and filters. Configuration remains visible and editable until execution; edits invalidate the plan. Progress/current file and Cancel are transient. Open destination/Copy report/Close appear with the final report. A compact themed conflict window has explicit decisions and apply-to-remaining. New windows reuse the existing ICO and dark native caption. The user approved the Phase 03 interface and copy workflows on 2026-11-30. Environmental/accessibility validation remains separately tracked.

## Phase 04 integration/distribution

The main UI is preserved; only version 0.4.0 and focus/prefill behavior change. Existing Search Location, search input and message area handle --source/validation. No automatic query, extra permanent integration panel or redesigned result/transfer control is added.

The NSIS wizard has five simple English pages with the official ICO and uniformly exported vector logo. Per-user Explorer and Start Menu options default on; desktop shortcut defaults off. Existing installed options are retained on upgrades. The app/transfer windows keep graphite/copper styling unchanged. Actual wizard/menu/shortcut acceptance in the user's installed environment is pending.

## Phase 04 beta refinement — 0.4.0-preview.2

Approved graphite/copper, official SVG/ICO, existing Grouped/List, sidebar and toolbar are retained. Include/Exclude is a contextual switch over the existing categorized extension/chip editor, with a textual summary of both sets. Negative name chips and optional complete-parenthesis exclusion live in collapsible options; advanced patterns have a Text/Wildcard/Regex selector. The result panel is height-bounded and scrollable so results retain priority. The compact main Name contains remains and combines with advanced predicates.

A Show thumbnails toolbar toggle uses inherited WPF state without rebuilding the result projections. Realized rows use 64x64 contain framing; no crop/gallery. Local physical volumes decode on a worker at reduced size; virtualized/unknown/removable/network storage uses only existing Shell thumbnail cache, otherwise format icons. Two workers, cancellation/generation checks and an LRU limit prevent loading every match. Names, size/location and shared selection remain visible.

Quick Copy starts the existing destination window with original names/Skip and compact preparation, omitting the detailed row projection. Unchecking selects Copy & Organize with the existing detailed preview/policies. Both require a prepared service-issued plan and explicit Copy files. With active filters, visible selected is initially checked; all selected is an explicit choice. Clipboard has a separate explicit include-hidden option and remove-hidden-selection action. Success feedback uses the existing Success brush, errors retain Error.

## Extension filter clarification — 2026-12-01

The preview.2 Edit excluded extensions checkbox and mutable-role editor are replaced by fixed **Search these formats** / **Ignore these formats** sections in search configuration and visual result filters. Both show their own selected chips outside the collapsible categories. Only one category editor is expanded at once, retaining the compact layout. Header counts use compact numeric/All/None indicators so role titles remain readable in a narrow sidebar. Clear buttons share the chip row and describe their own scope.

Overlaps are highlighted textually in an Error-brush border, with an explicit **Stop ignoring these formats** action that removes only overlapping exclusions and retains unrelated ones (e.g. PSD). The effective summary states All formats, All except…, Will search…, or No file formats will match. Exclusion precedence and original report/selection semantics are unchanged. A duplicate legacy result-extension checklist was removed from the view. No palette, branding, result layout or matching-mode changes are included.
