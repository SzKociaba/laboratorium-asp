namespace BookStore.Web.Gravity.Models;

// Lab 5 zadanie 1: wiersze list autorów i wydawców z liczbą książek – projekcja Select, bez wczytywania kolekcji Books
public record AuthorListItem(int AuthorId, string? AuthorName, int BookCount);

public record PublisherListItem(int PublisherId, string? PublisherName, int BookCount);
