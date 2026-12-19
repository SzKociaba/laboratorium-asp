using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Models.Ef;

// Lab 6 A: kontekst dziedziczy po IdentityDbContext – dochodzą tabele AspNet*
public class BookDbContext : IdentityDbContext<IdentityUser>
{
    public BookDbContext(DbContextOptions<BookDbContext> options) : base(options) { }
    public DbSet<Book> Books { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);   // Lab 6 A: konfiguracja tabel Identity
        mb.Entity<Book>(e =>
        {
            e.Property(x => x.Price).HasPrecision(10, 2);
            e.HasIndex(x => x.Isbn).IsUnique();
        });

        mb.Entity<Book>().HasData(
            new Book() { Id = 1, Title = "Solaris", Isbn = "978-83-08-06534-1", PublicationDate = new(1961, 1, 1), NumPages = 204, Price = 39.90m, Author = "Stanisław Lem" },
            new Book() { Id = 2, Title = "Cyberiada", Isbn = "978-83-08-06535-8", PublicationDate = new(1965, 1, 1), NumPages = 296, Price = 44.00m, Author = "Stanisław Lem" },
            new Book() { Id = 3, Title = "Lalka", Isbn = "978-83-7327-000-8", PublicationDate = new(1890, 1, 1), NumPages = 720, Price = 29.50m, Author = "Bolesław Prus" }
        );
    }
}