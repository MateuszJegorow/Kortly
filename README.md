# Kortly

Aplikacja do rezerwowania kortów tenisowych w fikcyjnym klubie w Chorzowie. Gość może porównać ceny i sprawdzić, o której godzinie zagra. Po zalogowaniu gracz zgłasza rezerwację, a administrator klubu podejmuje decyzję w osobnym panelu.

Projekt semestralny z przedmiotu Programowanie aplikacji internetowych MVC. Mateusz Jegorow, Uniwersytet WSB Merito Chorzów, rok 4, semestr 7.

[Sprawozdanie w Wordzie](dokumentacja/Sprawozdanie%20-%20Mateusz%20Jegorow.docx) · [Film demonstracyjny z polskimi napisami](dokumentacja/Kortly%20-%20demo.mp4)

## Uruchomienie

Potrzebny jest .NET 10 SDK. Pierwsze uruchomienie wymaga pobrania pakietów NuGet. Na Windows możesz użyć pliku `Uruchom.cmd`. W terminalu, z katalogu zawierającego `Kortly.sln`, wystarczy wykonać polecenie

```sh
dotnet run --project Kortly
```

Otwórz [localhost na porcie 5180](http://localhost:5180). Żeby zatrzymać aplikację, naciśnij Ctrl+C w terminalu.

EF Core przy starcie stosuje migracje i zakłada lokalną bazę SQLite. Jeśli w bazie nie ma kortów, aplikacja dodaje trzy przykładowe korty i grafik na 30 dni. Terminy są podane w czasie polskim. Od godz. 16.00 terminarz domyślnie pokazuje następny dzień. Nadal można wybrać dzisiejszy wieczór.

## Konta do prezentacji

| Rola | Adres e-mail | Hasło |
| --- | --- | --- |
| Gracz (User) | gracz@kortly.test | `KortGracz!26` |
| Administrator (Admin) | admin@kortly.test | `KortAdmin!26` |

Konta i przykładowe rezerwacje powstają wyłącznie w środowisku `Development` z bazą `kortly-demo.db`. Rejestracja tworzy zwykłe konto gracza. W środowisku `Production` aplikacja używa osobnego pliku `kortly.db`. Pierwsze konto administratora można utworzyć przy uruchomieniu przez zmienne środowiskowe `Admin__Email` i `Admin__Password`.

## Jak sprawdzić obie role

1. Zaloguj się jako gracz. Zmień datę i kliknij wolną godzinę przy wybranym korcie. Podaj przykładowy telefon, np. 500 100 200, i wyślij formularz.
2. Otwórz prywatne okno przeglądarki. Zaloguj się jako administrator i w [panelu klubu](http://localhost:5180/Admin) zatwierdź lub odrzuć zgłoszenie.
3. Wróć do pierwszego okna i odśwież „Moje rezerwacje”. Po edycji zgłoszenie trafi ponownie do zatwierdzenia. Anulowanie zwalnia godzinę i pozostawia wpis w historii.
4. W panelu administratora dodaj kort, a w zakładce „Terminy” utwórz kilka kolejnych godzin. Sprawdź w terminarzu, czy gracz może je wybrać.

## Budowa projektu

- `Kortly/Models` i `Kortly/Data` zawierają modele, kontekst EF Core, migrację i dane początkowe. Jeden kort (`Service`) ma wiele godzin gry (`TimeSlot`). Każda rezerwacja (`Reservation`) wskazuje konkretny termin oraz konto gracza (`AppUser`).
- `Kortly/Controllers`, `ViewModels` i `Views` obsługują terminarz, konto i rezerwacje. ASP.NET Core Identity odpowiada za logowanie i role. Kontroler sprawdza właściciela każdej edytowanej rezerwacji.
- `Kortly/Areas/Admin` zawiera panel administratora, statystyki, zarządzanie kortami, grafikiem i zgłoszeniami.
- `Kortly/wwwroot` zawiera własne style, grafiki i JavaScript. Po zmianie dnia funkcja `fetch` pobiera z `/Home/Availability` fragment HTML wygenerowany w widoku Razor `_Courts`. Bezpośrednie odnośniki do poszczególnych dni działają też bez AJAX.

Jedna rezerwacja obejmuje 60 minut. Unikatowy indeks w SQLite pozwala na tylko jedną rezerwację ze statusem `Pending` albo `Approved` dla danego terminu. Wpisy ze statusem `Rejected` i `Cancelled` można zachować w historii. Administrator może wycofać kort z historią do archiwum, gdy zakończą się wszystkie aktywne rezerwacje.

## Testy

```sh
dotnet test Kortly.sln -c Release
```

Testy z projektu `Kortly.Tests` uruchamiają aplikację z osobnymi tymczasowymi bazami SQLite. Sprawdzają między innymi uprawnienia, konflikt dwóch zgłoszeń, zwalnianie godzin, walidację, edycję i nieaktualne formularze.

## Zasoby

Aplikacja używa lokalnych plików czcionki [Manrope](Kortly/wwwroot/fonts/Manrope-LICENSE.txt) oraz ikon [Lucide](Kortly/wwwroot/images/Lucide-LICENSE.txt). Zdjęcia kortów są ilustracjami fikcyjnego klubu.
