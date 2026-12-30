<p align="center">
  <img src="assets/icons/icon.png" width="128" alt="Pixicon" />
</p>

<h1 align="center">Pixicon</h1>

<p align="center">
  Lekki konwerter obrazów na ikony dla Windows — pojedyncze pliki, kolejka folderów, wiele rozmiarów ICO/PNG i podgląd wyniku na żywo.
</p>

<p align="center">
  Status: <strong>RC</strong> (Release Candidate) · Build <strong>261230007</strong> · Windows 11 x64 (desktop + Surface Go 2 przy 150%)
</p>

<p align="center">
  <a href="README.md">English</a>
</p>

## Zrzuty ekranu

| Jasny | Ciemny |
|:---:|:---:|
| <img src="docs/screenshots/main-light.png" width="470" alt="Pixicon — tryb pojedynczego obrazu w jasnym motywie"> | <img src="docs/screenshots/main-dark.png" width="470" alt="Pixicon — tryb pojedynczego obrazu w ciemnym motywie"> |
| <img src="docs/screenshots/batch-light.png" width="470" alt="Pixicon — kolejka folderów w jasnym motywie"> | <img src="docs/screenshots/batch-dark.png" width="470" alt="Pixicon — kolejka folderów w ciemnym motywie"> |
| <img src="docs/screenshots/preview-light.png" width="470" alt="Pixicon — podgląd wygenerowanych rozmiarów w jasnym motywie"> | <img src="docs/screenshots/preview-dark.png" width="470" alt="Pixicon — podgląd wygenerowanych rozmiarów w ciemnym motywie"> |
| <img src="docs/screenshots/settings-light.png" width="470" alt="Pixicon — okno ustawień w jasnym motywie"> | <img src="docs/screenshots/settings-dark.png" width="470" alt="Pixicon — okno ustawień w ciemnym motywie"> |
| <img src="docs/screenshots/size-editor-light.png" width="470" alt="Pixicon — edytor rozmiarów w jasnym motywie"> | <img src="docs/screenshots/size-editor-dark.png" width="470" alt="Pixicon — edytor rozmiarów w ciemnym motywie"> |

## Wydania

Aktualne wydanie: **[Pixicon RC · Build 261230007](https://github.com/bartku-eu/Pixicon/releases/tag/rc-261230007)** — [wszystkie wydania](https://github.com/bartku-eu/Pixicon/releases)

| Paczka (kliknij, aby pobrać) | Tryb wdrożenia | Wymagania |
| --- | --- | --- |
| [`Pixicon-RC-261230007-windows-x64-framework-dependent.zip`](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/Pixicon-RC-261230007-windows-x64-framework-dependent.zip) | Framework-dependent | Windows 11 x64 + .NET 10 Desktop Runtime x64 |
| [`Pixicon-RC-261230007-windows-x64-self-contained.zip`](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/Pixicon-RC-261230007-windows-x64-self-contained.zip) | Self-contained | Windows 11 x64; zawiera środowisko .NET |

Kliknij nazwę paczki powyżej, aby bezpośrednio pobrać ZIP z tego wydania. Rozpakuj archiwum i uruchom `Pixicon.Desktop.exe` z rozpakowanego folderu. [Sumy kontrolne SHA-256](https://github.com/bartku-eu/Pixicon/releases/download/rc-261230007/SHA256SUMS.txt) są publikowane razem z wydaniem. To kandydat RC, a nie wydanie RTM; zobacz sekcję Ograniczenia poniżej.

## Funkcje

- **Tryby pracy:** konwersja pojedynczego obrazu, wielu przeciągniętych plików lub całego folderu z kolejką, miniaturami, statusem per plik i podglądem wybranego elementu.
- **Presety rozmiarów:** Windows app, Web favicon, ICO only, PNG only, All sizes i Custom; ręczna zmiana w edytorze rozmiarów przełącza selektor na Custom.
- **Niezależny wybór ICO/PNG:** edytor rozmiarów ma osobne zakładki ICO i PNG; zakładka ICO pokazuje 7 prawidłowych rozmiarów (16–256 px), a zakładka PNG wszystkie 9 rozmiarów (16–1024 px). 512 i 1024 px są dostępne tylko dla PNG; wybór wspólny zapisuje się jako ICO + PNG.
- **Eksport ICO:** wiele wpisów w jednym pliku `<name>.ico` (do 256 px), z kanałem alfa i największym rozmiarem na początku.
- **Eksport PNG i paczki:** jeden plik PNG na rozmiar; eksport folderu tworzy `source/` oraz tylko wybrane foldery `ico/` i/lub `png/` (bez pustych folderów formatów i bez `report.txt`), z raportem postępu, anulowaniem i błędami per plik.
- **Przezroczystość i skalowanie:** opcjonalne przycinanie przezroczystych marginesów, zachowanie lub kompozycja alfa na białym tle, skalowanie z zachowaniem proporcji i wygładzaniem.
- **Podgląd i interfejs:** podgląd wszystkich wygenerowanych rozmiarów, wklejanie obrazu ze schowka (`Ctrl+V`), motywy jasny/ciemny/systemowy, języki PL/EN, układ przyjazny dotykowi i skalowaniu 150%. Kompaktowe okno ma ujednoliconą belkę (logo i nazwa po lewej, ikona ustawień i przyciski okna po prawej), karty sidebara i kolejki o spójnych stylach, równe marginesy oraz wyśrodkowane ikony w przyciskach. Ustawienia zawierają dwuczęściowy panel O aplikacji z osobnymi polami Wersja/Build, twórcą BARTKU.EU oraz linkami do strony i GitHuba.

## Technologia

| Obszar | Szczegóły |
| --- | --- |
| Język | C# / .NET 10 |
| UI | Avalonia UI, własna ramka okna i kontrolki |
| Grafika | SkiaSharp (MIT) |
| Platforma | Windows 11 x64 desktop + Surface Go 2 (150%) |
| Build | `RC · Build 261230007`, Build ID `YYMMDDNNN` w `build-state.json` |
| Weryfikacja | Release build, automatyczne testy desktopowe i testy UI Avalonia.Headless na Linux; natywny Windows / Surface to bramka wydania |

## Uruchomienie

```powershell
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

Wymagany .NET 10 SDK do zbudowania oraz .NET 10 Desktop Runtime x64 dla opublikowanej aplikacji. Ustawienia (motyw, język, rozmiary ICO/PNG, przezroczystość, przycinanie) są zapisywane w `%APPDATA%\Pixicon\settings.json`. Język domyślny to angielski (US); polski jest dostępny w Ustawieniach.

## Budowanie i testy

```powershell
pwsh tools/build.ps1 -Phase RC
dotnet run --project tests/Pixicon.Desktop.Tests/Pixicon.Desktop.Tests.csproj -c Release --no-build
dotnet run --project tests/Pixicon.UiTests/Pixicon.UiTests.csproj -c Release --no-build
pwsh tools/publish.ps1 -Phase RC
pwsh tools/publish.ps1 -Phase RC -SelfContained
```

`tools/publish.ps1` tworzy framework-dependent `artifacts/Pixicon-RC-<BuildID>/`; z `-SelfContained` dodatkowo wariant self-contained `artifacts/Pixicon-RC-<BuildID>-self-contained/`. Po udanej publikacji starsze lokalne buildy są usuwane, tak aby w `artifacts/` zostawały tylko aktualny Build ID i dwa poprzednie (warianty jednego Build ID liczą się jako jeden build). Paczki milestonowe i GitHub Releases wymagają jawnej zgody właściciela; zatwierdzone paczki milestonowe są przechowywane w `artifacts/milestones/` i wyłączone z rotacji. `Releases/` nie jest już używane.

## Ograniczenia

- Główny bloker wydania to weryfikacja na fizycznym Windows 11 i Surface Go 2 przy 150% (skalowanie, natywna ramka okna, schowek, wejście). Testy headless nie sprawdzają tych elementów. Opublikowane paczki wydania to przenośne ZIP-y dla Windows x64 w wariantach framework-dependent i self-contained; RC pozostaje kandydatem przed RTM. Linux nie jest budowany; służy tylko do weryfikacji headless.

## Dokumentacja

[Project.md](Project.md) · [Release.md](Release.md) · [Structure.md](Structure.md) · [Github.md](Github.md) · [Design.md](Design.md) · [tools/README.md](tools/README.md) · [docs/handoff/AGENT_START_HERE.md](docs/handoff/AGENT_START_HERE.md)

## Licencja

MIT — zobacz [LICENSE](LICENSE). Przetwarzanie obrazów używa SkiaSharp na licencji MIT.

© 2026 BARTKU.EU · [bartku.eu](https://bartku.eu) · [github.bartku.eu](https://github.bartku.eu)
