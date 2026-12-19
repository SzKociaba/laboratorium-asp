using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookStore.Web.Gravity.Data;
using BookStore.Web.Gravity.Models;

namespace BookStore.Web.Areas.Gravity.Controllers
{
    [Area("Gravity")]
    public class BooksController : Controller
    {
        private readonly GravityContext _context;

        public BooksController(GravityContext context)
        {
            _context = context;
        }

        // GET: Gravity/Books
        // Lab 5 E: stronicowanie i wyszukiwanie (po tytule i autorach) zamiast 11 127 wierszy na jednej stronie
        public async Task<IActionResult> Index(int page = 1, string? search = null)
        {
            const int pageSize = 20;
            IQueryable<Book> q = _context.Books.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                // LIKE w SQLite nie rozróżnia wielkości liter (Contains → instr() rozróżnia); N:M w Where → EXISTS
                q = q.Where(b => EF.Functions.Like(b.Title!, pattern) ||
                                 b.Authors.Any(a => EF.Functions.Like(a.AuthorName!, pattern)));
            }
            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
            var items = await q.Include(b => b.Language).Include(b => b.Publisher).Include(b => b.Authors)
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .AsSplitQuery()
                .ToListAsync();
            ViewBag.Search = search;
            return View(new BookStore.Web.Models.PagedResult<Book>(items, page, pageSize, total));
        }

        // GET: Gravity/Books/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // Lab 5 F: autorzy i inne książki tych autorów
            var book = await _context.Books
                .AsNoTrackingWithIdentityResolution()                // zwykłe AsNoTracking() → wyjątek o cyklu Authors->Books
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors).ThenInclude(a => a.Books)   // ThenInclude – poziom niżej
                .AsSplitQuery()                                      // osobne zapytania zamiast JOIN-a z iloczynem kartezjańskim
                .FirstOrDefaultAsync(m => m.BookId == id);
            if (book == null)
            {
                return NotFound();
            }

            // Lab 5 zadanie 2: zamówienia liczone w SQL (COUNT, AVG) – bez wczytywania wierszy order_line
            var lines = _context.OrderLines.Where(l => l.BookId == id);
            ViewBag.OrderCount = await lines.CountAsync();
            ViewBag.AvgPrice = await lines.AverageAsync(l => l.Price);       // null, gdy brak zamówień

            return View(book);
        }

        // GET: Gravity/Books/Create
        public IActionResult Create()
        {
            ViewData["LanguageId"] = new SelectList(_context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName");
            ViewData["PublisherId"] = new SelectList(_context.Publishers.OrderBy(p => p.PublisherName), "PublisherId", "PublisherName");
            return View();
        }

        // POST: Gravity/Books/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
        {
            if (ModelState.IsValid)
            {
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["LanguageId"] = new SelectList(_context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewData["PublisherId"] = new SelectList(_context.Publishers.OrderBy(p => p.PublisherName), "PublisherId", "PublisherName", book.PublisherId);
            return View(book);
        }

        // GET: Gravity/Books/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // Lab 5 zadanie 3: autorzy potrzebni do listy z przyciskiem „Odepnij”
            var book = await _context.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
            if (book == null)
            {
                return NotFound();
            }
            ViewData["LanguageId"] = new SelectList(_context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewData["PublisherId"] = new SelectList(_context.Publishers.OrderBy(p => p.PublisherName), "PublisherId", "PublisherName", book.PublisherId);
            return View(book);
        }

        // POST: Gravity/Books/RemoveAuthor/5 – Lab 5 zadanie 3: odpięcie autora od książki
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAuthor(int id, int authorId)
        {
            var book = await _context.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
            var author = book?.Authors.FirstOrDefault(a => a.AuthorId == authorId);
            if (book == null || author == null)
            {
                return NotFound();
            }
            book.Authors.Remove(author);          // usunięcie z kolekcji N:M → DELETE wiersza w book_author, autor zostaje
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Edit), new { id });
        }

        // POST: Gravity/Books/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book)
        {
            if (id != book.BookId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(book);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookExists(book.BookId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["LanguageId"] = new SelectList(_context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewData["PublisherId"] = new SelectList(_context.Publishers.OrderBy(p => p.PublisherName), "PublisherId", "PublisherName", book.PublisherId);
            return View(book);
        }

        // GET: Gravity/Books/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .FirstOrDefaultAsync(m => m.BookId == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // POST: Gravity/Books/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Lab 5 G: wiersze book_author trzeba załadować i usunąć, order_line blokuje usunięcie
            var book = await _context.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
            if (book == null) return NotFound();
            book.Authors.Clear();                 // usuwa powiązania w book_author
            _context.Books.Remove(book);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)             // order_line → book: zamawianej książki baza nie pozwoli usunąć
            {
                TempData["Error"] = $"Nie można usunąć książki „{book.Title}” – występuje w zamówieniach.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BookExists(int id)
        {
            return _context.Books.Any(e => e.BookId == id);
        }
    }
}
