using Kortly.Areas.Admin.ViewModels;
using Kortly.Data;
using Kortly.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Kortly.Models.ReservationStatus;

namespace Kortly.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class ReservationsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? status, int? serviceId, DateOnly? date,
        string? search, int page = 1)
    {
        const int pageSize = 12;
        var now = ClubClock.Now;
        var query = db.Reservations.AsNoTracking().AsQueryable();
        query = status switch
        {
            "Active" => query.Where(r => r.TimeSlot.Start > now && (r.Status == Pending || r.Status == Approved)),
            "Pending" => query.Where(r => r.TimeSlot.Start > now && r.Status == Pending),
            "Approved" => query.Where(r => r.TimeSlot.Start > now && r.Status == Approved),
            "Rejected" => query.Where(r => r.Status == Rejected),
            "Cancelled" => query.Where(r => r.Status == Cancelled),
            "Past" => query.Where(r => r.TimeSlot.Start <= now),
            _ => query
        };
        if (serviceId.HasValue)
            query = query.Where(r => r.TimeSlot.ServiceId == serviceId);
        if (date.HasValue)
        {
            var start = date.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(r => r.TimeSlot.Start.Date == start);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(r => EF.Functions.Like(r.FullName, term) || EF.Functions.Like(r.Phone, term));
        }

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling((double)total / pageSize));
        page = Math.Clamp(page, 1, pages);
        var items = await query.Include(r => r.TimeSlot).ThenInclude(t => t.Service)
            .OrderBy(r => r.TimeSlot.Start > now ? r.TimeSlot.Start : DateTime.MaxValue)
            .ThenByDescending(r => r.TimeSlot.Start).ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        var courts = await db.Services.AsNoTracking().OrderBy(s => s.Id).ToListAsync();
        return View(new ReservationListViewModel(items, courts, status, serviceId, date, search, page, pages, total));
    }

    [HttpPost]
    public Task<IActionResult> Approve(int id, int timeSlotId, string? returnUrl)
        => Decide(id, timeSlotId, Approved, returnUrl);

    [HttpPost]
    public Task<IActionResult> Reject(int id, int timeSlotId, string? returnUrl)
        => Decide(id, timeSlotId, Rejected, returnUrl);

    private async Task<IActionResult> Decide(int id, int timeSlotId, ReservationStatus decision, string? returnUrl)
    {
        // Po zmianie terminu przez gracza poprzedni formularz traci ważność.
        var now = ClubClock.Now;
        var changed = await db.Reservations.Where(r => r.Id == id && r.TimeSlotId == timeSlotId
            && r.Status == Pending && r.TimeSlot.Start > now && r.TimeSlot.IsActive && r.TimeSlot.Service.IsActive)
            .ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, decision));

        if (changed == 0)
            TempData["Error"] = "Dane rezerwacji zmieniły się lub termin już minął. Sprawdź aktualną listę.";
        else
            TempData["Success"] = decision == Approved ? "Rezerwacja zatwierdzona." : "Rezerwacja odrzucona. Termin jest znów dostępny.";

        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
