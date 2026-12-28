# Pixicon — instrukcja startowa dla agenta

> **Uwaga (stan bieżący, faza RC):** ten dokument jest historycznym snapshotem z linii 1.0.0 i nie opisuje obecnego wydawania. Obecna faza to RC z Build ID `YYMMDDNNN` w `build-state.json` (bez wersji semantycznych przed RTM), główny cel to Windows 11 x64 (desktop + Surface Go 2 przy 150%), a Linux jest odłożony po RTM. Testy są w `tests/`, narzędzia w `tools/`, lokalne artefakty w `artifacts/` (bez folderu `Releases/`). Aktualny stan opisują `Project.md`, `README.md`, `Structure.md` i `Release.md`.

## Czytaj w tej kolejności

1. `AGENT_START_HERE.md` — stan i pierwsze czynności.
2. `01_APP_OVERVIEW.md` — funkcje, środowisko, build i układ plików.
3. `02_ARCHITECTURE.md` — przepływ aplikacji i techniczne pułapki.
4. `03_AGENT_WORKFLOW.md` — zasady zmian i weryfikacji.
5. `04_USER_FEEDBACK_LOG.md` — wymagania i wcześniejsze regresje UX.
6. `05_ROADMAP_AND_NEXT_STEPS.md` — tematy odłożone i kontrole dla kolejnych zgłoszeń.

## Stan przekazania

- Repozytorium: Pixicon, projekt C#/.NET 10 + Avalonia 12.1.4.
- Wersja projektu: `1.0.0`. Użytkownik uznał stan za RTM i rozpoczął testowanie.
- Główne funkcje w kodzie: pojedynczy obraz, drop/picker, podgląd proporcji, ICO z jednym wpisem, alpha, ustawienia locale/motywu.
- Lokalne Windows FDD: `Releases/Pixicon-1.0.0/`, aplikacja w `App/`, skrót `Pixicon.lnk` bezpośrednio obok `App`.
- Paczka wymaga .NET 10 Runtime. CI tworzy inne paczki: self-contained ZIP Windows i TAR.GZ Linux.
- Główna nierozwiązana ostrożność UX: użytkownik wielokrotnie zgłaszał wystające/ szare narożniki; nie ogłaszaj ich naprawienia bez zrzutu/oględzin.
- Pomysł sidebarowego podglądu zależnego od rozmiaru został odłożony przez użytkownika; nie wdrażaj bez nowego potwierdzenia.

## Na dzień dobry

1. Ustal aktualną ścieżkę repozytorium (może być przeniesione), branch, `git status --short` i ostatni commit. Nie czyść ani nie nadpisuj cudzych niezacommitowanych plików.
2. Porównaj dokumentację z bieżącymi plikami projektu; jeśli repo zmieniło się po jej sporządzeniu, popraw fakty w oparciu o kod.
3. Sprawdź dostępność .NET 10 SDK tylko wtedy, gdy wymagane jest budowanie/weryfikacja. Przy pracy nad kodem użyj `dotnet build Pixicon.sln -c Release`; repo nie zawiera test project.
4. Zidentyfikuj dokładne zgłoszenie użytkownika. Jeśli dotyczy UI, poproś o screenshot tylko gdy brak potrzebnego materiału i nie da się samodzielnie odtworzyć widoku; jeśli dotyczy paczki, sprawdź FDD/self-contained i ścieżkę skrótu.

## Pierwszy krok po przejęciu

Nie dodawaj funkcji z roadmapy z własnej inicjatywy. Zacznij od sprawdzenia aktualnego `git status` i plików, potem odpowiedz na bieżące zgłoszenie testowe użytkownika. Jeśli nie ma nowego zgłoszenia poza samym przekazaniem projektu, nie wprowadzaj zmian; przygotuj krótkie potwierdzenie stanu i poproś o pierwszy wynik testów.

