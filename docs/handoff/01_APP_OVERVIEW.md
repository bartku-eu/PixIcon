# Pixicon — przegląd aplikacji

> **Uwaga (stan bieżący, faza RC):** ten dokument jest historycznym snapshotem z linii 1.0.0 i nie opisuje obecnego wydawania. Obecna faza to RC z Build ID `YYMMDDNNN` w `build-state.json` (bez wersji semantycznych przed RTM), główny cel to Windows 11 x64 (desktop + Surface Go 2 przy 150%), a Linux jest odłożony po RTM. Testy są w `tests/`, narzędzia w `tools/`, lokalne artefakty w `artifacts/` (bez folderu `Releases/`). Aktualny stan opisują `Project.md`, `README.md`, `Structure.md` i `Release.md`.

Stan opisany na podstawie repozytorium i lokalnej paczki `Releases/Pixicon-1.0.0` z 2026-11-19. Jeśli stan plików zmieni się po tej dacie, zweryfikuj go przed dalszymi pracami.

## Cel i zakres

Pixicon to desktopowy konwerter obrazów rastrowych do plików `.ico`. Interfejs i pipeline są napisane w C#/.NET 10 z Avalonia UI. Projekt deklaruje obsługę Windows oraz Linux (Fedora/Ubuntu) x64; lokalnie przygotowana paczka testowa jest wyłącznie Windows x64.

## Funkcje obecne w kodzie

- Wczytanie jednego obrazu przez przeciągnięcie do obszaru podglądu lub przez systemowy picker. Wczytanie kolejnego zastępuje poprzedni obraz.
- Akceptowane rozszerzenia: PNG, JPG/JPEG, WEBP, BMP, GIF, TIF/TIFF. Rzeczywista obsługa wariantów wielostronicowych i animowanych nie jest określona w kodzie aplikacji — **[DO WERYFIKACJI]**.
- Podgląd zajmuje sekcję upuszczania. Ramka zmienia rozmiar względem proporcji źródła; jej wymiary są ograniczone rozmiarem obszaru klienta. Przycisk usuwania występuje tylko przy załadowanym obrazie.
- Rozmiary wyjściowe: 16, 24, 32, 48, 64, 128, 256, 512 i 1024 px. Eksport `.ico` tworzy jeden wpis ICO o wybranym rozmiarze, z zawartością PNG.
- Skala obrazu zachowuje proporcje i centruje obraz na kwadratowym płótnie. Opcja alpha (domyślnie włączona) zachowuje przezroczystość; po wyłączeniu tło płótna jest białe.
- Ustawienia motywu System/Jasny/Ciemny i języka Polski/English (US). Interfejs ma angielski jako domyślny język.
- Ustawienie rozmiaru ikony i alpha zapisuje się od razu; motyw i język są wybierane w oknie ustawień i stosowane przyciskiem Zapisz.
- W ustawieniach wyświetlane są nazwa, copyright `Bartku Software` oraz wersja assembly.
- Główne i ustawień okno mają własny nagłówek/przyciski sterujące, fioletowo-żółtą paletę oraz zaokrąglane obramowania.

## Częściowe zachowanie, ograniczenia i niezaimplementowane elementy

- Brak projektu testowego w repozytorium; nie ma tu testów automatycznych ani osobnego lintera.
- Podgląd w sidebarze pokazuje źródło przeskalowane do kontrolki 34×34 DIP. Nie jest to wierny podgląd eksportowanego pliku w natywnej rozdzielczości. Pomysł wyświetlania według rozmiaru wyjściowego został wcześniej oznaczony przez użytkownika jako temat do rozważenia, nie do wdrożenia.
- Wybór pliku eksportowego jest ICO-only w UI. Picker ma jednak polski, zakodowany na stałe tytuł `Zapisz ikonę`; angielski wariant tego tytułu nie jest lokalizowany.
- Zaimplementowano tylko pojedynczy obraz w jednym rozmiarze ICO, nie zestaw wielu rozmiarów w jednym pliku.
- W kodzie nie ma konfiguracji podpisu cyfrowego aplikacji. Plik manifestu ustawia `asInvoker`; nie żąda podniesienia uprawnień.
- Poza kodem nie ma osobnego systemu konfiguracji, zmiennych środowiskowych, pliku `.env` ani bazy danych.

## Stos i zależności

- Target: `net10.0`, wersja projektu `1.0.0`, nullable reference types i implicit usings włączone.
- Avalonia `12.1.4`: `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`.
- `SkiaSharp 3.119.4` do dekodowania, skalowania i kodowania obrazów.
- Windows AppHost zawiera ikonę z `src/Pixicon.Desktop/pixicon.ico`; PNG jest używany w UI.
- Zależności NuGet deklarowane są w `src/Pixicon.Desktop/Pixicon.Desktop.csproj`. Nie ma lockfile.

## Konfiguracja i ustawienia użytkownika

`UserPreferences` przechowuje motyw, język, rozmiar ikony i alpha. `PreferencesStore` zapisuje JSON pod ścieżką z `Environment.SpecialFolder.ApplicationData`, w podfolderze `Pixicon/settings.json` (na Windows: `%APPDATA%\Pixicon\settings.json`). Brak lub błędny plik ustawień jest obsługiwany wartościami domyślnymi. Nieudany zapis jest ignorowany, więc aplikacja może działać z ustawieniami tylko w pamięci.

Nie są wymagane własne zmienne środowiskowe.

## Budowanie i uruchamianie

Wymagany SDK: .NET 10. Polecenia z katalogu głównego repozytorium:

```powershell
dotnet restore Pixicon.sln
dotnet build Pixicon.sln --configuration Release
dotnet run --project src/Pixicon.Desktop/Pixicon.Desktop.csproj
```

Publikacja framework-dependent dla Windows x64:

```powershell
dotnet publish src/Pixicon.Desktop/Pixicon.Desktop.csproj --configuration Release --runtime win-x64 --self-contained false --output Releases/Pixicon-1.0.0/App
```

Framework-dependent paczka wymaga .NET 10 Runtime na komputerze docelowym. Sam `dotnet publish` nie tworzy skrótu Windows. Bieżący lokalny układ paczki to `Releases/Pixicon-1.0.0/App/` z plikami publikacji oraz `Releases/Pixicon-1.0.0/Pixicon.lnk` wskazujący `App/Pixicon.Desktop.exe`.

README i workflow CI pokazują też publikację self-contained. Nie są one zgodne z lokalną paczką FDD i nie należy zakładać, że CI produkuje tę samą paczkę co `Releases/`.

## Kluczowe katalogi i pliki

- `Pixicon.sln` — solution z pojedynczym projektem desktopowym.
- `src/Pixicon.Desktop/Pixicon.Desktop.csproj` — target framework, wersja, ikona, zależności i kopiowanie tłumaczeń.
- `src/Pixicon.Desktop/Program.cs`, `App.axaml`, `App.axaml.cs` — punkt startu Avalonia i zasoby/kolory/style.
- `MainWindow.axaml`, `MainWindow.axaml.cs` — główny interfejs, drag-and-drop, picker, zapis pliku, rozmiar podglądu i obsługa okna.
- `SettingsWindow.axaml`, `SettingsWindow.axaml.cs` — okno ustawień i zapis/anulowanie zmian motywu/języka.
- `ViewModels/MainWindowViewModel.cs` — stan obrazu, rozmiar, alpha, statusy, lokalizowane bindingi i ustawienia tymczasowe.
- `Services/IconExportService.cs` — dekodowanie przez SkiaSharp, skalowanie i zapis ICO/PNG.
- `Services/RoundedWindowRegion.cs` — Windows-only P/Invoke region zaokrąglonego okna.
- `Settings/LocalizationService.cs`, `ThemeManager.cs`, `UserPreferences.cs` — tłumaczenia, motyw, trwałe preferencje.
- `Infrastructure/ObservableObject.cs`, `RelayCommand.cs` — lekkie elementy infrastruktury MVVM; użycie `RelayCommand` **[DO WERYFIKACJI]** przed jego usuwaniem.
- `Resources/Languages/en-US.json`, `pl-PL.json` — słowniki UI. Nowe języki: JSON z kodem locale jako nazwą pliku oraz kluczem `language.name`; pliki są kopiowane do output/publish.
- `pixicon.ico`, `pixicon.png`, `app.manifest` — ikony i manifest Windows.
- `.github/workflows/build.yml` — CI Windows/Linux x64; publikuje self-contained, tworzy ZIP/TAR.GZ, a opublikowany GitHub Release dostaje assety.
- `Releases/Pixicon-1.0.0/` — lokalna paczka Windows FDD, nie jest częścią outputu CI.

