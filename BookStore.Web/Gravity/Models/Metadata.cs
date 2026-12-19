using System.ComponentModel.DataAnnotations;
using BookStore.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Web.Gravity.Models;

// Lab 5 C2: atrybuty walidacji i nazwy wyświetlane dla wygenerowanych klas.
// Wygenerowanych plików nie edytujemy – druga część klasy częściowej wskazuje klasę z metadanymi.

[ModelMetadataType(typeof(BookMetadata))]
public partial class Book { }                          // druga część wygenerowanej klasy

public class BookMetadata                              // te same nazwy właściwości co w encji
{
    [Display(Name = "Tytuł")]
    [Required(ErrorMessage = "Tytuł jest wymagany"), StringLength(400, MinimumLength = 2)]
    public string? Title { get; set; }

    [Display(Name = "ISBN-13"), Required, Isbn]        // atrybut z Lab 2
    public string? Isbn13 { get; set; }

    [Display(Name = "Język"), Required(ErrorMessage = "Wybierz język")]
    public int? LanguageId { get; set; }

    [Display(Name = "Liczba stron"), Range(1, 20000)]
    public int? NumPages { get; set; }

    [Display(Name = "Data wydania"), DataType(DataType.Date)]
    public DateOnly? PublicationDate { get; set; }

    [Display(Name = "Wydawca")] public int? PublisherId { get; set; }

    [Display(Name = "Język")] public BookLanguage? Language { get; set; }

    [Display(Name = "Wydawca")] public Publisher? Publisher { get; set; }

    [Display(Name = "Autorzy")] public ICollection<Author>? Authors { get; set; }
}

[ModelMetadataType(typeof(AuthorMetadata))]
public partial class Author { }

public class AuthorMetadata
{
    [Display(Name = "Autor")]
    [Required(ErrorMessage = "Nazwa autora jest wymagana"), StringLength(400)]
    public string? AuthorName { get; set; }

    [Display(Name = "Książki")] public ICollection<Book>? Books { get; set; }
}

[ModelMetadataType(typeof(PublisherMetadata))]
public partial class Publisher { }

public class PublisherMetadata
{
    [Display(Name = "Wydawca")]
    [Required(ErrorMessage = "Nazwa wydawcy jest wymagana"), StringLength(400)]
    public string? PublisherName { get; set; }

    [Display(Name = "Książki")] public ICollection<Book>? Books { get; set; }
}

[ModelMetadataType(typeof(BookLanguageMetadata))]
public partial class BookLanguage { }

public class BookLanguageMetadata
{
    [Display(Name = "Kod języka")]
    [Required(ErrorMessage = "Kod języka jest wymagany"), StringLength(8)]
    public string? LanguageCode { get; set; }

    [Display(Name = "Język")]
    [Required(ErrorMessage = "Nazwa języka jest wymagana"), StringLength(50)]
    public string? LanguageName { get; set; }

    [Display(Name = "Książki")] public ICollection<Book>? Books { get; set; }
}
