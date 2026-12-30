<p align="center">
  <img src="assets/icons/icon.png" width="128" alt="Pixicon" />
</p>

<h1 align="center">Pixicon</h1>

<p align="center">
  A lightweight image-to-icon converter for Windows — single images, folder queues, multi-size ICO/PNG output and live preview.
</p>

<p align="center">
  Status: <strong>RC</strong> (Release Candidate) · Build <strong>261230007</strong> · Windows 11 x64 (desktop + Surface Go 2 at 150%)
</p>

<p align="center">
  <a href="README.pl.md">Polski</a>
</p>

## Screenshots

| Light | Dark |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon single-image mode in the light theme"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon single-image mode in the dark theme"> |
| <img src="docs/screenshots/batch-light.png" width="470" alt="Pixicon folder queue in the light theme"> | <img src="docs/screenshots/batch-dark.png" width="470" alt="Pixicon folder queue in the dark theme"> |
| <img src="docs/screenshots/preview-light.png" width="470" alt="Pixicon generated-size preview in the light theme"> | <img src="docs/screenshots/preview-dark.png" width="470" alt="Pixicon generated-size preview in the dark theme"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon settings window in the light theme"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon settings window in the dark theme"> |
| <img src="docs/screenshots/size-editor-light.png" width="470" alt="Pixicon size editor in the light theme"> | <img src="docs/screenshots/size-editor-dark.png" width="470" alt="Pixicon size editor in the dark theme"> |

## Releases

Current release: **[Pixicon RC · Build 261230007](https://github.com/bartku-eu/Pixicon/releases/tag/rc-261230007)** — [all releases](https://github.com/bartku-eu/Pixicon/releases)

| Package (click to download) | Deployment | Requirements |
| --- | --- | --- |
| [`Pixicon-RC-261230007-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/Pixicon-RC-261230007-windows-x64-framework-dependent.zip) | Framework-dependent | Windows 11 x64 + .NET 10 Desktop Runtime x64 |
| [`Pixicon-RC-261230007-windows-x64-self-contained.zip`](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/Pixicon-RC-261230007-windows-x64-self-contained.zip) | Self-contained | Windows 11 x64; includes the .NET runtime |

Click a package name above to download the ZIP directly from this release. Extract it and run `Pixicon.Desktop.exe` from the extracted folder. [SHA-256 checksums](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/SHA256SUMS.txt) are published with the release. This is an RC candidate, not an RTM release; see Limitations below.

## Features

- **Modes:** convert a single image, several dropped files or an entire folder with a queue, thumbnails, per-file status and a preview of the selected item.
- **Size presets:** Windows app, Web favicon, ICO only, PNG only, All sizes and Custom; manually editing sizes in the editor switches the selector to Custom.
- **Independent ICO/PNG selection:** the size editor has separate ICO and PNG tabs; the ICO tab lists the 7 valid ICO sizes (16–256 px) and the PNG tab lists all 9 PNG sizes (16–1024 px). 512 and 1024 px are PNG-only; a size selected for both is saved as ICO + PNG.
- **ICO export:** one multi-size `<name>.ico` (up to 256 px) with full alpha and the largest size written first.
- **PNG and batch output:** one PNG per selected size; folder export creates `source/` plus only the selected `ico/` and/or `png/` folders (no empty format folders, no `report.txt`), with progress, cancellation and per-file error reporting.
- **Transparency and scaling:** optional transparent-margin trim, alpha preservation or compositing onto white, aspect-ratio-preserving resampling with filtering.
- **Preview and UI:** generated-size preview, clipboard image paste (`Ctrl+V`), light/dark/system themes, PL/EN languages, touch-friendly layout for 150% scaling. The compact custom window has a unified title bar (logo/name left, settings gear and window controls right), matching card-style sidebar and queue panels, consistent margins and centered icon buttons. Settings includes the two-pane About panel with separate Version/Build fields, creator BARTKU.EU and website/GitHub links.

## Tech stack

| Area | Details |
| --- | --- |
| Language | C# / .NET 10 |
| UI | Avalonia UI, custom window frame and controls |
| Graphics | SkiaSharp (MIT) |
| Platform | Windows 11 x64 desktop + Surface Go 2 (150%) |
| Build | `RC · Build 261230007`, Build ID `YYMMDDNNN` in `build-state.json` |
| Verification | Release build, automated desktop tests and Avalonia.Headless UI checks on Linux; native Windows / Surface is the release gate |

## Getting started

```powershell
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

Requires the .NET 10 SDK to build and the .NET 10 Desktop Runtime x64 for the published app. Settings (theme, language, ICO/PNG sizes, transparency, trim) are saved in `%APPDATA%\Pixicon\settings.json`. The default UI language is English (US); Polish is available in Settings.

## Build and tests

```powershell
pwsh tools/build.ps1 -Phase RC
dotnet run --project tests/Pixicon.Desktop.Tests/Pixicon.Desktop.Tests.csproj -c Release --no-build
dotnet run --project tests/Pixicon.UiTests/Pixicon.UiTests.csproj -c Release --no-build
pwsh tools/publish.ps1 -Phase RC
pwsh tools/publish.ps1 -Phase RC -SelfContained
```

`tools/publish.ps1` creates framework-dependent `artifacts/Pixicon-RC-<BuildID>/`; with `-SelfContained` it also produces a self-contained `artifacts/Pixicon-RC-<BuildID>-self-contained/`. After a successful publish, older local build folders are rotated out so `artifacts/` keeps only the current Build ID and two previous ones (variants of one Build ID count as one build). Milestone packages and GitHub Releases require explicit owner approval; approved milestone packages, when prepared, are stored under `artifacts/milestones/` and excluded from rotation. `Releases/` is no longer used.

## Limitations

- The main release gate is verification on real Windows 11 and Surface Go 2 at 150% (scaling, native window chrome, clipboard, input). Headless tests do not cover these. Published release assets are portable Windows x64 ZIPs in framework-dependent and self-contained variants; the RC remains a pre-RTM candidate. Linux is not a build target; it is used for headless verification only.

## Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [tools/README.md](tools/README.md) · [docs/handoff/AGENT_START_HERE.md](docs/handoff/AGENT_START_HERE.md)

## License

MIT — see [LICENSE](LICENSE). Image processing uses SkiaSharp, licensed under MIT.

© 2026 BARTKU.EU · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
