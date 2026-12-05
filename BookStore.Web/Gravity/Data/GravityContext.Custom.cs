using BookStore.Web.Gravity.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Gravity.Data;

// Lab 5 C1: druga część wygenerowanej klasy – nie zostanie nadpisana przez scaffold --force
public partial class GravityContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)   // wywoływana na końcu OnModelCreating – nadpisuje poprzednią konfigurację
    {
        modelBuilder.Entity<Book>().Property(e => e.BookId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Author>().Property(e => e.AuthorId).ValueGeneratedOnAdd();
        modelBuilder.Entity<Publisher>().Property(e => e.PublisherId).ValueGeneratedOnAdd();
        modelBuilder.Entity<BookLanguage>().Property(e => e.LanguageId).ValueGeneratedOnAdd();
    }
}
