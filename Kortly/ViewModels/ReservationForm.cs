using System.ComponentModel.DataAnnotations;
using Kortly.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Kortly.ViewModels;

public class ReservationForm
{
    [BindNever]
    public int? Id { get; set; }

    [Display(Name = "Termin")]
    [Range(1, int.MaxValue, ErrorMessage = "Wybierz godzinę gry.")]
    public int TimeSlotId { get; set; }

    [Display(Name = "Imię i nazwisko")]
    [Required(ErrorMessage = "Podaj imię i nazwisko.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Wpisz od 2 do 80 znaków.")]
    public string FullName { get; set; } = "";

    [Display(Name = "Numer telefonu")]
    [Required(ErrorMessage = "Podaj numer telefonu.")]
    [RegularExpression(@"^\+?[0-9](?:[ -]?[0-9]){8,14}$", ErrorMessage = "Podaj numer zawierający od 9 do 15 cyfr, np. 500 100 200.")]
    public string Phone { get; set; } = "";

    [Display(Name = "Uwagi")]
    [StringLength(300, ErrorMessage = "Uwagi mogą zawierać maksymalnie 300 znaków.")]
    public string? Notes { get; set; }

    [BindNever, ValidateNever]
    public TimeSlot Slot { get; set; } = null!;

    [BindNever, ValidateNever]
    public List<TimeSlot> Options { get; set; } = [];
}
