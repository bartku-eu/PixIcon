# Pixicon

Pixicon is a lightweight desktop image-to-icon converter built with C#, .NET 10, and Avalonia UI. The interface pairs a violet primary accent with warm yellow surfaces: a barely tinted background and purple controls in the light theme, and a deep violet workspace with yellow accents and a yellow window frame in the dark theme. Rounded corners and the custom minimize, maximize, and close buttons are drawn in-app.

## Screenshots

| Light | Dark |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon single-image mode in the light theme"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon single-image mode in the dark theme"> |
| <img src="docs/screenshots/batch-light.png" width="470" alt="Pixicon folder queue in the light theme"> | <img src="docs/screenshots/batch-dark.png" width="470" alt="Pixicon folder queue in the dark theme"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon settings window in the light theme"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon settings window in the dark theme"> |

## Features

- Convert a single image, several dropped files, or an entire folder. A folder becomes a queue with thumbnails, per-file status, and a live preview of the selected item.
- Pick any combination of output sizes from 16 × 16 px through 1024 × 1024 px, or select all sizes with one button. The selection is remembered between runs.
- Choose the output format for every size independently: ICO only, ICO + PNG, or PNG only. Sizes above 256 px are PNG-only because the ICO format cannot represent them.
- Multi-size ICO export packs one entry per ICO-enabled size up to 256 px into a single `icon.ico`; PNG output writes one file per PNG-enabled size.
- Batch export writes one package per source image: `<name>/icon.ico` and `<name>/<size>.png`. Progress, cancellation, and per-file errors are reported in the queue.
- Live preview area adapts to the image's aspect ratio; square images use a square frame without side gutters.
- Optional alpha preservation. When disabled, transparent pixels are composited onto white.
- Resampling that preserves aspect ratio and centers non-square images on a square transparent or white canvas, with cubic filtering for large downscales.
- A settings sidebar inspired by the Promptly layout, a custom Pixicon app icon, and custom minimize, maximize/restore, and close buttons.
- Light, dark, and system theme options, with preferences saved on the device.
- Polish and English (US) UI translations. Add a JSON language file to `Resources/Languages` to make another locale available.
- A compact, touch-friendly layout designed for small screens and 150% display scaling.
- Cross-platform desktop UI for Windows and Linux (Fedora and Ubuntu), x64 Intel and AMD.

## Run

Install the .NET 10 SDK, then run:

```powershell
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

On Linux, use the same command from a terminal. The UI and conversion pipeline are cross-platform.

The selected theme, language, output sizes, per-size formats, and transparency setting are saved in the user's application data folder.
The UI language defaults to English (US); Polish is available in Settings.

## Build and publish

```powershell
dotnet build Pixicon.sln -c Release
dotnet publish src/Pixicon.Desktop/Pixicon.Desktop.csproj -c Release -r win-x64 --self-contained true
dotnet publish src/Pixicon.Desktop/Pixicon.Desktop.csproj -c Release -r linux-x64 --self-contained true
```

The native desktop package should be built for the target OS and architecture. Linux builds target x64 and run on current Fedora and Ubuntu desktops with a supported Avalonia display backend.

GitHub Actions builds Windows x64 and Linux x64 packages on pushes and pull requests. Publishing a GitHub Release runs the same builds and attaches both packages to the release.
The application version is set in `src/Pixicon.Desktop/Pixicon.Desktop.csproj` and is shown in the Settings sidebar.

## License

Image processing uses [SkiaSharp](https://github.com/mono/SkiaSharp), licensed under the MIT license.
