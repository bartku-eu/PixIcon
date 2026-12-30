# Project.md — Pixicon Application Specification

> Universal working rules: `AGENTS.md` (this repo) and `/workspace/Projects/Agents Workflow/AGENTS.md`.
> Release rules: `Release.md` and `/workspace/Projects/Agents Workflow/Release.md`.
> File layout: `Structure.md` and `/workspace/Projects/Agents Workflow/Structure.md`.
> Visual standards: `Design.md` and `/workspace/Projects/Agents Workflow/Design.md`.
> GitHub rules: `Github.md` and `/workspace/Projects/Agents Workflow/Github.md`.

## 1. Application identity

- **Application name:** Pixicon
- **Working name / codename:** Pixicon
- **Short description:** Desktop image-to-icon converter.
- **One-sentence purpose:** Convert images into multi-size ICO and PNG icon packages.
- **Problem being solved:** Need a compact, predictable tool to generate complete icon
  packages from single images, multiple files or whole folders.
- **Target users:** Developers and designers needing application/file icons.
- **Owner's intended use:** Local desktop utility.
- **Build identity:** Phase RC with a unique per-build `YYMMDDNNN` Build ID stored in
  tracked `build-state.json` (displayed as `RC · Build <BuildID>`). First RTM is
  `1.0.0` when approved; no semantic pre-release version is used.
- **Branding/logo supplied:** Yes — violet primary accent with warm yellow surfaces;
  custom Pixicon icon (`assets/icons/icon.png`, `src/Pixicon.Desktop/pixicon.ico`).
- **Reference applications/products:** Promptly (layout inspiration).

## 2. Scope and goals

### 2.1 Main goals
- Convert supported images to ICO and/or PNG at selected sizes.
- Produce complete, multi-size icon packages from folders.
- Provide a compact, DPI-aware Windows UI with custom window chrome.

### 2.2 Must-have features
1. Single image conversion with save dialog (ICO/PNG).
2. Multi-file and folder batch conversion with queue, thumbnails and status.
3. Per-size format selection (ICO / ICO+PNG / PNG) in a size editor modal.
4. Multi-entry ICO (one file, multiple sizes) + PNG per size.
5. Package output: `source/`, plus `ico/` when ICO sizes are selected (with per-size ICO copies) and `png/` when PNG sizes are selected; no `report.txt`.
6. Settings: theme (Light/Dark/System), language (PL/EN), ICO sizes, PNG sizes,
   preserve alpha, trim transparent margins.
7. Size presets: Windows app, Web favicon, ICO only, PNG only, All sizes, Custom.
8. Sidebar summary of selected sizes and a 3-column size editor grid with identical chips.
9. Generated-size preview modal (size/format cards, Checker/Light/Dark background).
10. Transparent-margin trimming shared by single, batch, package and preview paths.
11. Ctrl+V clipboard image load (single preview or batch queue append).
12. Custom window chrome, localization, accessibility basics.

### 2.3 Should-have features
1. Compact layout for Windows 11 desktop and Surface Go 2 at 150% scaling.
2. Headless screenshot and layout harness for visual verification.

### 2.4 Later / out of scope
- Installers, auto-update, cloud sync, code signing.
- Linux/macOS builds, CI matrix entries, packages and platform acceptance.
  Linux is deferred to a possible post-RTM update and remains only a headless
  development/verification host.
- Custom user-defined presets, skip-existing prompts, CLI, web favicon packaging,
  padding/fit options, GIF/TIFF frame selection, full CI redesign.
- Additional languages beyond PL/EN.

### 2.5 Success definition
A user can select images/folders, choose a preset or custom sizes, preview the
generated sizes, optionally trim empty margins, paste from the clipboard, and
export complete icon packages that open correctly in Windows and other tools.

## 3. Users and workflows

### Workflow 1 — Single image
- **Starting point:** empty preview / drop area.
- **User actions:** choose/drop an image or press Ctrl+V; select a preset or
  individual ICO/PNG sizes; optionally open "Preview sizes" and switch its
  background; optionally save/remove or replace the image; click Save.
- **Application response:** preview shown; preview-size modal renders every selected
  size with current alpha/trim settings; single ICO or PNG saved, or package folder
  created for mixed/multi output.
- **Success result:** icon file(s) written; status message.
- **Error cases:** unsupported format, decode failure, no selected sizes, save failure,
  clipboard contains no image, clipboard write failure.
- **Clipboard lifecycle:** Ctrl+V saves a temporary PNG; loading a new image,
  removing, clearing or closing deletes the previous temporary copy.

### Workflow 2 — Folder batch
- **Starting point:** empty preview.
- **User actions:** choose/drop a folder; select sizes/preset; click Export package;
  choose destination folder; option to Ctrl+V append clipboard images to the queue
  or remove selected items / clear queue.
- **Application response:** queue with thumbnails; export progress; per-file status.
- **Success result:** package folder with `source/` and only the selected format folders (`ico/`, `png/`); no `report.txt`.
- **Error cases:** empty folder, decode failure on one file (others continue),
  cancellation, insufficient disk space.

### Workflow 3 — Settings
- **Starting point:** settings window opened from the sidebar gear.
- **User actions:** change theme/language; toggle trim transparent margins; save/cancel.
- **Application response:** theme/language apply on Save; trim preference persists on
  change; Cancel restores pending theme/language.
- **Success result:** settings stored in `%APPDATA%/Pixicon/settings.json`.

## 4. Functional specification

### Module: image loading
- **Purpose:** Load single images, multiple files, folders or clipboard images into
  preview/queue.
- **Inputs:** file paths, folder paths, drag-and-drop, clipboard bitmap via Ctrl+V.
- **Outputs:** preview bitmap, queue items, temporary clipboard PNG.
- **Rules:** supported extensions: png, jpg, jpeg, webp, bmp, gif, tif, tiff.
  Folder scan is non-recursive. Duplicate paths deduplicated.
  Clipboard files use `pasted-YYYYMMDD-HHmmss.png` (with numeric suffix on collision)
  under the system temp folder `Pixicon/clipboard`.
- **Failure handling:** unsupported format message; folder read errors reported;
  non-image clipboard shows `status.clipboardEmpty`; clipboard save failure shows
  `status.clipboardFailed`; temporary files are best-effort deleted.

### Module: size presets and size editor
- **Presets:**
  - `windows-app`: ICO 16, 24, 32, 48, 64, 128, 256; PNG 16, 24, 32, 48, 64, 128, 256, 512.
  - `web-favicon`: ICO 16, 32, 48; PNG 16, 32, 48, 64, 128, 256, 512.
  - `ico-only`: all seven ICO sizes; no PNG.
  - `png-only`: no ICO; all nine PNG sizes up to 1024.
  - `all-sizes`: all seven ICO sizes and all nine PNG sizes (up to 1024).
- **Rules:** the preset is resolved from stored sizes on startup; manual size edits
  in the size editor switch the selector to Custom on Save; choosing Custom itself
  changes nothing. The selector label is `Preset` so it does not truncate preset
  names in the sidebar dropdown.
- **Sidebar summary:** after the preset selector, a `Selected output sizes` card
  shows the selected ICO and PNG sizes (or `None`) and an `Edit sizes...` button
  opens the size editor modal. The sidebar no longer contains inline size grids.
- **Size editor modal (`SizeEditorWindow`):** 500×446 DIP; `ICO` / `PNG` tabs with
  selected counts, an `All` button for the active format, and a 3-column
  `CenteredGridPanel` (54 DIP chip height). The ICO tab lists only the seven sizes
  valid for ICO (16–256 px: 3+3+1 with the last row centered); the PNG tab lists
  all nine sizes (3×3). Clicking a chip toggles that size in the active format;
  chips show their current format badge (`ICO`, `PNG`, `ICO + PNG`) and sizes
  selected only in the other format use the soft accent style. Selections in the
  hidden format are preserved when switching tabs. Changes are a draft until
  `Save sizes`; `Cancel` or the close button discards them. Saving applies the
  selected sizes, persists preferences and resolves the preset (Custom or matching
  built-in).

### Module: rendering
- **Purpose:** Render source to each requested size.
- **Rules:** preserve aspect ratio; center on square canvas; transparent or white
  background based on alpha setting; Mitchell resampling for large downscale.
- **Trim transparent margins:** when enabled, compute the non-zero-alpha bounds once
  per source (`alpha > 0`); render from those bounds. Fully transparent images have
  no bounds and stay a no-op; opaque images have no transparent margin and stay
  unchanged. `PreserveAlpha=false` trims the source bounds then composites onto white.
- **Validation:** sizes 16–1024; ICO sizes capped at 256.

### Module: generated-size preview
- **Purpose:** Show exactly how each selected size will render.
- **Inputs:** preview source path (single image or selected batch item), selected ICO
  and PNG sizes, current preserve-alpha and trim settings.
- **Rules:** modal `SizePreviewWindow`; renders asynchronously on a background task;
  grid cards show rendered icon, size label and format (`ICO`, `PNG`, `ICO + PNG`);
  background options Checker, Light, Dark apply to every card; bitmaps disposed when
  the window closes; button enabled only with a source image, selected sizes and not
  exporting; error/empty states shown in the window.

### Module: export
- **Purpose:** Write ICO (multi-entry) and PNG files.
- **Rules:** ICO contains all selected ICO sizes (≤256) in largest-first order; PNG
  payloads with full alpha for ICO entries; PNG files per PNG sizes; package layout
  `source/` plus `ico/` and/or `png/` only when those formats are selected, with
  per-size ICO files inside `ico/`; no empty format folders and no `report.txt`;
  trim setting applied to single export, batch/package and preview paths.
- **Failure handling:** per-file isolation in batch; cancellation.

### Module: preferences
- **Purpose:** Persist user settings.
- **Storage:** `%APPDATA%/Pixicon/settings.json` (JSON, indented).
- **Fields:** theme, language, split `IcoSizes`/`PngSizes`, `PreserveAlpha`,
  `TrimTransparentMargins` (default `false`), legacy compatibility fields.
- **Migration:** legacy `IconSize`, `ExportIco`/`ExportPng`, `SizeFormats` → `IcoSizes`/`PngSizes`.

### 4.1 Global behaviour
- Startup: load preferences, resolve preset from sizes, apply theme, build size choices.
- Shutdown: save preferences on change; dispose preview/queue bitmaps; delete temp files.
- Background tasks: thumbnail loading, generated-size rendering, export on background thread.
- Offline: fully offline; no network.
- Recovery: corrupt preferences fall back to defaults.

## 5. UI and visual specification

### 5.1 Overall UI direction
- **Visual identity:** violet primary accent with warm yellow surfaces (light);
  deep violet workspace with yellow accents (dark).
- **Density:** compact.
- **Initial window size:** 1020 × 600 DIP.
- **Minimum window size:** 800 × 580 DIP.
- **Sidebar scrolling:** none; the vertical scrollbar is disabled and the minimum
  window height keeps all sidebar controls visible (including wrapped status
  messages and Polish labels). Enlarging the window only adds free space.
- **Special DPI:** designed for 150% scaling; uses DIP units.
- **Borderless resize:** transparent hit zones cover 8 DIP edges and 14×14 DIP
  corners with resize cursors (`SizeWestEast`, `SizeNorthSouth`, corner arrows);
  zones are hidden while maximized.

### 5.2 Navigation model
- Single window with sidebar (settings) and preview area.
- Settings open in a separate modal window.
- Generated-size preview opens in a separate modal window.
- Size editor opens in a separate modal window from the sidebar.
- Batch queue panel on the right in batch mode.

### 5.3 Views
- **Main window:** unified title bar (logo + app name on the left; settings gear
  and window controls on the right), left sidebar card (preset, selected-sizes
  summary, Edit sizes button, icon preview block and button, alpha, save/export
  footer), center preview, right batch queue card in batch mode.
- **Settings window:** theme, language, trim transparent margins, about.
- **Size editor window:** heading/subtitle, ICO/PNG tabs, All button, size chips
  with format badges (ICO tab lists its seven valid sizes; PNG tab lists all nine),
  Cancel/Save sizes.
- **Size preview window:** title/subtitle, background selector, size cards, loading/
  empty/error states.
- **States:** loading, empty, preview, batch, export progress.

### 5.4 Project-specific design exceptions
- Title bar height 36 DIP (standard 40) — unified with the app background; it
  contains the 24×24 logo and app name on the left, and (right) the settings gear
  followed by minimize/maximize/close, all 36×36 DIP. Dialog title bars remain
  42 DIP with 36×36 close buttons.
- Minimum window 800×580 (standard 640×420) — compact utility whose sidebar card
  fits without scrolling at the minimum height.
- Page padding 14/4 (standard 20/16) — compact sidebar content.
- Left sidebar card and right batch queue card are both 236 DIP wide; main content
  side margins are 10 DIP, bottom margin 10 DIP, and the top gap below the title
  bar is 2 DIP. No separate 244 DIP sidebar column or sidebar background strip.
- Window frames use an 8 DIP corner radius for the main window and dialogs, with
  7 DIP content clipping (and matching native region). Preview/drop panels stay
  at 9 DIP; buttons/chips keep 7–8 DIP.
- Cards use a 10 DIP corner radius and unified 16/12 DIP padding across the left
  sidebar card, right queue card, settings About card and preview cards; nested
  sidebar summary/preview blocks use a lighter 8 DIP panel style with 10 DIP padding.
- The empty-state drop panel shares the card margins: 2 DIP below the title bar,
  10 DIP bottom margin, 10 DIP side margins and a 10 DIP gap from the sidebar card.
- Trim checkbox is in Settings rather than the sidebar because the sidebar
  overflowed when the trim row was added; moving it was the approved fallback.

## 6. Data, storage and integrations

- **Data stored locally:** preferences and temporary clipboard PNGs only.
- **Storage technology:** JSON file; temporary PNG images.
- **Data location:** `%APPDATA%/Pixicon/settings.json`; temp folder `Pixicon/clipboard`.
- **Import/export:** image files, clipboard bitmap in; ICO/PNG out.
- **Network:** none.
- **Authentication:** none.
- **Secrets:** none.

## 7. Settings and localization

- **Required settings:** theme, language, ICO sizes, PNG sizes, preserve alpha,
  trim transparent margins.
- **Defaults:** theme System, language en-US, size 256 selected for both ICO and
  PNG, alpha true, trim false.
- **Persistence:** on every change.
- **Languages:** Polish and English (US). JSON files in `Resources/Languages`
  (published as `lang/`). Both files must keep identical key sets; automated parity
  test enforces this.

## 8. About and creator information

- **About panel:** Settings keeps the existing About location and uses one card
  divided by a 1 DIP separator. At the narrow Settings width (< 560 DIP) the panes
  stack vertically with a horizontal separator and 16 DIP compact pane padding; the
  content area scrolls instead of clipping while Cancel/Save stay pinned.
- **Application pane:** 48 DIP logo, `Pixicon`, tagline, short description and two
  separate metadata fields: `Version` shows the current phase (`RC`) and `Build`
  shows the nine-digit Build ID, both read from `AssemblyInformationalVersion`
  (never hardcoded or combined in one badge).
- **Technical metadata:** `AssemblyVersion` and `FileVersion` are fixed at
  `1.0.0.0`; the nine-digit Build ID is never placed in numeric assembly fields.
- **Creator pane:** localized `Creator`/`Twórca` heading, `BARTKU.EU` (former
  "BARTKU DEV STUDIO"/Bartku Software naming is retired), links in order Website,
  GitHub, Facebook, X, and copyright `© {year} BARTKU.EU` pinned at the bottom.
- **Active links:** `Website` → `https://bartku.eu` and `GitHub` →
  `https://github.bartku.eu` — clickable buttons opening the system browser, with
  icon, label, tooltip, accessible name and visible keyboard focus state.
- **Inactive social links:** `Facebook` and `X` are inactive slots with a dashed
  border and localized `wkrótce`/`Coming soon` label; no fake URLs are invented.
  No additional social or support links are shown until real destinations exist.

## 9. Technology and architecture

- **Language/framework:** C#, .NET 10.
- **UI framework:** Avalonia 12.1.4.
- **Key libraries:** SkiaSharp 3.119.4, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter.
- **Architecture:** MVVM (`MainWindowViewModel`, `BatchItemViewModel`,
  `IconSizeChoice`, `SizeEditorViewModel`, `SizeEditorItemViewModel`,
  `SizePreviewViewModel`, `SizePreset`).
- **Views:** `MainWindow`, `SettingsWindow`, `SizeEditorWindow`, `SizePreviewWindow`.
- **Controls:** `CenteredGridPanel` lays out fixed columns and centers partial rows;
  it avoids an empty trailing cell in the seven-size ICO grid.
- **Button system:** shared centered icon+label pattern (15 DIP line icons,
  rounded strokes, 6–8 DIP gap) and consistent action styles; footer buttons
  use content-driven widths and matching Cancel (X) / Save (check) icons.
- **Services:** `IconExportService`, `BatchExportService`, `ClipboardFileService`,
  `RoundedWindowRegion`, `LocalizationService`, `PreferencesStore`, `ThemeManager`.
- **Tests:** `tests/Pixicon.Desktop.Tests` functional/file-level checks;
  `tests/Pixicon.UiTests` headless layout and screenshot harness.
- **Performance:** rendering on background thread; thumbnails and previews async.
- **Security:** no network; no secrets; file I/O only user-selected paths and temp files.

## 10. Platforms and deployment

- **Development environment:** Windows 11; Linux container used only for headless
  build/test/screenshot verification.
- **Primary target:** Windows 11 x64 desktop and the Surface Go 2 tablet at 150%
  display scaling.
- **Linux:** builds, packages and platform acceptance are deferred to a possible
  post-RTM update; Linux is not a current build target.
- **Development/local artifact:** Windows x64, Release, framework-dependent,
  written by `tools/publish.ps1` under `artifacts/Pixicon-<Phase>-<BuildID>/`.
  After each successful publish, `tools/rotate_artifacts.py` keeps only the
  current Build ID and two previous ones (`-self-contained` variants belong
  to the same Build ID).
- **Approved RC milestone:** Windows x64 framework-dependent and self-contained
  ZIP packages under `artifacts/milestones/Pixicon-RC-<BuildID>/` after explicit
  owner approval; milestone packages are excluded from automatic rotation.
  Approved on 2026-12-30 for Build `261230007`, published as a public GitHub
  Release with repository visibility set to public.
- **RTM target:** Windows x64 only, after separate owner approval; production
  version is assigned only at RTM approval.
- **Deployment variants:** framework-dependent for development/local artifacts;
  self-contained for approved RC milestone and possibly RTM portable output.
- **Installer:** none yet.
- **Auto-update:** none.
- **Packaging output:** `artifacts/` and CI workflow artifacts only; no
  `Releases/` folder. Local rotation preserves three newest Build IDs;
  milestone packages live under `artifacts/milestones/` outside rotation.

## 11. Supplied assets and references

| File/asset | What it contains | Intended use | Target location |
|---|---|---|---|
| `assets/icons/icon.png` | Project icon 256×256 | OpenCode project icon, docs | `assets/icons/icon.png` |
| `src/Pixicon.Desktop/pixicon.ico` | Multi-size ICO 16–256 | App icon, .exe icon, window icon | `src/Pixicon.Desktop/` |
| `src/Pixicon.Desktop/pixicon.png` | PNG 512×512 | UI image (header/settings) | `src/Pixicon.Desktop/` |
| `docs/screenshots/*.png` | UI screenshots (main, batch, preview, settings) | README | `docs/screenshots/` |
| `Icons/ico/pixicon*.ico` | New icon set (external) | Source for refresh | `/workspace/Projects/Icons/ico/` |
| `Icons/png/pixicon-*.png` | New icon set (external) | Source for refresh | `/workspace/Projects/Icons/png/` |

## 12. Development stages

| Stage | Phase | Goal | Status |
|---|---|---|---|
| 1 | Pre-Alpha | Visual template and shell | Done |
| 2 | Alpha | Initial functionality | Done |
| 3 | Beta | Feature completion | Done |
| 4 | RC | Production testing candidate | RC build prepared (`build-state.json`); real-device gate pending |
| 5 | RTM | Final approved release | Not started |

## 13. Acceptance criteria

### Application-wide
- [x] Builds in Release with 0 errors/warnings.
- [x] Automated desktop tests pass.
- [x] Headless UI screenshots captured and inspected (1020×600 and 800×580).
- [x] Settings persist across runs.
- [x] PL/EN localization complete with key-parity test.

### Functional
- [x] Single image conversion.
- [x] Multi-file and folder batch conversion.
- [x] Per-size ICO/PNG selection and size presets (including PNG only).
- [x] Sidebar summary + 3-column size editor modal and non-scrolling sidebar at minimum size.
- [x] Multi-entry ICO, per-size ICO copies and PNG output.
- [x] Package layout `source/` plus only selected `ico/` and/or `png/` folders; no `report.txt`.
- [x] Generated-size preview modal with backgrounds.
- [x] Transparent-margin trimming shared by all export paths and preview.
- [x] Ctrl+V clipboard image load and temp-file cleanup.
- [x] Cancellation and per-file error isolation.

### Visual
- [x] Custom window chrome.
- [x] Light/Dark/System themes.
- [x] Compact layout checked at 800×580 and 1020×600 (headless), including
  sidebar fit with Polish labels and a long status message; no scrollbar.
- [ ] Verified on Windows at 125/150% DPI.

### Reliability, performance, security
- [x] Rendering and preview work on background threads.
- [x] No network, no secrets.
- [ ] Real Windows platform verification (release gate).

### Platform and release
- [x] Build ID allocation (`YYMMDDNNN`), tracked `build-state.json` and metadata display.
- [x] Local Windows x64 FDD artifact flow under `artifacts/` (no `Releases/` folder).
- [x] Linux deferred from current platform scope, CI matrix and documentation.
- [ ] Windows 11 desktop and Surface Go 2 (150%) real-device verification.
- [x] Approved RC milestone packages (Build `261230007`, framework-dependent and
  self-contained ZIPs, public GitHub Release).
- [ ] RTM approval.

## 14. Known issues, assumptions and open decisions

| Item | Type | Impact | Proposed resolution |
|---|---|---|---|
| Windows DPI not verified | Known issue | Visual layout unverified natively at 150% on Surface Go 2 | Test on Windows 11 and Surface Go 2 |
| Real Windows clipboard/desktop input not verified | Known issue | Ctrl+V and modal focus unverified natively | Test on Windows 11 |
| Linux deferred | Decision | Linux builds/tests removed from current scope | Revisit as post-RTM update only |
| RTM production version | Assumption | First RTM planned as 1.0.0; production SemVer assigned only on approval | Confirm at RTM approval |
| Headless screenshots only | Assumption | Native chrome/compositor not covered | Windows release gate |
| Disconnected Build ID counters | Constraint | Local/CI counters cannot guarantee uniqueness across machines | Agree shared allocation before authoritative builds from multiple machines |
| Windows resize cursors not verified | Known issue | Headless checks verify zones/cursors exist; native cursor appearance must be checked on Windows | Test edges/corners on Surface Go 2 |

## 15. Project-specific rules and approvals

- Approved deviations:
  - Title bar 36 DIP (standard 40) — compact custom chrome.
  - Minimum window 800×580 (standard 640×420) — compact sidebar utility; the
    height guarantees the sidebar never needs a scrollbar.
  - Page padding 14/4 (standard 20/16) — compact sidebar.
  - Localization under `src/Pixicon.Desktop/Resources/Languages` (published `lang/`)
    instead of root `localization/`.
  - Trim checkbox placed in Settings (approved fallback after sidebar overflow).
  - No `Releases/` folder — owner decision (2026-12-25) to use `artifacts/` and CI
    workflow artifacts instead.
  - Local artifact rotation — owner decision (2026-12-30): keep only the current
    Build ID plus two older ones in `artifacts/`; remove older local builds on
    every successful publish. Approved milestone packages in
    `artifacts/milestones/` are excluded from rotation.
- Migrated/conformant items: root-level EXE package layout with `lang/` (no `App/`
  wrapper), `tests/` and `tools/` in repository, tracked `build-state.json` with
  `YYMMDDNNN` Build IDs, phase + Build ID display (`RC · Build <BuildID>`), fixed
  technical assembly/file versions `1.0.0.0`, and `.pdb` exclusion from packages.
- Explicitly prohibited without explicit owner approval: pushing to remote,
  publishing releases, creating GitHub Releases, uploading binaries or changing
  repository visibility.
- Owner-approved: icon refresh from external `Icons/` folder (historical); quick-wins
  implementation, Windows-only cleanup, Build ID policy adoption, dropping the
  `Releases/` folder and the Option B sidebar simplification with size editor modal
  (2026-12-25, RC phase).
- Owner-approved (2026-12-30): prepare RC Build `261230007` Windows x64
  framework-dependent and self-contained ZIP packages, publish them as a GitHub
  Release, and make the `bartku-eu/Pixicon` repository public while remaining in
  the RC phase.
- Approval required before: future milestone package creation/publication, RTM
  publication, license selection, platform scope changes.
