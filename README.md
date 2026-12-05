# Pixicon

Pixicon 1.1.5-rc.1 — Release Candidate (Windows x64, framework-dependent).

## Status

- Phase: RC (Release Candidate)
- Version: 1.1.5-rc.1
- Platform: Windows x64 (primary); Linux (Debian/Fedora) pending verification
- Deployment: framework-dependent (requires .NET 10 Runtime x64)

## Prerequisites

- .NET 10 Desktop Runtime (x64), version 10.0.x
- Windows 10 or Windows 11, x64

Pixicon is a lightweight desktop image-to-icon converter built with C#, .NET 10, and Avalonia UI. The interface pairs a violet primary accent with warm yellow surfaces: a barely tinted background and purple controls in the light theme, and a deep violet workspace with yellow accents and a yellow window frame in the dark theme. Rounded corners and the custom minimize, maximize, and close buttons are drawn in-app.

## Screenshots

| Light | Dark |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon single-image mode in the light theme"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon single-image mode in the dark theme"> |
| <img src="docs/screenshots/batch-light.png" width="470" alt="Pixicon folder queue in the light theme"> | <img src="docs/screenshots/batch-dark.png" width="470" alt="Pixicon folder queue in the dark theme"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon settings window in the light theme"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon settings window in the dark theme"> |

## Features

- Convert a single image, several dropped files, or an entire folder. A folder becomes a queue with thumbnails, per-file status, and a live preview of the selected item.
- Choose ICO sizes and PNG sizes independently in two compact groups. A size selected in both groups is saved as ICO + PNG; only in ICO saves just the icon entry; only in PNG saves just the PNG file. Each group has its own All button.
- The 512 and 1024 px sizes appear only in the PNG group because the ICO format cannot represent them.
- Multi-size ICO export packs one entry per ICO size up to 256 px into a single `<name>.ico`. Entries use PNG payloads with a full alpha channel, and the largest size is written first so Explorer picks a sharp thumbnail.
- PNG output writes one file per PNG size.
- Batch export creates a clean package with three subfolders: `source/` keeps the original files, `ico/` holds one multi-size `<name>.ico` per image plus explicit `<name>-<size>.ico` copies, and `png/` holds `<name>-<size>.png` files. A `report.txt` lists every generated file and the entries inside the multi-size icons. Progress, cancellation, and per-file errors are reported in the queue.
- Live preview area adapts to the image's aspect ratio; square images use a square frame without side gutters.
- Optional alpha preservation. When disabled, transparent pixels are composited onto white.
- Resampling that preserves aspect ratio and centers non-square images on a square transparent or white canvas, with cubic filtering for large downscales.
- A settings sidebar inspired by the Promptly layout, a custom Pixicon app icon, and custom minimize, maximize/restore, and close buttons.
- Light, dark, and system theme options, with preferences saved on the device.
- Polish and English (US) UI translations. Add a JSON language file to `Resources/Languages` to make another locale available.
- A compact, touch-friendly layout designed for small screens and 150% display scaling.
- Cross-platform desktop UI for Windows and Linux (Fedora and Ubuntu), x64 Intel and AMD.

## Output layout

Folder and batch exports use the same package structure:

```text
<output folder>/
  source/          original image files
  ico/             <name>.ico — one multi-size icon per source image
                   <name>-<size>.ico — one single-size icon per selected ICO size
  png/             <name>-<size>.png — one file per PNG size
  report.txt       every generated file and the entries inside each multi-size icon
```

A size selected only in the ICO group appears only inside `ico/<name>.ico` and as `ico/<name>-<size>.ico`. A size selected only in the PNG group appears only as `png/<name>-<size>.png`. A size selected in both appears in both places.

## Run

Install the .NET 10 SDK, then run:

```powershell
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

On Linux, use the same command from a terminal. The UI and conversion pipeline are cross-platform.

Prerequisites for the published application: .NET 10 Desktop Runtime (x64), version 10.0.x.

The selected theme, language, ICO sizes, PNG sizes, and transparency setting are saved in the user's application data folder.
The UI language defaults to English (US); Polish is available in Settings.

## Build and publish

```powershell
dotnet build Pixicon.sln -c Release
dotnet publish src/Pixicon.Desktop/Pixicon.Desktop.csproj -c Release -r win-x64 --self-contained false -p:ApplicationIcon=pixicon.ico -o Releases/Pixicon-<Version>
```

The native desktop package should be built for the target OS and architecture. Linux builds target x64 and run on current Fedora and Ubuntu desktops with a supported Avalonia display backend.

GitHub Actions builds Windows x64 and Linux x64 packages on pushes and pull requests. Publishing a GitHub Release runs the same builds and attaches both packages to the release.
The application version is set in `src/Pixicon.Desktop/Pixicon.Desktop.csproj` and is shown in the Settings sidebar.

## License

Image processing uses [SkiaSharp](https://github.com/mono/SkiaSharp), licensed under the MIT license.
