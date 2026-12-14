namespace Kortly.Models;

public class TimeSlot
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public DateTime Start { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Reservation> Reservations { get; set; } = [];
}
