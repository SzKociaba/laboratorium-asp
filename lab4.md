## Część A

- Pakiety `Microsoft.EntityFrameworkCore.Sqlite` i `Microsoft.EntityFrameworkCore.Design` w wersji 8.*
- Narzędzie `dotnet-ef` 8.0.34 w lokalnym manifeście `.config/dotnet-tools.json`

## Część B

- Encja `Book` z atrybutami `[Required]` i `[StringLength]` (Title, Isbn, Author)
- `BookDbContext` z precyzją ceny (10,2), unikalnym indeksem na ISBN i danymi startowymi `HasData`
- Łańcuch połączenia `Data Source=bookstore.db` w `appsettings.json`, rejestracja przez `GetConnectionString("Default")`

## Część C

- Migracja `InitialCreate` zawiera `CreateTable` (tabela `Books`), `InsertData` (3 książki startowe) i `CreateIndex` (unikalny `IX_Books_Isbn`).
- W bazie są tabele `Books` oraz `__EFMigrationsHistory` z wpisami zastosowanych migracji.
- Migracja `BookConstraints` po dodaniu `[StringLength]` jest pusta - w SQLite tekst to zawsze `TEXT`, więc schemat się nie zmienia, aktualizuje się tylko snapshot modelu.
- Migracja `AddPublisher`:
`AddColumn<string>("Publisher", nullable: true)` + `UpdateData` dla książek z `HasData`. Po `database update` w tabeli pojawia się kolumna `Publisher`. Po `dotnet ef database update BookConstraints` kolumna znika (SQLite nie ma `DROP COLUMN` w starszych wersjach, EF przebudowuje tabelę), wpis znika z `__EFMigrationsHistory`. Następnie `dotnet ef migrations remove` usuwa pliki migracji.
- Logowanie SQL: `"Microsoft.EntityFrameworkCore.Database.Command": "Information"`

## Część D

### Zadanie D1

Po zmianie na `AddSingleton` aplikacja nie startuje:
```
Cannot consume scoped service 'BookStore.Web.Models.Ef.BookDbContext' from singleton 'BookStore.Web.Models.IBookService'.
```
W trybie Development kontener sprawdza zakresy przy starcie. Singleton żyje przez cały czas działania aplikacji, a `DbContext` jest scoped (jeden na żądanie) - singleton trzymałby jeden `DbContext` dla wszystkich żądań, który nie jest bezpieczny wielowątkowo. Przywrócono `AddScoped`.

### Zadanie D2

Kontroler zależy od interfejsu, a nie od konkretnej technologii dostępu do danych. Kontroler nie wie nic o EF Core, a sposób przechowywania danych można zmienić bez zmian w kontrolerze. W testach (Lab 7) można podstawić atrapę `IBookService` (np. listę w pamięci albo mock) i testować kontroler bez bazy danych.

## Część E

| Akcja | Metoda | Uwagi |
|---|---|---|
| Index(page, pageSize, search, sort, dir) | GET | stronicowanie, wyszukiwanie, sortowanie |
| Details(id) | GET | `NotFound()` gdy brak |
| Create / Create(vm) | GET / POST | walidacja, unikalny ISBN, PRG, `TempData` |
| Edit(id) / Edit(id, vm) | GET / POST | `id != vm.Id` - 400, unikalny ISBN (`IsbnExistsAsync(isbn, excludeId)`) |
| Delete(id) / DeleteConfirmed(id) | GET / POST | `[ActionName("Delete")]` na wersji POST |

- W `Edit(int id, vm)` parametr `id` musi mieć `[FromRoute]`. Model binding szuka najpierw w polach formularza, więc bez tego `id` dostawał wartość z ukrytego pola `Id` i warunek `id != vm.Id` nigdy nie był spełniony.

### Weryfikacja

- 12 książek, `pageSize=5` - 3 strony (5 + 5 + 2).
- /Book?page=99 - 200, pusta lista, bez wyjątku.
- Log SQL:
```
SELECT ... FROM "Books" AS "b"
ORDER BY "b"."Title"
LIMIT @__p_1 OFFSET @__p_0
```
- `AsNoTracking()` - zapytanie SQL jest takie samo. Zmienia się `ChangeTracker.Entries().Count()`: 0 z `AsNoTracking()`, 5 bez (każda pobrana encja jest śledzona w pamięci).

## Zadania do samodzielnego wykonania

### 1. Sortowanie

`sort=title|price|date`, `dir=asc|desc` w `GetPageAsync`, wyłącznie przez LINQ (`OrderBy` / `OrderByDescending`). SQLite nie sortuje po `decimal`, dlatego cena jest rzutowana na `double`:
```
ORDER BY CAST("b"."Price" AS REAL) DESC
```

### 2. Wyszukiwanie po tytule lub ISBN

`q.Where(b => b.Title.Contains(search) || b.Isbn.Contains(search))` - filtrowanie wykonuje baza:
```
WHERE instr("b"."Title", @__search_0) > 0 OR instr("b"."Isbn", @__search_0) > 0
```

### 3. Migracje przy starcie

`Database.MigrateAsync()` w `Program.cs` w `using var scope = app.Services.CreateScope()`. Przy starcie w logu pojawia się `Applying migration '..._BookConstraints'` dla niezastosowanych migracji.

## Efekt do zaliczenia
- [x] Aplikacja zapisuje dane w bazie, po restarcie serwera dane pozostają.
- [x] Migracja `InitialCreate` (+ `BookConstraints`) w repozytorium, dane startowe z `HasData`.
- [x] Kontroler używa wyłącznie `IBookService`; CRUD + stronicowanie + `AsNoTracking`.

## Pytania kontrolne
1. Czym różni się podejście Code First od Database First?
- Code First: najpierw klasy encji i `DbContext`, a schemat bazy powstaje z migracji. Database First: najpierw istnieje baza, a klasy generuje się z niej (`dotnet ef dbcontext scaffold`).
2. Co przechowuje tabela `__EFMigrationsHistory`? Co się stanie po ręcznej edycji zastosowanej migracji?
- Identyfikatory zastosowanych migracji i wersję EF. Ręczna edycja zastosowanej migracji nie zostanie wykonana ponownie, bo EF uznaje ją za zastosowaną - baza i kod się rozjadą.
3. Różnica między `AddTransient`, `AddScoped`, `AddSingleton`.
- Transient: nowa instancja przy każdym wstrzyknięciu (np. lekki formatter). Scoped: jedna instancja na żądanie HTTP (`IBookService`, `DbContext`). Singleton: jedna instancja na całą aplikację (`RequestStats` z Lab 3).
4. Kiedy `AsNoTracking()` jest bezpieczne, a kiedy nie?
- Bezpieczne przy samym odczycie (listy, szczegóły). Nie przy edycji: zmiany w nieśledzonej encji nie zostaną zapisane przez `SaveChanges`, dlatego `UpdateAsync` pobiera encję przez `FindAsync` (śledzona).
5. Dlaczego `Skip/Take` wymaga wcześniejszego `OrderBy`?
- Bez `ORDER BY` baza nie gwarantuje kolejności wierszy, więc te same rekordy mogłyby trafić na różne strony albo zostać pominięte.
