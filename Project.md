# Project.md — Pixicon Application Specification

> Universal working rules: `AGENTS.md` (this repo) and `/workspace/Projects/Agents Standard Developement Workflow/2.AGENTS.md`.
> Release rules: `Release.md` and the standard `4.Release.md`.
> File layout: `Structure.md` and the standard `5.Structure.md`.
> Visual standards: `Design.md` and the standard `7.Design.md`.
> GitHub rules: `Github.md` and the standard `6.Github.md`.

## 1. Application identity

- **Application name:** Pixicon
- **Working name / codename:** Pixicon
- **Short description:** Desktop image-to-icon converter.
- **One-sentence purpose:** Convert images into multi-size ICO and PNG icon packages.
- **Problem being solved:** Need a compact, predictable tool to generate complete icon
  packages from single images, multiple files or whole folders.
- **Target users:** Developers and designers needing application/file icons.
- **Owner's intended use:** Local desktop utility.
- **Starting version:** 1.0.0 (shipped); current 1.1.5-rc.1.
- **Branding/logo supplied:** Yes — violet primary accent with warm yellow surfaces;
  custom Pixicon icon (`assets/icons/icon.png`, `src/Pixicon.Desktop/pixicon.ico`).
- **Reference applications/products:** Promptly (layout inspiration).

## 2. Scope and goals

### 2.1 Main goals
- Convert supported images to ICO and/or PNG at selected sizes.
- Produce complete, multi-size icon packages from folders.
- Provide a compact, DPI-aware UI with custom window chrome.

### 2.2 Must-have features
1. Single image conversion with save dialog (ICO/PNG).
2. Multi-file and folder batch conversion with queue, thumbnails and status.
3. Per-size format selection (ICO / ICO+PNG / PNG) via two independent groups.
4. Multi-entry ICO (one file, multiple sizes) + PNG per size.
5. Package output: `source/`, `ico/`, `png/`, `report.txt`.
6. Settings: theme (Light/Dark/System), language (PL/EN), ICO sizes, PNG sizes, alpha.
7. Custom window chrome, localization, accessibility basics.

### 2.3 Should-have features
1. Compact layout for small screens and 150% scaling.
2. Headless screenshot harness for visual verification.
3. Framework-dependent Windows x64 packages.

### 2.4 Later / out of scope
- Installers, auto-update, cloud sync.
- Linux/macOS RTM packages (subject to verification).
- Additional languages beyond PL/EN.

### 2.5 Success definition
A user can select images/folders, choose output sizes and formats, and export complete
icon packages that open correctly in Windows and other tools.

## 3. Users and workflows

### Workflow 1 — Single image
- **Starting point:** empty preview / drop area.
- **User actions:** choose/drop an image; select ICO and PNG sizes; click Save.
- **Application response:** preview shown; single ICO or PNG saved, or package folder
  created for mixed/multi output.
- **Success result:** icon file(s) written; status message.
- **Error cases:** unsupported format, decode failure, no selected sizes, save failure.

### Workflow 2 — Folder batch
- **Starting point:** empty preview.
- **User actions:** choose/drop a folder; select sizes; click Export package; choose
  destination folder.
- **Application response:** queue with thumbnails; export progress; per-file status.
- **Success result:** package folder with `source/`, `ico/`, `png/`, `report.txt`.
- **Error cases:** empty folder, decode failure on one file (others continue),
  cancellation, insufficient disk space.

### Workflow 3 — Settings
- **Starting point:** settings window.
- **User actions:** change theme/language; save/cancel.
- **Application response:** apply theme/language; persist preferences.
- **Success result:** settings stored in `%APPDATA%/Pixicon/settings.json`.

## 4. Functional specification

### Module: image loading
- **Purpose:** Load single images, multiple files or folders into preview/queue.
- **Inputs:** file paths, folder paths, drag-and-drop.
- **Outputs:** preview bitmap, queue items.
- **Rules:** supported extensions: png, jpg, jpeg, webp, bmp, gif, tif, tiff.
  Folder scan is non-recursive. Duplicate paths deduplicated.
- **Failure handling:** unsupported format message; folder read errors reported.

### Module: rendering
- **Purpose:** Render source to each requested size.
- **Rules:** preserve aspect ratio; center on square canvas; transparent or white
  background based on alpha setting; Mitchell resampling for large downscale.
- **Validation:** sizes 16–1024.

### Module: export
- **Purpose:** Write ICO (multi-entry) and PNG files.
- **Rules:** ICO contains all selected ICO sizes (≤256); PNG files per PNG sizes;
  BMP/PNG payloads per ICO entry; package layout `source/ico/png/report.txt`.
- **Failure handling:** per-file isolation in batch; cancellation.

### Module: preferences
- **Purpose:** Persist user settings.
- **Storage:** `%APPDATA%/Pixicon/settings.json` (JSON, indented).
- **Migration:** legacy `IconSize`, `ExportIco`/`ExportPng`, `SizeFormats` → `IcoSizes`/`PngSizes`.

### 4.1 Global behaviour
- Startup: load preferences, apply theme, build size choices.
- Shutdown: save preferences on change.
- Background tasks: thumbnail loading, export on background thread.
- Offline: fully offline; no network.
- Recovery: corrupt preferences fall back to defaults.

## 5. UI and visual specification

### 5.1 Overall UI direction
- **Visual identity:** violet primary accent with warm yellow surfaces (light);
  deep violet workspace with yellow accents (dark).
- **Density:** compact.
- **Initial window size:** 1020 × 660 DIP.
- **Minimum window size:** 800 × 560 DIP.
- **Special DPI:** designed for 150% scaling; uses DIP units.

### 5.2 Navigation model
- Single window with sidebar (settings) and preview area.
- Settings open in a separate modal window.
- Batch queue panel on the right in batch mode.

### 5.3 Views
- **Main window:** preview, sidebar (sizes, formats, alpha), batch queue.
- **Settings window:** theme, language, about.
- **States:** loading, empty, preview, batch, export progress.

### 5.4 Project-specific design exceptions
- Title bar height 44 DIP (standard 40) — documented for custom chrome.
- Minimum window 800×560 (standard 640×420) — compact utility with sidebar.
- Page padding 14/4 (standard 20/16) — compact sidebar.
- Sidebar width 244 DIP.
- Custom window chrome with rounded corners (20 DIP).

## 6. Data, storage and integrations

- **Data stored locally:** preferences only.
- **Storage technology:** JSON file.
- **Data location:** `%APPDATA%/Pixicon/settings.json`.
- **Import/export:** image files in, ICO/PNG out.
- **Network:** none.
- **Authentication:** none.
- **Secrets:** none.

## 7. Settings and localization

- **Required settings:** theme, language, ICO sizes, PNG sizes, preserve alpha.
- **Defaults:** theme System, language en-US, sizes [256] in both groups, alpha true.
- **Persistence:** on every change.
- **Languages:** Polish and English (US). JSON files in `Resources/Languages`.

## 8. About and creator information

- **Version/build display:** `AssemblyInformationalVersion` in Settings window.
- **Creator:** Bartku Software (copyright year).
- **Social/support:** placeholders (inactive) — to be filled.

## 9. Technology and architecture

- **Language/framework:** C#, .NET 10.
- **UI framework:** Avalonia 12.1.4.
- **Key libraries:** SkiaSharp 3.119.4, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter.
- **Architecture:** MVVM (`MainWindowViewModel`, `BatchItemViewModel`, `IconSizeChoice`).
- **Services:** `IconExportService`, `BatchExportService`, `LocalizationService`,
  `PreferencesStore`, `ThemeManager`.
- **Performance:** rendering on background thread; thumbnails async.
- **Security:** no network; no secrets; file I/O only user-selected paths.

## 10. Platforms and deployment

- **Development environment:** Windows 11 (Linux for headless verification).
- **Development-stage package:** Windows x64, Release, framework-dependent.
- **RTM targets:** Windows and Linux (Debian/Fedora) — subject to verification.
- **Deployment variants:** framework-dependent (dev/RC) and self-contained (RTM portable).
- **Installer:** none yet.
- **Auto-update:** none.

## 11. Supplied assets and references

| File/asset | What it contains | Intended use | Target location |
|---|---|---|---|
| `assets/icons/icon.png` | Project icon 256×256 | OpenCode project icon, docs | `assets/icons/icon.png` |
| `src/Pixicon.Desktop/pixicon.ico` | Multi-size ICO 16–256 | App icon, .exe icon, window icon | `src/Pixicon.Desktop/` |
| `src/Pixicon.Desktop/pixicon.png` | PNG 512×512 | UI image (header/settings) | `src/Pixicon.Desktop/` |
| `docs/screenshots/*.png` | UI screenshots | README | `docs/screenshots/` |
| `Icons/ico/pixicon*.ico` | New icon set (external) | Source for refresh | `/workspace/Projects/Icons/ico/` |
| `Icons/png/pixicon-*.png` | New icon set (external) | Source for refresh | `/workspace/Projects/Icons/png/` |

## 12. Development stages

| Stage | Phase | Goal | Status |
|---|---|---|---|
| 1 | Pre-Alpha | Visual template and shell | Done |
| 2 | Alpha | Initial functionality | Done |
| 3 | Beta | Feature completion | Done |
| 4 | RC | Production testing candidate | In progress (1.1.5-rc.1) |
| 5 | RTM | Final approved release | Not started |

## 13. Acceptance criteria

### Application-wide
- [x] Builds in Release with 0 errors/warnings.
- [x] Headless UI screenshots captured and inspected.
- [x] Settings persist across runs.
- [x] PL/EN localization complete.

### Functional
- [x] Single image conversion.
- [x] Multi-file and folder batch conversion.
- [x] Per-size ICO/PNG selection.
- [x] Multi-entry ICO and PNG output.
- [x] Package layout `source/ico/png/report.txt`.
- [x] Cancellation and per-file error isolation.

### Visual
- [x] Custom window chrome.
- [x] Light/Dark/System themes.
- [x] Compact layout at 800×560 and 1020×660.
- [ ] Verified on Windows at 125/150% DPI.

### Reliability, performance, security
- [x] Rendering on background thread.
- [x] No network, no secrets.
- [ ] Real Windows/Linux platform verification.

### Platform and release
- [x] Windows x64 FDD package.
- [ ] Linux packages (not yet).
- [ ] RTM approval.

## 14. Known issues, assumptions and open decisions

| Item | Type | Impact | Proposed resolution |
|---|---|---|---|
| Windows DPI not verified | Known issue | Visual layout unverified at 125/150% | Test on Windows |
| Linux platform not tested | Known issue | Linux support unverified | Test on Debian/Fedora |
| No `tests/` in repo | Assumption | Tests are external | Migrate in M2 |
| No `tools/` in repo | Assumption | Scripts are ad-hoc | Migrate in M2 |
| No `Project.md` until now | Decision | Spec was implicit | This document |
| Version post-1.0 | Assumption | 1.0.0 already shipped | Confirm with owner |

## 15. Project-specific rules and approvals

- Approved deviations:
  - Title bar 44 DIP (standard 40) — custom chrome.
  - Minimum window 800×560 (standard 640×420) — compact sidebar utility.
  - Page padding 14/4 (standard 20/16) — compact sidebar.
  - Package layout with `App/` wrapper and ZIP — owner-requested for testing.
- Explicitly prohibited: pushing to remote or publishing releases without explicit approval.
- Owner-approved: icon refresh from external `Icons/` folder (1.1.5).
- Approval required before: RTM publication, license selection, platform scope changes.