using System.ComponentModel.DataAnnotations;

namespace Kortly.ViewModels;

public class RegisterViewModel
{
    [Display(Name = "Imię i nazwisko")]
    [Required(ErrorMessage = "Podaj imię i nazwisko.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Wpisz od 2 do 80 znaków.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Adres e-mail")]
    [Required(ErrorMessage = "Podaj adres e-mail.")]
    [EmailAddress(ErrorMessage = "Sprawdź poprawność adresu e-mail.")]
    [StringLength(256, ErrorMessage = "Adres e-mail jest za długi.")]
    public string Email { get; set; } = "";

    [Display(Name = "Hasło")]
    [Required(ErrorMessage = "Podaj hasło.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi zawierać od 8 do 100 znaków.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Powtórz hasło")]
    [Required(ErrorMessage = "Powtórz hasło.")]
    [Compare(nameof(Password), ErrorMessage = "Hasła muszą być takie same.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
