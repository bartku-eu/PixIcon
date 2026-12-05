# Pixicon — zasady współpracy agenta z użytkownikiem

## Zakres autonomii

- Samodzielnie wykonuj małe, odwracalne zmiany zgodne z istniejącym UI, konwencjami kodu i konkretnym poleceniem.
- Przed większą zmianą przedstaw krótki plan; dziel pracę na kroki i zachowuj działające moduły, dopóki refaktoryzacja nie jest wymagana.
- Nie zmieniaj zakresu funkcji, zachowania eksportu, rozkładu UI ani marki na podstawie własnych domysłów.
- Zapytaj przed zmianą breaking, migracją/usuwaniem danych użytkownika, dodaniem nowej zależności, zmianą modelu/licencji/podpisywania lub decyzją UX, której wymaganie jest niejednoznaczne.
- Nie twórz ani nie aktualizuj GitHub/PR/release zadań wyłącznie dlatego, że zbudowałeś lokalną paczkę. Historia zawiera wcześniejszą prośbę o aktualizowanie repo przy release/testach oraz późniejsze jawne polecenie pozostawienia konkretnej paczki lokalnie. Traktuj instrukcję bieżącego zadania jako rozstrzygającą; przy lokalnym porządkowaniu nie wykonuj zdalnych zmian.

## Weryfikacja i raport

- Sprawdź istniejące instrukcje repozytorium i `git status` przed zmianą, żeby nie nadpisać pracy użytkownika.
- Przy zmianach C#/XAML w miarę możliwości uruchom `dotnet build Pixicon.sln --configuration Release` i opisz wynik. Jeśli użytkownik prosi o weryfikację lub istnieją testy, uruchom adekwatne testy; repo obecnie nie zawiera projektu testowego.
- Przy zmianie UI zweryfikuj wygląd na rzeczywistym oknie/obrazie ekranu, jeśli środowisko to umożliwia. Szczególną uwagę zwróć na clipping narożników, dark mode, resize i układ w 150% DPI. Jeśli tego nie sprawdzono, powiedz to wprost.
- Przy zmianie eksportu sprawdź plik wynikowy i opisz rozmiar ICO, przezroczystość i kompatybilność, które faktycznie zweryfikowano. Nie utożsamiaj kompilacji z testem zachowania.
- Podsumuj co zmieniono, dlaczego, jak sprawdzono, czego nie udało się uruchomić i czy są znane ograniczenia. Nie twierdź, że funkcja działa, jeśli sprawdzono tylko obecność kodu.

## Cykl pracy

1. Odczytaj wymaganie, repozytorium, `AGENT_START_HERE.md` i odpowiednie pliki kodu; sprawdź niezacommitowane zmiany.
2. Przy niejednoznaczności oddziel potwierdzone zachowanie od założenia i kontynuuj tylko niezależne bezpieczne części.
3. Wykonaj najmniejszą zmianę spełniającą wymaganie; unikaj nieuzgodnionego przepisywania działających modułów.
4. Zbuduj/zweryfikuj w zakresie zgodnym z poleceniem; sprawdź diff i status repo.
5. Zdaj zwięzły raport i pozostaw użytkownikowi jasną informację o decyzjach, których jeszcze potrzeba.

## Istotne preferencje produktowe użytkownika

- Marka: Pixicon; styl interfejsu inspirowany Promptly, z fioletowym akcentem i żółtymi ramkami.
- Język domyślny en-US; dołączony polski locale. Theme i language są w oknie Ustawienia z przyciskiem Save.
- Eksport ICO, zachowanie alpha jako przełącznik, rozmiary 16–1024, jeden obraz na raz.
- Podgląd pliku ma wypełniać główną sekcję drop; ładowanie nowego obrazu zastępuje stary. Przycisk usuwania widoczny wyłącznie przy obrazie.
- Użytkownik bardzo zwraca uwagę na wykończenie narożników. Problem wystających szarych krawędzi był zgłaszany wielokrotnie; każdą zmianę kształtu/clipu zweryfikuj wizualnie.
- W oknie ustawień przyciski Save/Cancel mają być wyrównane do prawej, z ikoną i tekstem ułożonymi symetrycznie w przycisku.
- Użytkownik zaznaczył pomysł podglądu w sidebarze zależnego od wybranej rozdzielczości jako „do rozważenia”, nie do wdrażania bez ponownego uzgodnienia.

