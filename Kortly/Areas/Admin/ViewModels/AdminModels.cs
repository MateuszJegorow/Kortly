using System.ComponentModel.DataAnnotations;
using Kortly.Models;

namespace Kortly.Areas.Admin.ViewModels;

public record CourtUsage(Service Court, int Booked, int Total);

public record DashboardViewModel(int Pending, int Approved, int FreeToday,
    List<Reservation> Waiting, List<CourtUsage> Usage);

public record ReservationListViewModel(List<Reservation> Items, List<Service> Courts,
    string? Status, int? ServiceId, DateOnly? Date, string? Search, int Page, int Pages, int Total);

public record CourtRow(Service Court, bool HasHistory, int Slots);

public record ScheduleViewModel(DateOnly Date, int? ServiceId,
    List<Service> Courts, List<TimeSlot> Slots);

public class ServiceForm
{
    public int Id { get; set; }

    [Display(Name = "Nazwa kortu"), Required(ErrorMessage = "Podaj nazwę kortu.")]
    [StringLength(80, ErrorMessage = "Nazwa może mieć do 80 znaków.")]
    public string Name { get; set; } = "";

    [Display(Name = "Opis"), Required(ErrorMessage = "Opisz kort.")]
    [StringLength(300, ErrorMessage = "Opis może mieć do 300 znaków.")]
    public string Description { get; set; } = "";

    [Display(Name = "Cena za godzinę (zł)"), Required(ErrorMessage = "Podaj cenę.")]
    [Range(1, int.MaxValue, ErrorMessage = "Podaj kwotę w pełnych złotych, minimum 1 zł.")]
    public int? Price { get; set; }

    [Required, RegularExpression("^(clay|hard|grass)$", ErrorMessage = "Wybierz zdjęcie kortu.")]
    public string Image { get; set; } = "clay";
}

public class TimeSlotForm
{
    public int Id { get; set; }
    public List<Service> Courts { get; set; } = [];

    [Display(Name = "Kort"), Range(1, int.MaxValue, ErrorMessage = "Wybierz kort.")]
    public int ServiceId { get; set; }

    [Display(Name = "Data"), Required(ErrorMessage = "Wybierz datę.")]
    public DateOnly? Date { get; set; }

    [Display(Name = "Godzina rozpoczęcia"), Required(ErrorMessage = "Podaj godzinę.")]
    public TimeOnly? Time { get; set; }

    [Display(Name = "Liczba kolejnych godzin")]
    [Range(1, 24, ErrorMessage = "Wybierz od 1 do 24 godzin.")]
    public int Count { get; set; } = 1;
}
