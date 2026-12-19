// Brakowało określonych bibliotek
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using BookStore.Web.Models;
using BookStore.Web.Filters;

[ServiceFilter(typeof(LogActionFilter))]   // Lab 3 E
[MeasureTime]                              // Lab 3 zadanie 3
public class BookController(IBookService service) : Controller
{
    // Lab 4 E: stronicowanie, wyszukiwanie, sortowanie
    public async Task<IActionResult> Index(int page = 1, int pageSize = 5, string? search = null,
        string? sort = null, string? dir = null)
    {
        ViewBag.Search = search;
        ViewBag.Sort = sort;
        ViewBag.Dir = dir;
        return View(await service.GetPageAsync(page, pageSize, search, sort, dir));
    }

    // Lab 3 A: /books/year/1997
    public async Task<IActionResult> ByYear(int year) =>
        View(nameof(Index), AsSinglePage(await service.GetByYearAsync(year)));

    // Lab 3 A: /books/isbn/9788308065341 (zapisane ISBN-y mają myślniki, więc porównujemy same cyfry)
    public async Task<IActionResult> ByIsbn(string isbn)
    {
        var book = await service.GetByIsbnDigitsAsync(isbn);
        if (book is null) return NotFound();
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    // Lab 3 zadanie 1: /archive/1965/3 – miesiąc nie jest uwzględniany
    public async Task<IActionResult> Archive(int year, int month) =>
        View(nameof(Index), AsSinglePage(await service.GetByYearAsync(year)));

    // widok Index przyjmuje PagedResult – lista z filtra roku to jedna strona
    private static PagedResult<Book> AsSinglePage(List<Book> books) =>
        new(books, 1, Math.Max(1, books.Count), books.Count);

    // GET /Book/Hello  → zwykły tekst
    public IActionResult Hello() => Content("Witaj w BookStore!", "text/plain; charset=utf-8");

    // GET /Book/Status?code=418 → dowolny kod statusu
    public IActionResult Status(int code = 200) => StatusCode(code);

    // GET /Book/Details/3 → widok
    // Lab 3 B: routing atrybutowy
    [HttpGet("Book/Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(book);
    }

    // Lab 3 F: /Book/Boom → strona 500 z filtra wyjątku
    public IActionResult Boom() => throw new InvalidOperationException("Celowy wyjątek");

    // Lab 3 zadanie 4: dwa filtry akcji nad tą samą akcją
    [TraceFilter("Pierwszy")]
    [TraceFilter("Drugi")]
    public IActionResult FilterOrder() => Content("Kolejność filtrów – zobacz logi serwera.");

    // (1) query string:  /Book/Echo?name=Ala&count=3
    public IActionResult Echo([FromQuery] string name = "nieznajomy", [FromQuery] int count = 1) =>
        Content(string.Join("\n", Enumerable.Repeat($"Cześć, {name}!", Math.Clamp(count, 1, 20))));

    // (2) zmienna ścieżki:  /Book/Square/7   (segment {id} z domyślnej trasy)
    public IActionResult Square(int id) => Content($"{id}^2 = {id * id}");

    // (3) ciało żądania JSON:  POST /Book/Import
    [HttpPost]
    [IgnoreAntiforgeryToken]   // Lab 6 F1: endpoint JSON (Postman), bez formularza i tokenu
    public IActionResult Import([FromBody] BookDto dto) =>
        Json(new { received = dto.Title, dto.Isbn, dto.Price });

    // (4) surowy obiekt Request
    public IActionResult Inspect()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Method: {Request.Method}");
        sb.AppendLine($"Path:   {Request.Path}{Request.QueryString}");
        foreach (var h in Request.Headers) sb.AppendLine($"{h.Key}: {h.Value}");
        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }

    // Zadania do samodzielnego wykonania
    public IActionResult Sum([FromQuery] int a, [FromQuery] int b) => Content($"{a} + {b} = {a + b}");

    public IActionResult UserAgent() => Content(Request.Headers.UserAgent.ToString());

    public IActionResult JsonDemo() => Json(new { status = "ok", time = DateTime.Now });

    // Lab 6 E: demonstracja XSS (/Book/Xss?comment=...&unsafeMode=true)
    public IActionResult Xss(string? comment, bool unsafeMode = false)
    {
        ViewBag.Comment = comment;
        ViewBag.Unsafe = unsafeMode;
        return View();
    }

    [Authorize]                            // Lab 6 D: dowolny zalogowany
    [HttpGet]
    public IActionResult Create()
    {
        return View(new BookFormViewModel());
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(BookFormViewModel model)
    {
        if (await service.IsbnExistsAsync(model.Isbn))
            ModelState.AddModelError(nameof(model.Isbn), "Książka o tym numerze ISBN już istnieje");
        if (!ModelState.IsValid) return View(model);

        await service.AddAsync(ToBook(model));

        TempData["Success"] = $"Dodano książkę „{model.Title}”.";   // przetrwa jedno przekierowanie
        return RedirectToAction(nameof(Index));                   // PRG: F5 nie wyśle formularza drugi raz
    }

    // Lab 4 E: edycja
    [Authorize(Policy = "CanEdit")]        // Lab 6 zadanie 2: Admin lub Editor (w D: Roles = "Admin")
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(ToViewModel(book));
    }

    [Authorize(Policy = "CanEdit")]
    [HttpPost]
    // [FromRoute]: bez tego model binding wziąłby id z pola formularza Id (formularz ma pierwszeństwo przed trasą)
    public async Task<IActionResult> Edit([FromRoute] int id, BookFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (await service.IsbnExistsAsync(model.Isbn, excludeId: id))
            ModelState.AddModelError(nameof(model.Isbn), "Książka o tym numerze ISBN już istnieje");
        if (!ModelState.IsValid) return View(model);

        if (!await service.UpdateAsync(ToBook(model))) return NotFound();

        TempData["Success"] = $"Zapisano zmiany w „{model.Title}”.";
        return RedirectToAction(nameof(Index));
    }

    // Lab 4 E: usuwanie – GET pokazuje potwierdzenie, POST usuwa
    [Authorize(Policy = "CanDeleteBooks")] // Lab 6 D: polityka oparta na roszczeniu
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await service.GetByIdAsync(id);
        if (book is null) return NotFound();
        return View(book);
    }

    [Authorize(Policy = "CanDeleteBooks")]
    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!await service.DeleteAsync(id)) return NotFound();

        TempData["Success"] = "Usunięto książkę.";
        return RedirectToAction(nameof(Index));
    }

    // Lab 4: mapowanie BookFormViewModel ↔ Book
    private static Book ToBook(BookFormViewModel vm) => new()
    {
        Id = vm.Id,
        Title = vm.Title,
        Isbn = vm.Isbn,
        PublicationDate = vm.PublicationDate,
        NumPages = vm.NumPages,
        Price = vm.Price,
        Author = vm.Author
    };

    private static BookFormViewModel ToViewModel(Book b) => new()
    {
        Id = b.Id,
        Title = b.Title,
        Isbn = b.Isbn,
        PublicationDate = b.PublicationDate,
        NumPages = b.NumPages,
        Price = b.Price,
        Author = b.Author
    };
}
