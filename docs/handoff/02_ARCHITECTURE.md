# Pixicon — architektura i decyzje projektowe

> **Uwaga (stan bieżący, faza RC):** ten dokument jest historycznym snapshotem z linii 1.0.0 i nie opisuje obecnego wydawania. Obecna faza to RC z Build ID `YYMMDDNNN` w `build-state.json` (bez wersji semantycznych przed RTM), główny cel to Windows 11 x64 (desktop + Surface Go 2 przy 150%), a Linux jest odłożony po RTM. Testy są w `tests/`, narzędzia w `tools/`, lokalne artefakty w `artifacts/` (bez folderu `Releases/`). Aktualny stan opisują `Project.md`, `README.md`, `Structure.md` i `Release.md`.

## Warstwy i przepływ danych

1. `Program.Main` buduje aplikację Avalonia z platformą wykrywaną przez Avalonia i fontem Inter. `App` tworzy `MainWindow` dla desktop lifetime.
2. `MainWindow` tworzy `MainWindowViewModel`, ustawia bindingi i podpina obsługę drop/picker, ustawień, eksportu oraz rozmiaru i kształtu okna.
3. Obraz jest dekodowany do `Avalonia.Media.Imaging.Bitmap` dla podglądu. ViewModel przechowuje bitmapę i ścieżkę źródłową. Po wczytaniu zastępczego pliku poprzednia bitmapa jest zwalniana; usunięcie czyści oba pola.
4. Widok główny wiąże właściwości ViewModelu z interfejsem; `ObservableObject` zapewnia `INotifyPropertyChanged`. Lokalizowane teksty pochodzą z singletonu `LocalizationService`.
5. `IconExportService` ponownie dekoduje obraz źródłowy przez SkiaSharp, tworzy kwadratowy canvas, dopasowuje i centruje obraz, a następnie zapisuje jeden wpis ICO z PNG payload. Token anulowania jest sprawdzany przed etapami IO/kodowania; eksportu nie ma osobnego UI anulowania.
6. Preferencje są obiektem `UserPreferences`; `PreferencesStore` odczytuje i zapisuje je jako JSON. ThemeManager ustawia `Application.RequestedThemeVariant`.
7. CI w `.github/workflows/build.yml` uruchamia restore/build i publikuje osobne RID `win-x64` i `linux-x64` jako self-contained.

## Podział odpowiedzialności w kodzie

- XAML (`MainWindow.axaml`, `SettingsWindow.axaml`, `App.axaml`) określa UI, bindingi, style, resource keys i palety Light/Dark.
- Code-behind obsługuje zdarzenia interakcji i operacje platformy (file picker, drag/drop, sterowanie/resize oknem).
- ViewModel zarządza stanem ekranu i logiką preferencji, ale nie jest całkowicie niezależny od widoku: niektóre operacje i statusy inicjuje code-behind.
- `IconExportService` jest statycznym serwisem bez DI.
- Nie ma kontenera DI, warstwy domenowej ani osobnego repozytorium danych; dla małej aplikacji logika jest celowo bezpośrednia.

## Decyzje i konwencje

- Nazwy klas i właściwości są po angielsku; polski i en-US tekst interfejsu jest w osobnych JSON-ach.
- Locale kodowane jest nazwą pliku (`pl-PL.json`, `en-US.json`). Dany JSON musi zawierać `language.name`; nieznane klucze w UI zwracają sam klucz.
- Właściwości preferencji `IconSize` i `PreserveAlpha` zapisują się przy zmianie. Motyw i język są „pending” do Save w oknie ustawień; Cancel/close przywraca ich poprzednie wartości.
- Podgląd źródła, a nie buforu eksportowego, pokazuje bitmapę w małej kontrolce bocznej.
- Wybór formatu outputu nie istnieje w UI: ścieżka zapisu filtruje `.ico`; serwis ma też gałąź PNG, gdyby wywołano go z innym rozszerzeniem.
- Nowy obraz zastępuje stary, nie jest dodawany do kolekcji.
- Custom window chrome wykorzystuje `WindowDecorations=None`, rozszerzenie obszaru klienta i `WindowDecorationProperties`. Resize jest obsługiwany przez `BeginResizeDrag`.
- Clip kontrolki Avalonia ogranicza zawartość do rounded rectangle. Windows-only `SetWindowRgn` ogranicza natywny obrys okna. Kod pomija P/Invoke poza Windows; linuxowy wygląd zależy od backendu/kompozytora.

## Pułapki i dług techniczny

- Historia pracy zawierała wielokrotne zgłoszenia wystającego szarego obrysu/tła przy zaokrąglonych narożnikach. Obecny kod ma kilka nakładających się mechanizmów clippingu. Przy zmianach UI sprawdź obraz rzeczywistego okna na Windows, w tym narożniki okna głównego, popup/drop obszaru i okna ustawień; sam build nie dowodzi poprawności wizualnej.
- `RoundedWindowRegion` zależy od Win32 `SetWindowRgn`, `GetWindowRect`, `CreateRoundRectRgn`; zmiany w DPI, skalowaniu lub chrome wymagają ostrożności.
- Plik ICO ma pojedynczy obrazek i pojedynczy wpis, również dla 256/512/1024. Rozmiar 1024 w ICO może nie być praktycznie obsługiwany przez wszystkie programy systemowe — kompatybilność konsumentów **[DO WERYFIKACJI]**.
- `IconExportService` czyta całość źródła do pamięci bitmapy i całe PNG do tablicy bajtów przy budowie nagłówka ICO. Bardzo duże źródła mogą zwiększyć użycie pamięci. Nie ma walidacji maksymalnych wymiarów wejściowych.
- Save dialog w `MainWindow.axaml.cs` ma tytuł po polsku na stałe. Warto zlokalizować go przy kolejnej zmianie tłumaczeń.
- Zapis preferencji nie sygnalizuje błędu; użytkownik może nie wiedzieć, że zmiana nie przetrwa restartu.
- `PreferencesStore` łapie wybrane wyjątki IO/JSON, ale ustawienia są bez wersjonowania/migracji schematu.
- Przy dodawaniu kluczy językowych aktualizuj oba JSON-y. Brak testu sprawdzającego kompletność kluczy.
- Framework-dependent `Releases/` działa tylko przy zainstalowanym zgodnym .NET 10 Runtime. Workflow CI publikuje inną, self-contained paczkę.
- Użytkownik zgłaszał problem z uruchamianiem/SmartScreen i omawiał lokalne podpisy. W projekcie nie ma konfiguracji certyfikatu/podpisu. Nie zakładaj, że lokalny certyfikat będzie zaufany na innym urządzeniu.

