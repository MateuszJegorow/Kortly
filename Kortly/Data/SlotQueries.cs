using Kortly.Models;
using static Kortly.Models.ReservationStatus;

namespace Kortly.Data;

public static class SlotQueries
{
    // Podczas edycji gracz może pozostać przy swojej dotychczasowej godzinie.
    public static IQueryable<TimeSlot> Available(this IQueryable<TimeSlot> slots, int? editingId = null)
    {
        var now = ClubClock.Now;
        return slots.Where(t => t.IsActive && t.Service.IsActive && t.Start > now &&
            !t.Reservations.Any(r => r.Id != editingId && (r.Status == Pending || r.Status == Approved)));
    }
}
