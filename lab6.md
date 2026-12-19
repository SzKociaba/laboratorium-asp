Hasło administratora jest w `appsettings.json` (`Seed:AdminPassword`), żeby konto admina tworzyło się po sklonowaniu repozytorium. Dane logowania: `admin@bookstore.local` / `Admin1234`.

## Część A

- Pakiet `Microsoft.AspNetCore.Identity.EntityFrameworkCore` w wersji `8.*` (8.0.34). Projekt jest na `net9.0`, ale EF Core mamy w wersji 8. Identity 9 wymaga EF Core 9, a Identity 10 wymaga `net10.0`.
- `BookDbContext : IdentityDbContext<IdentityUser>` (w instrukcji `AppDbContext`), `base.OnModelCreating(mb)` na początku metody.
- `AddIdentity` z regułami haseł, `ConfigureApplicationCookie` (`/Account/Login`, `/Account/AccessDenied`), `UseAuthentication()` przed `UseAuthorization()`.
- `dotnet ef migrations add Identity --context BookDbContext` (dwa konteksty od Lab 5). Migracja tworzy 7 tabel `AspNet*`, tabeli `Books` nie zmienia.

## Część B

- `AccountController` (Register, Login, Logout jako POST, AccessDenied), `RegisterViewModel`, `LoginViewModel`, widoki w `Views/Account`, `_LoginPartial` w layoucie.

### Sprawdź

- Hasło `abc`:
```
Passwords must be at least 8 characters.
Passwords must have at least one digit ('0'-'9').
Passwords must have at least one uppercase ('A'-'Z').
```
- Ciasteczko `.AspNetCore.Identity.Application` - po wylogowaniu usuwane.
- 5 błędnych haseł - „Konto zablokowane.”, poprawne hasło też nie wpuszcza (blokada na 5 minut).
- `AspNetUsers.PasswordHash` - `AQAAAAIAAYagAAAAE…`, skrót PBKDF2 w Base64, nie tekst jawny.
- `returnUrl=https://evil.com` - przekierowanie na `/Book` (`Url.IsLocalUrl`).

## Część C

- `DbSeeder.InitializeAsync` zastępuje blok `MigrateAsync` z Lab 4 w `Program.cs`.
- `AddToRoleAsync` i `AddClaimAsync` z warunkami - bez nich każdy start dopisywał kolejne roszczenie `permission=books.delete`.
- C1: `dotnet user-secrets init` (`UserSecretsId` w `.csproj`) i `dotnet user-secrets set "Seed:AdminPassword" ...`. Potem hasło wróciło do `appsettings.json` (patrz wyżej).

## Część D

- Polityki `AdminOnly` (`RequireRole("Admin")`) i `CanDeleteBooks` (`RequireClaim("permission", "books.delete")`).
- `BookController`: Create `[Authorize]`, Edit `[Authorize(Roles = "Admin")]` (po zadaniu 2 `CanEdit`), Delete/DeleteConfirmed `[Authorize(Policy = "CanDeleteBooks")]`. Kontrolery obszaru Admin `[Authorize(Policy = "AdminOnly")]`.
- Linki Edytuj / Usuń na liście tylko dla uprawnionych ról.

| Adres | Anonim | user@… | admin@… |
|---|---|---|---|
| /Book | 200 | 200 | 200 |
| /Book/Create | 302 → /Account/Login | 200 | 200 |
| /Book/Edit/1 | 302 → /Account/Login | 302 → /Account/AccessDenied | 200 |
| /Book/Delete/1 | 302 → /Account/Login | 302 → /Account/AccessDenied | 200 |
| /Admin | 302 → /Account/Login | 302 → /Account/AccessDenied | 200 |

- Ręczne wejście na /Book/Edit/1 jako zwykły użytkownik - AccessDenied, ukrycie linku nie jest zabezpieczeniem.
- 302 zamiast 401/403 - uwierzytelnianie ciasteczkiem przekierowuje przeglądarkę na `LoginPath` / `AccessDeniedPath`.

## Część E

- Akcja `Xss` w `BookController` i widok `Views/Book/Xss.cshtml` z instrukcji.
- `/Book/Xss?comment=<script>alert('XSS')</script>` - Razor koduje, w HTML `&lt;script&gt;…`, skrypt widoczny jako tekst.
- `&unsafeMode=true` - `@Html.Raw` wstawia `<script>` bez kodowania, wykonuje się `alert` (reflected XSS).

![XSS](screenshots/lab6-xss-alert.png)

![XSS](screenshots/lab6-xss-strona.png)

- Stored XSS i E1 (CSP) pominięte.

## Część F

- F1: `AutoValidateAntiforgeryTokenAttribute` globalnie w `AddControllersWithViews` - akcje POST w `BookController` i obszarze Admin nie miały `[ValidateAntiForgeryToken]`.
- `POST /Book/Create` z ciasteczkiem admina, bez tokenu - 400 Bad Request. Z tokenem z formularza - 302 na `/Book`.
- Anonim bez tokenu - 302 na `/Account/Login` (autoryzacja działa przed sprawdzeniem tokenu).
- `POST /Book/Import` (JSON z Lab 2, bez formularza) po F1 też dostawał 400 - `[IgnoreAntiforgeryToken]` na akcji. Dla API z Lab 7: `[IgnoreAntiforgeryToken]` na kontrolerze albo JWT zamiast ciasteczka.

![CSRF 400](screenshots/lab6-csrf-400.png)

- Atak z `evil.html` pominięty.

## Zadania

1. `Account/Manage` - `ChangePasswordViewModel`, `ChangePasswordAsync`, `RefreshSignInAsync`, link „Witaj, …” w menu. Złe obecne hasło - „Incorrect password.”, po zmianie loguje tylko nowe hasło.
2. Rola `Editor` (tworzona w `DbSeeder`) i polityka `CanEdit` (`RequireRole("Admin", "Editor")`) na akcjach Edit.

| Adres | user@… | editor@… | admin@… |
|---|---|---|---|
| /Book/Edit/1 | 302 → AccessDenied | 200 | 200 |
| /Book/Delete/1 | 302 → AccessDenied | 302 → AccessDenied | 200 |
| /Admin | 302 → AccessDenied | 302 → AccessDenied | 200 |

3. Pominięte (nieobowiązkowe).
