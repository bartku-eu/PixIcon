# Pixicon — dalszy rozwój i backlog

> **Uwaga (stan bieżący, faza RC):** ten dokument jest historycznym snapshotem z linii 1.0.0 i nie opisuje obecnego wydawania. Obecna faza to RC z Build ID `YYMMDDNNN` w `build-state.json` (bez wersji semantycznych przed RTM), główny cel to Windows 11 x64 (desktop + Surface Go 2 przy 150%), a Linux jest odłożony po RTM. Testy są w `tests/`, narzędzia w `tools/`, lokalne artefakty w `artifacts/` (bez folderu `Releases/`). Aktualny stan opisują `Project.md`, `README.md`, `Structure.md` i `Release.md`.

Użytkownik określił istniejący stan jako RTM i rozpoczął testy. Poniższe pozycje są uporządkowaniem technicznych kontroli oraz wcześniej odłożonego pomysłu; nie oznaczają zgody na zmianę UX ani rozpoczęcia kolejnej wersji.

## P0 — po otrzymaniu zgłoszenia testowego

1. Odtworzyć problem na podstawie wersji/builda, systemu, DPI, języka/motywu i kroków użytkownika.
2. Sprawdzić małą, ograniczoną poprawkę w źródle; nie zmieniać działających modułów przy okazji.
3. Zbudować Release, wykonać adekwatną weryfikację funkcjonalną/wizualną, przygotować nową paczkę lokalnie lub zgodnie z zakresem zgłoszenia.

## P1 — weryfikacja przy zmianie odpowiedniego obszaru

- UI narożników/clipping: sprawdzić screenshot rzeczywistego okna na Windows w Light i Dark, z pustym preview i z obrazem; sprawdzić main/settings window oraz resize.
- Eksport: sprawdzić ICO w co najmniej typowym rozmiarze, alpha włączone/wyłączone, wczytanie kolejnego źródła i nieobsługiwany format. Nie ma obecnie zestawu testów automatycznych.
- Dystrybucja: potwierdzić uruchomienie framework-dependent paczki na docelowym czystym urządzeniu z właściwym .NET 10 Runtime oraz sprawdzić skrót `Releases/<App>-<version>/<App>.lnk` wskazujący na `App/<exe>`.
- Lokalizacja: sprawdzić Save/Cancel ustawień, ponowne uruchomienie z zapisanym locale oraz nieprzetłumaczone teksty pickera.

## P2 — odłożony pomysł UX

- Sidebarowy podgląd ikony zależny od wybranego rozmiaru. Przed wdrożeniem uzgodnić sposób prezentacji: ikona narysowana w natywnym rozmiarze (przy 1024 px wymagałaby skalowania UI i nie byłaby fizycznie 1024 DIP), czy zwykły podgląd w stałej ramce z etykietą wybranego rozmiaru. Użytkownik oznaczył to jako temat do rozważenia, nie do wdrażania.

## Dług techniczny do rozważenia dopiero w kontekście konkretnej potrzeby

- Brak testów jednostkowych/integracyjnych i testu kompletności kluczy locale.
- Walidacja wymiarów i zużycia pamięci przy dużych źródłach.
- Obsługa lub jawne ograniczenie animowanych/wielostronicowych formatów.
- Wielorozmiarowy ICO, jeśli użytkownik lub wymagania odbiorców tego zażądają. Obecnie eksport zawiera jeden wpis.
- Zlokalizowanie tytułu dialogu zapisu; jest obecnie wpisany po polsku na stałe.
- Możliwy błąd zapisu preferencji jest ignorowany; brak informacji dla użytkownika.
- Testy zgodności ICO 256–1024 px z docelowymi programami Windows.
- Podpis cyfrowy i dystrybucja szeroka nie są skonfigurowane. Lokalny certyfikat nie rozwiązuje automatycznie zaufania na innym urządzeniu — ewentualną dystrybucję/podpis uzgodnić osobno.

## Otwarte decyzje

- Czy wprowadzać odłożony podgląd sidebarowy zależny od rozdzielczości?
- Czy wymagane są animowane GIF-y lub wielostronicowe TIFF-y, czy mają być traktowane jako statyczne obrazy?
- Czy docelowy produkt ma pozostać jednym rozmiarem na plik ICO, czy kiedyś eksportować kilka wpisów?
- Czy po fazie testów użytkownik chce nową paczkę framework-dependent lokalnie, czy publikację self-contained/CI/GitHub Release? Obecne lokalne i CI formaty różnią się.

