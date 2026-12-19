using System.ComponentModel.DataAnnotations;
namespace BookStore.Web.Models;

// Lab 6 B: formularz rejestracji (reguły siły hasła sprawdza Identity – AddIdentity w Program.cs)
public class RegisterViewModel
{
    [Required(ErrorMessage = "E-mail jest wymagany")]
    [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Hasło jest wymagane")]
    [DataType(DataType.Password)]
    [Display(Name = "Hasło")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Powtórz hasło")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Hasła nie są takie same")]
    [Display(Name = "Powtórz hasło")]
    public string ConfirmPassword { get; set; } = "";
}
