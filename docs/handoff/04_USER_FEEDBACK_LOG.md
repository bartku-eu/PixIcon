# Pixicon — dziennik uwag użytkownika

Zebrano z dotychczasowej historii pracy. To kontekst produktowy, nie lista zadań do automatycznego wdrożenia. Bieżący kod ma pierwszeństwo jako opis stanu.

## Funkcje i zachowanie

- Początkowe wymaganie: aplikacja C#/.NET Avalonia konwertująca obrazy do ICO; Windows, Fedora i Ubuntu, x64 Intel/AMD; drag-and-drop, podgląd, usuwanie, zastępowanie nowym obrazem, przełącznik alpha i wybór rozmiaru 16×16–1024×1024.
- Podgląd po wczytaniu ma zajmować ten sam obszar, który wcześniej pokazywał „Upuść obraz tutaj”; teksty empty state mają zniknąć. Przy obrazie ma być widoczny czerwony przycisk usuwania z ikoną i tekstem.
- Format wyjściowy ma być wyłącznie ICO, bez selektora formatów. Przycisk zapisu ma pełną szerokość sidebaru i poprawną ikonę; wybór rozmiaru także ma wypełniać sidebar.
- Rozważano pokazanie w sidebarze podglądu ikony w wybranej rozdzielczości. Użytkownik oznaczył to jako temat do rozważenia, nie do wdrażania w tamtej iteracji. **Wymaga ponownego potwierdzenia przed realizacją.**

## Układ i marka

- Sidebar ma sięgać od góry okna; logo/nazwa mogą jednocześnie stanowić obszar chwytu okna, jak w Promptly. Logo i nazwa miały być wyżej/niżej poprawiane względem referencyjnego zrzutu; aktualny układ kodu ma logo i nazwę w górnym rzędzie, gear po przeciwnej stronie.
- Logo Pixicon ma nie mieć białego tła ani niepotrzebnej żółtej obwódki; nazwa fioletowa, bez dopisku „Icon Converter”. W ustawieniach logo występuje w sekcji About.
- Ustawienia (Theme, Language, autor i wersja) są w oknie ustawień, otwieranym gear w sidebarze. Nie umieszczać statusu „Ready”, copyright ani wersji stale na dole sidebaru.
- Z głównej części usunięto dodatkowy nagłówek/opis podglądu, aby lepiej wykorzystać miejsce. Obszar podglądu ma być wycentrowany i reagować na rozmiar okna bez pasków przewijania.
- Kolorystyka: fiołkowy/fioletowy akcent, żółte obramowania okna i wnętrza; toggle i Save mają fioletowy akcent.
- Nagłówki i logo były korygowane na podstawie screenshotów. Przy dopasowywaniu wymiarów korzystaj z aktualnych zrzutów, nie zakładaj wcześniejszych pomiarów.

## Narożniki — powtarzający się problem

- Użytkownik kilkukrotnie zgłaszał, że tło/obraz wystaje poza obramowanie, a na narożnikach pozostaje szary kontur. Dotyczyło to głównego okna, obszaru wrzucania obrazu i okna ustawień, szczególnie w dark mode.
- Był to powtarzający się błąd odbioru po wcześniejszych próbach poprawy; nie raportuj jego naprawienia wyłącznie na podstawie obecności `ClipToBounds`, `RectangleGeometry` lub `SetWindowRgn`. Potrzebny jest screenshot/oględziny rzeczywistego UI po zmianie.

## Ustawienia i kontrolki

- Theme i Language muszą być w ustawieniach. Zmiana języka ma zastosować się dopiero po kliknięciu Zapisz; Cancel ma odrzucać pending wybór.
- Użytkownik zgłaszał wcześniejszy brak zmiany tekstów po zmianie języka; weryfikuj aktualizację bindingów, nie tylko zapis preferencji.
- Rozwijane listy miały wyglądać nowocześnie, nie legacy.
- Przycisk Save/Cancel w ustawieniach miał wyglądać symetrycznie: przyciski po prawej, równa optyczna przestrzeń między ikoną/tekstem i krawędziami. Wcześniej ich pozycja i centrowanie tekstu były zgłoszone jako błędne.
- W przeszłości Save było wyszarzone/niedziałające; current code wiąże jego aktywność z `HasImage`. Zweryfikuj przepływ zapisu po zmianach.
- Wcześniej przy Change występowała zielona kropka i źle umieszczona nazwa pliku; użytkownik nie chciał dodatkowej kropki. Aktualny XAML pokazuje nazwę pod przyciskiem Change.

## Dystrybucja i podpis

- Użytkownik zgłaszał problem z uruchomieniem EXE i SmartScreen. Rozważał podpis lokalnym certyfikatem, ale zwracał uwagę, że aplikacja ma działać na innych urządzeniach. Nie ma potwierdzenia, że certyfikat wdrożono; obecny kod nie konfiguruje podpisu.
- Wcześniej zamówiono Windows-only Release, framework-dependent, zwykły folder (bez ZIP), bo na docelowym urządzeniu jest .NET Runtime. Układ ustalony na końcu: `Releases/<App>-<version>/App` plus skrót `.lnk` bezpośrednio w folderze wersji obok `App`.
- Użytkownik wcześniej prosił o aktualizowanie repo przy release/testach. Przy jednej konkretnej paczce jawnie wyłączył aktualizację GitHub, bo chodziło tylko o lokalne porządki bez zmian kodu. Każde przyszłe zadanie rozstrzygaj według aktualnego zakresu i najnowszego polecenia.
- Użytkownik uznał stan aplikacji za RTM i rozpoczął fazę testów. To nie gwarantuje, że nie ma wad; nie dopisuj features do backlogu jako uzgodnionych.

## Preferencje komunikacyjne

- Użytkownik dostarcza screenshoty i oczekuje poprawki odnoszącej się do widocznego efektu; przy regresjach nie powtarzaj zapewnień bez weryfikacji.
- Komunikuj konkretnie, co poprawiono i jak sprawdzono. Oddziel weryfikację kodu od weryfikacji wizualnej.
- Nie pytaj ponownie o decyzje, które użytkownik już jednoznacznie podjął; pytaj przy nowych, istotnych decyzjach produktu.

