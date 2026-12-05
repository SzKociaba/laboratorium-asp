using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Models.Ef;

public class EfBookService(BookDbContext context) : IBookService
{
    public async Task<PagedResult<Book>> GetPageAsync(int page, int pageSize, string? search = null,
        string? sort = null, string? dir = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        IQueryable<Book> q = context.Books.AsNoTracking();               // odczyt bez śledzenia zmian

        // zadanie 2: wyszukiwanie po tytule lub ISBN (filtr wykonuje baza)
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(b => b.Title.Contains(search) || b.Isbn.Contains(search));

        var total = await q.CountAsync();

        // zadanie 1: sortowanie wyłącznie przez LINQ – EF tłumaczy je na ORDER BY
        var desc = dir == "desc";
        q = sort switch
        {
            // SQLite nie sortuje po decimal – rzutowanie na double daje CAST(... AS REAL)
            "price" => desc ? q.OrderByDescending(b => (double)b.Price) : q.OrderBy(b => (double)b.Price),
            "date"  => desc ? q.OrderByDescending(b => b.PublicationDate) : q.OrderBy(b => b.PublicationDate),
            _       => desc ? q.OrderByDescending(b => b.Title) : q.OrderBy(b => b.Title),
        };

        var items = await q.Skip((page - 1) * pageSize).Take(pageSize)   // stronicowanie
                           .ToListAsync();
        return new PagedResult<Book>(items, page, pageSize, total);
    }

    public async Task<Book?> GetByIdAsync(int id) => await context.Books.FindAsync(id);

    public async Task<Book> AddAsync(Book book)
    {
        context.Books.Add(book);
        await context.SaveChangesAsync();
        return book;
    }

    public async Task<bool> UpdateAsync(Book book)
    {
        var existing = await context.Books.FindAsync(book.Id);
        if (existing is null) return false;
        context.Entry(existing).CurrentValues.SetValues(book);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var book = await context.Books.FindAsync(id);
        if (book is null) return false;
        context.Books.Remove(book);
        await context.SaveChangesAsync();
        return true;
    }

    public Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null) =>
        context.Books.AnyAsync(b => b.Isbn == isbn && (excludeId == null || b.Id != excludeId));

    public Task<List<Book>> GetByYearAsync(int year) =>
        context.Books.AsNoTracking()
            .Where(b => b.PublicationDate != null && b.PublicationDate.Value.Year == year)
            .OrderBy(b => b.Title)
            .ToListAsync();

    public Task<Book?> GetByIsbnDigitsAsync(string isbnDigits) =>
        context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Isbn.Replace("-", "") == isbnDigits);
}
