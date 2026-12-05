namespace BookStore.Web.Models;

public interface IBookService
{
    Task<PagedResult<Book>> GetPageAsync(int page, int pageSize, string? search = null,
        string? sort = null, string? dir = null);                        // zadanie 1: sortowanie
    Task<Book?> GetByIdAsync(int id);
    Task<Book> AddAsync(Book book);
    Task<bool> UpdateAsync(Book book);
    Task<bool> DeleteAsync(int id);
    Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null);    // część E: unikalny ISBN

    // Lab 3: trasy books/year, archive i books/isbn
    Task<List<Book>> GetByYearAsync(int year);
    Task<Book?> GetByIsbnDigitsAsync(string isbnDigits);
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
