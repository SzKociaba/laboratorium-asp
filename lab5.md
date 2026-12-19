Baza `gravity.db` nie jest w repozytorium (`*.db` w `.gitignore`) - przed uruchomieniem trzeba ją skopiować do `BookStore.Web/App_Data/`. Aplikację uruchamiamy z katalogu `BookStore.Web` (ścieżki do baz są względne).

## Część A

| Zapytanie | Wynik |
|---|---|
| book | 11127 |
| author | 9235 |
| publisher | 2264 |
| book_language | 27 |
| book_author | 17642 |
| książki bez autora | 1069 |
| książki w zamówieniach | 9546 |
| duplikaty Harpercollins | 884 „Children's”, 885 „Childrens” |

- `book` - wszystkie kolumny bez `NOT NULL`, FK `language_id` i `publisher_id`.
- `book_author` - klucz złożony `(book_id, author_id)`, relacja N:M.
- `order_line` - FK `book_id` → `book`, blokuje usuwanie zamawianych książek.

## Część B

- Kopia bazy w `App_Data/gravity.db`, łańcuch `"Gravity": "Data Source=App_Data/gravity.db"`.
- Scaffold wygenerował `Gravity/Models` (`Book`, `Author`, `Publisher`, `BookLanguage`) i `Gravity/Data/GravityContext.cs`, z ostrzeżeniem o kolumnie `isbn13` (typ `string?`).
- Po scaffoldzie projekt się nie kompilował: `Book` z Lab 4 nie miała przestrzeni nazw, a typ z globalnej przestrzeni ma pierwszeństwo przed `using BookStore.Web.Gravity.Models`. Dodano `namespace BookStore.Web.Models;` (również w `BookStoreMemory`). Migracje bez zmian (`has-pending-model-changes`).
- Po rejestracji `GravityContext`:
  - `dotnet ef migrations list` - *More than one DbContext was found. Specify which one to use.* - od teraz `--context BookDbContext`.
  - `BookDbContext` miał konstruktor z `DbContextOptions` - przy dwóch kontekstach błąd *The DbContextOptions passed to the BookDbContext constructor must be a DbContextOptions<BookDbContext>*. Poprawione na `DbContextOptions<BookDbContext>`.

### Zadanie B1

| Element schematu | Wynik w kodzie | Uwagi |
|---|---|---|
| `book_id`, `publisher_name` | `BookId`, `PublisherName` + `HasColumnName(...)` | PascalCase w C#, prawdziwa nazwa kolumny w Fluent API |
| kolumny bez `NOT NULL` | `string?`, `int?` | nawet tytuł jest opcjonalny - walidacja w C2 |
| `publication_date DATE` | `DateOnly?` | `HasColumnType("DATE")` |
| `book_author` | brak klasy, kolekcje `Book.Authors` i `Author.Books` | `UsingEntity<Dictionary<string, object>>("BookAuthor")` |
| `book_id INTEGER PRIMARY KEY` | `ValueGeneratedNever()` | EF wymagałby Id przy dodawaniu - C1 |
| klucze obce `NO ACTION` | `ClientSetNull` | EF zeruje FK tylko w załadowanych encjach - część G |
| `partial class`, `OnModelCreatingPartial` | miejsca na własny kod w osobnych plikach | przetrwają `scaffold --force` |
| `virtual` przy nawigacjach | EF może tworzyć klasy proxy | potrzebne do lazy loading - część F |

## Część C

- `GravityContext.Custom.cs` - `ValueGeneratedOnAdd()` dla kluczy 4 encji w `OnModelCreatingPartial`.
- `Metadata.cs` - `[ModelMetadataType]` z `[Display]`, `[Required]`, `[StringLength]` (i `[Isbn]` z Lab 2) dla `Book`, `Author`, `Publisher`, `BookLanguage`.
- 25 książek ma ISBN inny niż 13 cyfr (zera wiodące zgubione przy imporcie) - 24 z nich nie przejdą walidacji `[Isbn]` przy edycji.

## Część D

- Wariant CLI (D2). `dotnet-aspnet-codegenerator` 8.0 wymaga .NET 8, zainstalowany jest tylko .NET 9 - uruchamiany z `DOTNET_ROLL_FORWARD=Major`.
- W porównaniu z D3: widoki od razu trafiły do `Areas/Gravity/Views/<Kontroler>/` (z `-outDir`), przestrzeń nazw `BookStore.Web.Areas.Gravity.Controllers` i `[Area("Gravity")]` dodane przez generator.
- `_ViewImports.cshtml`, `_ViewStart.cshtml`, trasa `gravity-area` przed `admin-area`, link „Gravity” w menu (pozostałe linki miały już `asp-area=""`).

### Sprawdź

- /Gravity, /Gravity/Books, /Gravity/Authors, /Gravity/Publishers, /Gravity/BookLanguages - 200.
- /Gravity/BookLanguages/Create - formularz bez pola Id, nowy język dostał `language_id = 28`.
- /Gravity/Books/Create - etykiety po polsku, pusty tytuł - „Tytuł jest wymagany”.
- Na stronach obszaru link „Books” prowadzi do /Book, moduł z Lab 4 bez zmian.

## Część E

| # | Poprawka |
|---|---|
| 1 | `Index` ze stronicowaniem (20) i wyszukiwaniem po tytule i autorach (`LIKE`, `EXISTS`), `_Pager` « ‹ 1 / 557 › » - strona z 7,3 MB / ~4 s do 19 KB / 0,3 s |
| 2, 3 | `SelectList` z `LanguageName` / `PublisherName`, sortowanie po nazwie |
| 5 | `BookId` usunięte z `[Bind]` w `Create` |
| 7 | teksty widoków po polsku |

- `_context.Update(book)` - oznacza wszystkie kolumny jako zmienione, `UPDATE` ustawia każdą kolumnę. Pole, którego nie ma w formularzu (lub w `[Bind]`), zostanie nadpisane wartością domyślną (`null`). `FindAsync` + przepisanie pól (Lab 4) - EF porównuje wartości i `UPDATE` zawiera tylko zmienione kolumny, pola spoza formularza zostają.

## Część F

- `Details` z `AsNoTrackingWithIdentityResolution()`, `Include(...).ThenInclude(a => a.Books)`, `AsSplitQuery()` - 3 zapytania.
- Ze zwykłym `AsNoTracking()`:
```
The Include path 'Authors->Books' results in a cycle. Cycles are not allowed in no-tracking queries; either use a tracking query or remove the cycle.
```
- Lazy loading: pakiet `Microsoft.EntityFrameworkCore.Proxies`, przełącznik `"EfLazyLoading"` w `appsettings.json`.

| Wariant | Zapytania SQL dla 20 książek |
|---|---|
| Bez `Include`, bez lazy | 2 (`COUNT` + lista; autorzy puści) |
| Lazy loading (z `AsNoTracking`) | 62 = 2 + 20 × 3 (autorzy, język, wydawca dla każdej książki) |
| Lazy loading ze śledzeniem | 46 (powtarzające się języki i wydawcy nie są pobierane ponownie) |
| `Include` + `AsSplitQuery` | 3 (`COUNT` + książki z językiem i wydawcą + autorzy) |

- Eager (`Include`) - gdy wiadomo, że dane powiązane będą potrzebne (listy, szczegóły). Explicit (`Entry(...).Collection(...).LoadAsync()`) - gdy są potrzebne tylko czasem, zależnie od warunku. Lazy - wygodne przy długo żyjącym kontekście (aplikacje okienkowe).
- W aplikacjach webowych lazy wyłączamy: ukryte zapytania w widoku dają N+1 (62 zamiast 3), nie widać w kodzie, ile zapytań się wykona, a po zakończeniu żądania kontekst już nie istnieje.

## Część G

| # | Operacja | Wynik |
|---|---|---|
| 1 | usuń wydawcę 882 (113 książek) | `DbUpdateException`: *SQLite Error 19: 'FOREIGN KEY constraint failed'* |
| 2 | to samo z `Include(p => p.Books)` | usunięty; 113 × `UPDATE book SET publisher_id = NULL` - książki bez wydawcy |
| 3 | usuń książkę 6 (6 autorów, bez zamówień) | błąd FK `book_author` |
| 4 | jak 3, z `Include(b => b.Authors)` i `Authors.Clear()` | usunięta; 6 × `DELETE FROM book_author` + `DELETE FROM book`, autorzy zostają |
| 5 | usuń książkę 1 (zamówienia) | błąd FK `order_line` - komunikat „Nie można usunąć książki … – występuje w zamówieniach.”; wiersz `book_author` też został (transakcja `SaveChanges` wycofana) |

- Poprawiony `DeleteConfirmed` z `Authors.Clear()` i `catch (DbUpdateException)`, komunikat z `TempData["Error"]` na stronie szczegółów.
- Wydawcę lepiej blokować komunikatem - „odpięcie” po cichu zostawia 113 książek bez wydawcy. Regułę powinna określać definicja klucza w bazie (`NO ACTION` / `SET NULL` / `CASCADE`), bo obowiązuje każdego klienta (EF, ADO.NET, SQL). `ClientSetNull` działa tylko na załadowanych encjach, więc wynik zależy od tego, co jest w pamięci.

## Część H

- `Services/PublisherReportRepository.cs` - `SqliteConnection` / `SqliteCommand` / `SqliteDataReader`, rejestracja `AddScoped`. Zmiany dialektu: `LIMIT @top`, `'%' || @search || '%'`, `strftime('%Y', ...)`.
- /Gravity/Reports?search=harpercollins&top=20 - 20 wierszy, pierwszy: 882 HarperCollins, 113 książek, 1984–2019.
- Scalanie wydawców (`MergePublishersAsync`) w transakcji: `ExecuteScalar` (`COUNT(*)` zwraca `long` - `Convert.ToInt32`), `ExecuteNonQuery` dla `UPDATE` i `DELETE`, `CommitAsync`. Strona /Gravity/Reports/Merge, nieistniejący wydawca - `RollbackAsync` i komunikat.
- H4: połączenie EF (`GetDbConnection()`) nie zamykamy `using`, polecenie dołączamy do transakcji EF. Zmiany przez ADO.NET omijają `ChangeTracker` - śledzone encje mają stare wartości.

## Zadania do samodzielnego wykonania

### 1. Stronicowanie Authors i Publishers

`Select(a => new AuthorListItem(a.AuthorId, a.AuthorName, a.Books.Count))` - liczba książek bez wczytywania kolekcji:
```
SELECT "p"."publisher_id", "p"."publisher_name", (
    SELECT COUNT(*) FROM "book" AS "b" WHERE "p"."publisher_id" = "b"."publisher_id")
FROM "publisher" AS "p"
ORDER BY "p"."publisher_name", "p"."publisher_id"
LIMIT @__p_1 OFFSET @__p_0
```

### 2. Model zamówień

- `scaffold ... --table cust_order --table order_line --force` - nowe `CustOrder`, `OrderLine`, w `Book` kolekcja `OrderLines`. FK do `address`, `shipping_method`, `customer` pominięte (*Skipping foreign key ... principal table was not found*).
- `GravityContext.Custom.cs`, `Metadata.cs` i `ListItems.cs` przetrwały bez zmian (te same sumy MD5).
- Szczegóły książki: liczba zamówień i średnia cena (`COUNT`, `AVG` w SQL).

### 3. Odpinanie autora

`book.Authors.Remove(author)` + `SaveChangesAsync()`:
```
DELETE FROM "book_author"
WHERE "author_id" = @p0 AND "book_id" = @p1
RETURNING 1;
```
Autor i książka zostają, znika tylko powiązanie.

## Efekt do zaliczenia
- [x] Model i kontekst gravity w `Gravity/Models` i `Gravity/Data` (bez migracji), poprawki w plikach częściowych.
- [x] Obszar `Gravity` ze scaffoldingu dla książek, autorów, wydawców i języków; moduł *Książki* z Lab 4 bez zmian.
- [x] Lista książek ze stronicowaniem i wyszukiwaniem, szczegóły z autorami (`Include`/`ThenInclude`).
- [x] Raport ADO.NET z parametrami i scalanie wydawców w transakcji.

## Pytania kontrolne
1. Czym różni się Code First od Database First? Dlaczego dla `GravityContext` nie tworzymy migracji?
- Code First: klasy, potem schemat z migracji. Database First: istniejąca baza, klasy generowane scaffoldem. Schemat gravity należy do bazy - migracja próbowałaby utworzyć istniejące tabele. Po zmianie bazy generujemy model ponownie (`--force`).
2. Po co `partial` i `OnModelCreatingPartial`? Co się stanie z ręczną zmianą w `Book.cs` po `scaffold --force`?
- Własny kod w osobnych plikach, których generator nie dotyka. Ręczna zmiana w `Book.cs` zostanie nadpisana.
3. Jak EF modeluje `book_author`? Jak dodać lub usunąć powiązanie?
- Jako encję współdzieloną typu `Dictionary<string, object>` (`UsingEntity`), widoczną tylko przez kolekcje `Book.Authors` / `Author.Books`. Dodanie / usunięcie elementu kolekcji (załadowanej) daje `INSERT` / `DELETE` w `book_author`.
4. Co robi `[Area]` i `_ViewImports.cshtml` w obszarze?
- `[Area]` przypisuje kontroler do obszaru - bez niego /Gravity/Books daje 404, a widoki są szukane w `Views/`. `_ViewImports.cshtml` dodaje `using` i tag helpery - bez niego w HTML zostaje dosłownie `asp-action="…"`.
5. Czym jest problem N+1? Kiedy `AsSplitQuery`?
- 1 zapytanie o listę + N zapytań o dane powiązane każdego elementu. W logu widać serię takich samych zapytań różniących się parametrem (u nas 20 × `WHERE "p"."publisher_id" = @__p_0`). `AsSplitQuery` przy kilku `Include` kolekcji - zamiast jednego JOIN-a z iloczynem kartezjańskim osobne zapytanie na kolekcję.
6. Dlaczego `ClientSetNull` nie uchroniło przed błędem FK przy usuwaniu wydawcy?
- EF ustawia `NULL` tylko w śledzonych encjach zależnych. Książki nie były załadowane, a baza ma `NO ACTION`, więc `DELETE` naruszył klucz.
7. Role `SqlConnection`, `SqlCommand`, `SqlDataReader`? `ExecuteReader`, `ExecuteScalar`, `ExecuteNonQuery`?
- Połączenie z bazą, polecenie SQL z parametrami, odczyt wyniku wiersz po wierszu (tylko do przodu). Reader - wiele wierszy, Scalar - pierwsza kolumna pierwszego wiersza (`COUNT`), NonQuery - liczba zmienionych wierszy (`INSERT`, `UPDATE`, `DELETE`).
8. Dlaczego zamknięcie `SqlConnection` nie oznacza fizycznego rozłączenia?
- `Dispose` oddaje połączenie do puli, następne `Open` z tym samym łańcuchem bierze gotowe połączenie z puli bez kosztu nawiązywania.
9. Jak parametry chronią przed SQL injection? Dlaczego `SqlQuery($"…{x}…")` jest bezpieczne, a `CommandText = $"…{x}…"` nie?
- Wartość parametru jest przesyłana osobno i nigdy nie staje się częścią polecenia SQL. `SqlQuery` przyjmuje `FormattableString` i zamienia każde `{x}` na parametr; `CommandText` to zwykły `string` - wartość jest wklejana do tekstu polecenia.
