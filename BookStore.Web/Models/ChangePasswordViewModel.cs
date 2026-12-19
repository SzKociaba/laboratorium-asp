using System.ComponentModel.DataAnnotations;
namespace BookStore.Web.Models;

// Lab 6 zadanie 1: zmiana hasła
public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Podaj obecne hasło")]
    [DataType(DataType.Password)]
    [Display(Name = "Obecne hasło")]
    public string OldPassword { get; set; } = "";

    [Required(ErrorMessage = "Podaj nowe hasło")]
    [DataType(DataType.Password)]
    [Display(Name = "Nowe hasło")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Powtórz nowe hasło")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Hasła nie są takie same")]
    [Display(Name = "Powtórz nowe hasło")]
    public string ConfirmNewPassword { get; set; } = "";
}
