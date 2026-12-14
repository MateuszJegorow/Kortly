using Kortly.Areas.Admin.ViewModels;
using Kortly.Data;
using Kortly.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Kortly.Models.ReservationStatus;

namespace Kortly.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class DashboardController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = ClubClock.Now;
        var tomorrow = now.Date.AddDays(1);
        var end = now.Date.AddDays(7);
        var upcoming = db.Reservations.AsNoTracking().Where(r => r.TimeSlot.Start > now);
        var waiting = await upcoming.Where(r => r.Status == Pending)
            .Include(r => r.TimeSlot).ThenInclude(t => t.Service)
            .OrderBy(r => r.TimeSlot.Start).Take(5).ToListAsync();

        var slots = db.TimeSlots.Where(t => t.IsActive && t.Service.IsActive && t.Start > now && t.Start < end);
        var booked = slots.Where(t => t.Reservations.Any(r => r.Status == Pending || r.Status == Approved));
        var usage = await db.Services.AsNoTracking().Where(s => s.IsActive).OrderBy(s => s.Id)
            .Select(s => new CourtUsage(s, booked.Count(t => t.ServiceId == s.Id),
                slots.Count(t => t.ServiceId == s.Id))).ToListAsync();
        var freeToday = await slots.CountAsync(t => t.Start < tomorrow &&
            !t.Reservations.Any(r => r.Status == Pending || r.Status == Approved));

        return View(new DashboardViewModel(await upcoming.CountAsync(r => r.Status == Pending),
            await upcoming.CountAsync(r => r.Status == Approved), freeToday, waiting, usage));
    }
}
