using System.ComponentModel.DataAnnotations;

namespace Kortly.ViewModels;

public class LoginViewModel
{
    [Display(Name = "Adres e-mail")]
    [Required(ErrorMessage = "Podaj adres e-mail.")]
    [EmailAddress(ErrorMessage = "Sprawdź poprawność adresu e-mail.")]
    [StringLength(256, ErrorMessage = "Adres e-mail jest za długi.")]
    public string Email { get; set; } = "";

    [Display(Name = "Hasło")]
    [Required(ErrorMessage = "Podaj hasło.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Zapamiętaj mnie")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
