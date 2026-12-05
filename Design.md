# Design.md — Pixicon visual design system

> Universal design system: `/workspace/Projects/Agents Standard Developement Workflow/7.Design.md`.
> This file records only Pixicon-specific identity, colours and documented deviations.

## 1. Visual identity

- Accent colour: violet primary (`#6D4FD0` light / `#FFD24D` dark).
- Surfaces: warm yellow tint in light theme; deep violet workspace in dark theme.
- Custom window chrome: rounded corners (20 DIP), icon-only caption buttons.
- Typography: Inter, Segoe UI fallback.

## 2. Pixicon-specific dimensions

| Element | Pixicon value | Standard baseline | Note |
|---|---:|---:|---|
| Main window minimum size | 800 × 560 DIP | 640 × 420 DIP | Compact utility with sidebar |
| Preferred initial window size | 1020 × 680 DIP | 1000 × 680 DIP | Sidebar + preview |
| Title bar height | 44 DIP | 40 DIP | Custom chrome |
| Standard page padding | 14 / 4 DIP | 20 / 16 DIP | Compact sidebar |
| Sidebar width | 244 DIP | — | Project-specific |
| Standard button minimum height | 44 DIP | 36 DIP | Touch-friendly |
| Standard card corner radius | 10–12 DIP | 10 DIP | Matches standard |
| Small chip corner radius | 8 DIP | 4 DIP | Size chips |

These deviations are intentional for a compact utility at 150% scaling and are
documented in `Project.md` section 15.

## 3. Themes

- Light, Dark, System (follows OS preference).
- Persistent setting in `%APPDATA%/Pixicon/settings.json`.
- Semantic roles: application background, primary surface, elevated surface,
  primary/secondary/muted text, border, accent, accent foreground, success,
  warning, error, focus.

## 4. Controls and layout

- Sidebar with settings; batch queue panel on the right in batch mode.
- Size chips in two groups (ICO / PNG) with `All` buttons.
- Compact spacing; slim scrollbars where feasible.
- Custom minimize/maximize/close buttons with semantic colours.

## 5. Icons and imagery

- Supplied project icon: `assets/icons/icon.png` (256×256).
- Runtime icons: `src/Pixicon.Desktop/pixicon.ico` (16–256) and `pixicon.png` (512).
- Standard icon size 16 DIP; large/feature icons 20–24 DIP.
- Single icon family (Pixicon violet/yellow).

## 6. Accessibility

- Keyboard navigation, visible focus, sensible contrast.
- Error feedback via status messages.
- Not formally audited; to be verified before RTM.

## 7. Visual verification

- Avalonia.Headless with Skia rendering.
- Screenshots: `docs/screenshots/` (main, batch, settings; light/dark; 1020×660 and 800×560).
- Headless screenshots do not verify native OS chrome, compositor effects, GPU
  rendering, actual DPI integration or real desktop input. Report these limitations.