using Kortly.Areas.Admin.ViewModels;
using Kortly.Data;
using Kortly.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kortly.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class TimeSlotsController(ApplicationDbContext db) : Controller
{
    private Task<List<Service>> Courts() => db.Services.AsNoTracking().Where(s => s.IsActive)
        .OrderBy(s => s.Id).ToListAsync();

    public async Task<IActionResult> Index(DateOnly? date, int? serviceId)
    {
        var day = date ?? DateOnly.FromDateTime(ClubClock.Now);
        var start = day.ToDateTime(TimeOnly.MinValue);
        var slots = await db.TimeSlots.AsNoTracking().Include(t => t.Reservations)
            .Where(t => t.IsActive && t.Service.IsActive && t.Start.Date == start)
            .Where(t => serviceId == null || t.ServiceId == serviceId)
            .OrderBy(t => t.Start).ToListAsync();
        return View(new ScheduleViewModel(day, serviceId, await Courts(), slots));
    }

    public async Task<IActionResult> Create(DateOnly? date, int? serviceId)
    {
        var today = DateOnly.FromDateTime(ClubClock.Now);
        return await Form(new TimeSlotForm
        {
            ServiceId = serviceId ?? 0,
            Date = date >= today ? date : today
        });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var slot = await GetFreeSlot(id);
        if (slot == null) return Unavailable();
        return await Form(new TimeSlotForm
        {
            Id = slot.Id, ServiceId = slot.ServiceId,
            Date = DateOnly.FromDateTime(slot.Start), Time = TimeOnly.FromDateTime(slot.Start)
        });
    }

    [HttpPost]
    public Task<IActionResult> Create(TimeSlotForm form)
    {
        form.Id = 0;
        return Save(form);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, TimeSlotForm form)
    {
        if (id == 0 || id != form.Id || form.Count != 1) return BadRequest();
        return await Save(form);
    }

    private async Task<IActionResult> Save(TimeSlotForm form)
    {
        if (!ModelState.IsValid) return await Form(form);
        var start = form.Date!.Value.ToDateTime(form.Time!.Value);
        var now = ClubClock.Now;
        if (start <= now || start.Ticks % TimeSpan.TicksPerMinute != 0)
            ModelState.AddModelError(nameof(form.Time), "Wybierz przyszłą godzinę z dokładnością do minuty.");
        if (start.Date > now.Date.AddYears(5))
            ModelState.AddModelError(nameof(form.Date), "Grafik obejmuje najbliższe 5 lat.");
        if (start.TimeOfDay.TotalHours + form.Count > 24)
            ModelState.AddModelError(nameof(form.Count), "Ostatnia godzina gry musi się skończyć najpóźniej o północy.");
        if (!ModelState.IsValid) return await Form(form);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var slot = form.Id == 0 ? null : await GetFreeSlot(form.Id);
        if (form.Id != 0 && slot == null) return Unavailable();
        if (!await db.Services.AnyAsync(s => s.Id == form.ServiceId && s.IsActive))
            ModelState.AddModelError(nameof(form.ServiceId), "Wybierz aktywny kort.");

        // Dwie godziny gry mogą się przecinać nawet przy różnych minutach rozpoczęcia.
        var lower = start.AddHours(-1);
        var end = start.AddHours(form.Count);
        var conflict = await db.TimeSlots.Where(t => t.ServiceId == form.ServiceId && t.IsActive
                && t.Id != form.Id && t.Start > lower && t.Start < end)
            .OrderBy(t => t.Start).FirstOrDefaultAsync();
        if (conflict != null)
            ModelState.AddModelError(nameof(form.Time), $"W grafiku jest już termin o {conflict.Start:HH:mm}. Wybierz inny zakres.");
        if (!ModelState.IsValid) return await Form(form);

        // Nowy identyfikator zabezpiecza przed rezerwacją innej godziny ze starego formularza gracza.
        if (slot != null)
        {
            Withdraw(slot);
            await db.SaveChangesAsync();
        }
        for (int i = 0; i < form.Count; i++)
            db.TimeSlots.Add(new TimeSlot { ServiceId = form.ServiceId, Start = start.AddHours(i) });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = slot != null ? "Zmieniono termin." :
            form.Count == 1 ? "Dodano termin." : $"Liczba dodanych terminów: {form.Count}.";
        return RedirectToAction(nameof(Index), new { date = start.ToString("yyyy-MM-dd"), form.ServiceId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var slot = await GetFreeSlot(id);
        if (slot == null) return Unavailable();
        Withdraw(slot);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Usunięto termin z grafiku.";
        return RedirectToAction(nameof(Index), new { date = slot.Start.ToString("yyyy-MM-dd"), slot.ServiceId });
    }

    private Task<TimeSlot?> GetFreeSlot(int id) =>
        db.TimeSlots.Available().Include(t => t.Reservations).FirstOrDefaultAsync(t => t.Id == id);

    private void Withdraw(TimeSlot slot)
    {
        if (slot.Reservations.Count > 0) slot.IsActive = false;
        else db.TimeSlots.Remove(slot);
    }

    private IActionResult Unavailable()
    {
        TempData["Error"] = "Ten termin jest już zajęty, wycofany lub minął. Wybierz inną godzinę.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Form(TimeSlotForm form)
    {
        form.Courts = await Courts();
        return View("Form", form);
    }
}
