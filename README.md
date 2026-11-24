# Pixicon

Pixicon is a lightweight desktop image-to-icon converter built with C#, .NET 10, and Avalonia UI. The interface pairs a violet primary accent with warm yellow surfaces: a barely tinted background and purple controls in the light theme, and a deep violet workspace with yellow accents and a yellow window frame in the dark theme. Rounded corners and the custom minimize, maximize, and close buttons are drawn in-app.

## Screenshots

| Light | Dark |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon main window in the light theme"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon main window in the dark theme"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon settings window in the light theme"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon settings window in the dark theme"> |

## Features

- Drag and drop an image or choose it from a file picker. A newly selected image replaces the previous one.
- Live preview area adapts to the image's aspect ratio; square images use a square frame without side gutters.
- ICO export from 16 × 16 px through 1024 × 1024 px.
- Optional alpha preservation. When disabled, transparent pixels are composited onto white.
- Resampling that preserves aspect ratio and centers non-square images on a square transparent or white canvas.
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

The selected theme, language, icon size, and transparency setting are saved in the user's application data folder.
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
