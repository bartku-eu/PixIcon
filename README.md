<p align="center">
  <img src="assets/icons/icon.png" width="128" alt="Pixicon" />
</p>

<h1 align="center">Pixicon</h1>

<p align="center">
  <strong>PL:</strong> Lekki konwerter obrazów na ikony dla Windows — pojedyncze pliki, kolejka folderów, wiele rozmiarów ICO/PNG i podgląd wyniku na żywo.<br />
  <strong>EN:</strong> A lightweight image-to-icon converter for Windows — single images, folder queues, multi-size ICO/PNG output and live preview.
</p>

<p align="center">
  Status: <strong>RC</strong> (Release Candidate) · Build <strong>261225018</strong> · Windows 11 x64 (desktop + Surface Go 2 at 150%)
</p>

## Zrzuty ekranu / Screenshots

| Jasny / Light | Ciemny / Dark |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon single-image mode in the light theme"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon single-image mode in the dark theme"> |
| <img src="docs/screenshots/batch-light.png" width="470" alt="Pixicon folder queue in the light theme"> | <img src="docs/screenshots/batch-dark.png" width="470" alt="Pixicon folder queue in the dark theme"> |
| <img src="docs/screenshots/preview-light.png" width="470" alt="Pixicon generated-size preview in the light theme"> | <img src="docs/screenshots/preview-dark.png" width="470" alt="Pixicon generated-size preview in the dark theme"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon settings window in the light theme"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon settings window in the dark theme"> |
| <img src="docs/screenshots/size-editor-light.png" width="470" alt="Pixicon size editor in the light theme"> | <img src="docs/screenshots/size-editor-dark.png" width="470" alt="Pixicon size editor in the dark theme"> |

## Funkcje / Features

### Polski

- **Tryby pracy:** konwersja pojedynczego obrazu, wielu przeciągniętych plików lub całego folderu z kolejką, miniaturami, statusem per plik i podglądem wybranego elementu.
- **Presety rozmiarów:** Windows app, Web favicon, ICO only, PNG only, All sizes i Custom; ręczna zmiana w edytorze rozmiarów przełącza selektor na Custom.
- **Niezależny wybór ICO/PNG:** 7 rozmiarów ICO (16–256 px) i 9 rozmiarów PNG (16–1024 px); 512 i 1024 px są dostępne tylko dla PNG; wybór wspólny zapisuje się jako ICO + PNG.
- **Eksport ICO:** wiele wpisów w jednym pliku `<name>.ico` (do 256 px), z kanałem alfa i największym rozmiarem na początku.
- **Eksport PNG i paczki:** jeden plik PNG na rozmiar; eksport folderu tworzy `source/`, `ico/` i/lub `png/` oraz raport postępu, anulowania i błędów.
- **Przezroczystość i skalowanie:** opcjonalne przycinanie przezroczystych marginesów, zachowanie lub kompozycja alfa na białym tle, skalowanie z zachowaniem proporcji i wygładzaniem.
- **Podgląd i interfejs:** podgląd wszystkich wygenerowanych rozmiarów, wklejanie obrazu ze schowka (`Ctrl+V`), motywy jasny/ciemny/systemowy, języki PL/EN, układ przyjazny dotykowi i skalowaniu 150%.

### English

- **Modes:** convert a single image, several dropped files or an entire folder with a queue, thumbnails, per-file status and a preview of the selected item.
- **Size presets:** Windows app, Web favicon, ICO only, PNG only, All sizes and Custom; manually editing sizes in the editor switches the selector to Custom.
- **Independent ICO/PNG selection:** 7 ICO sizes (16–256 px) and 9 PNG sizes (16–1024 px); 512 and 1024 px are PNG-only; a size selected for both is saved as ICO + PNG.
- **ICO export:** one multi-size `<name>.ico` (up to 256 px) with full alpha and the largest size written first.
- **PNG and batch output:** one PNG per selected size; folder export creates `source/`, `ico/` and/or `png/` with progress, cancellation and per-file error reporting.
- **Transparency and scaling:** optional transparent-margin trim, alpha preservation or compositing onto white, aspect-ratio-preserving resampling with filtering.
- **Preview and UI:** generated-size preview, clipboard image paste (`Ctrl+V`), light/dark/system themes, PL/EN languages, touch-friendly layout for 150% scaling.

## Technologia / Tech stack

| Obszar / Area | Szczegóły / Details |
| --- | --- |
| Język / Language | C# / .NET 10 |
| UI | Avalonia UI, custom window frame and controls |
| Grafika / Graphics | SkiaSharp (MIT) |
| Platforma / Platform | Windows 11 x64 desktop + Surface Go 2 (150%) |
| Build | `RC · Build 261225018`, Build ID `YYMMDDNNN` w `build-state.json` |
| Weryfikacja / Verification | Release build, automated desktop tests and Avalonia.Headless UI checks on Linux; native Windows / Surface is the release gate |

## Uruchomienie / Getting started

```powershell
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

**PL:** Wymagany .NET 10 SDK do zbudowania oraz .NET 10 Desktop Runtime x64 dla opublikowanej aplikacji. Ustawienia (motyw, język, rozmiary ICO/PNG, przezroczystość, przycinanie) są zapisywane w `%APPDATA%\Pixicon\settings.json`. Język domyślny to angielski (US); polski jest dostępny w Ustawieniach.

**EN:** Requires the .NET 10 SDK to build and the .NET 10 Desktop Runtime x64 for the published app. Settings (theme, language, ICO/PNG sizes, transparency, trim) are saved in `%APPDATA%\Pixicon\settings.json`. The default UI language is English (US); Polish is available in Settings.

## Budowanie i testy / Build and tests

```powershell
pwsh tools/build.ps1 -Phase RC
dotnet run --project tests/Pixicon.Desktop.Tests/Pixicon.Desktop.Tests.csproj -c Release --no-build
dotnet run --project tests/Pixicon.UiTests/Pixicon.UiTests.csproj -c Release --no-build
pwsh tools/publish.ps1 -Phase RC
pwsh tools/publish.ps1 -Phase RC -SelfContained
```

**PL:** `tools/publish.ps1` tworzy framework-dependent `artifacts/Pixicon-RC-<BuildID>/`; z `-SelfContained` dodatkowo wariant self-contained `artifacts/Pixicon-RC-<BuildID>-self-contained/`. Paczki milestonowe i GitHub Releases wymagają jawnej zgody właściciela. `Releases/` nie jest już używane.

**EN:** `tools/publish.ps1` creates framework-dependent `artifacts/Pixicon-RC-<BuildID>/`; with `-SelfContained` it also produces a self-contained `artifacts/Pixicon-RC-<BuildID>-self-contained/`. Milestone packages and GitHub Releases require explicit owner approval. `Releases/` is no longer used.

## Ograniczenia / Limitations

- **PL:** Główny bloker wydania to weryfikacja na fizycznym Windows 11 i Surface Go 2 przy 150% (skalowanie, natywna ramka okna, schowek, wejście). Testy headless nie sprawdzają tych elementów. Wariant self-contained jest przygotowany skryptem, ale nie jest jeszcze zatwierdzonym wydaniem. Linux nie jest budowany; służy tylko do weryfikacji headless.
- **EN:** The main release gate is verification on real Windows 11 and Surface Go 2 at 150% (scaling, native window chrome, clipboard, input). Headless tests do not cover these. The self-contained variant is script-ready but not yet an approved release. Linux is not a build target; it is used for headless verification only.

## Dokumentacja / Documentation

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [tools/README.md](tools/README.md) · [docs/handoff/AGENT_START_HERE.md](docs/handoff/AGENT_START_HERE.md)

## Licencja / License

MIT — zobacz [LICENSE](LICENSE). / MIT — see [LICENSE](LICENSE). Image processing uses SkiaSharp, licensed under MIT.

© 2026 Bartosz Kuźduba · [github.com/bartku-eu](https://github.com/bartku-eu)
