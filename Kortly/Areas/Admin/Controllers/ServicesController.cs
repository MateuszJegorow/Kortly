using Kortly.Areas.Admin.ViewModels;
using Kortly.Data;
using Kortly.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Kortly.Models.ReservationStatus;

namespace Kortly.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var now = ClubClock.Now;
        var courts = await db.Services.AsNoTracking().OrderByDescending(s => s.IsActive).ThenBy(s => s.Id)
            .Select(s => new CourtRow(s, s.TimeSlots.Any(t => t.Reservations.Any()),
                s.TimeSlots.Count(t => t.Start > now && t.IsActive))).ToListAsync();
        return View(courts);
    }

    public IActionResult Create() => View("Form", new ServiceForm());

    public async Task<IActionResult> Edit(int id)
    {
        var court = await db.Services.FindAsync(id);
        if (court == null) return NotFound();
        return View("Form", new ServiceForm
        {
            Id = court.Id, Name = court.Name, Description = court.Description,
            Price = (int)court.Price, Image = court.Image
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(ServiceForm form)
    {
        form.Id = 0;
        return await Save(form, new Service());
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ServiceForm form)
    {
        var court = await db.Services.FindAsync(id);
        if (court == null || id != form.Id) return NotFound();
        return await Save(form, court);
    }

    private async Task<IActionResult> Save(ServiceForm form, Service court)
    {
        if (ModelState.IsValid)
        {
            var names = await db.Services.Where(s => s.Id != court.Id).Select(s => s.Name).ToListAsync();
            if (names.Contains(form.Name.Trim(), StringComparer.CurrentCultureIgnoreCase))
                ModelState.AddModelError(nameof(form.Name), "Kort o tej nazwie już istnieje.");
        }
        if (!ModelState.IsValid) return View("Form", form);

        court.Name = form.Name.Trim();
        court.Description = form.Description.Trim();
        court.Price = form.Price!.Value;
        court.Image = form.Image;
        if (court.Id == 0) db.Services.Add(court);
        await db.SaveChangesAsync();
        TempData["Success"] = form.Id == 0 ? "Dodano kort. Możesz już ustawić godziny gry." : "Zapisano zmiany kortu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var court = await db.Services.FirstOrDefaultAsync(s => s.Id == id && s.IsActive);
        if (court == null) return NotFound();

        var bookings = db.Reservations.Where(r => r.TimeSlot.ServiceId == id);
        var cutoff = ClubClock.Now.AddHours(-1);
        if (await bookings.AnyAsync(r => r.TimeSlot.Start > cutoff && (r.Status == Pending || r.Status == Approved)))
        {
            TempData["Error"] = "Ten kort ma jeszcze aktywne rezerwacje. Możesz go wycofać dopiero po ich zakończeniu.";
            return RedirectToAction(nameof(Index));
        }

        if (await bookings.AnyAsync())
        {
            court.IsActive = false;
            TempData["Success"] = "Kort przeniesiony do archiwum. Historia rezerwacji została zachowana.";
        }
        else
        {
            await db.TimeSlots.Where(t => t.ServiceId == id).ExecuteDeleteAsync();
            db.Services.Remove(court);
            TempData["Success"] = "Usunięto kort wraz z terminami.";
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Restore(int id)
    {
        var court = await db.Services.FirstOrDefaultAsync(s => s.Id == id && !s.IsActive);
        if (court == null) return NotFound();
        court.IsActive = true;
        await db.SaveChangesAsync();
        TempData["Success"] = "Przywrócono kort wraz z przyszłymi terminami.";
        return RedirectToAction(nameof(Index));
    }
}
