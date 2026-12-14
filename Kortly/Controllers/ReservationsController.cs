using Kortly.Data;
using Kortly.Models;
using Kortly.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Kortly.Models.ReservationStatus;

namespace Kortly.Controllers;

[Authorize(Roles = "User")]
public class ReservationsController(ApplicationDbContext db, UserManager<AppUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = users.GetUserId(User);
        var now = ClubClock.Now;
        var reservations = await db.Reservations.AsNoTracking()
            .Include(r => r.TimeSlot).ThenInclude(t => t.Service)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.TimeSlot.Start > now && (r.Status == Pending || r.Status == Approved)
                ? r.TimeSlot.Start : DateTime.MaxValue)
            .ThenByDescending(r => r.TimeSlot.Start).ToListAsync();
        return View(reservations);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int slotId)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var slot = await GetSlotAsync(slotId);
        if (slot is null) return Unavailable();

        return await FormAsync(new ReservationForm
        {
            TimeSlotId = slotId,
            FullName = user.FullName,
            Phone = user.PhoneNumber ?? ""
        }, slot);
    }

    [HttpPost]
    public Task<IActionResult> Create(ReservationForm model) => SaveAsync(model);

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await Editable().AsNoTracking().Include(r => r.TimeSlot).ThenInclude(t => t.Service)
            .SingleOrDefaultAsync(r => r.Id == id);
        if (reservation is null) return NotFound();

        return await FormAsync(new ReservationForm
        {
            Id = id,
            TimeSlotId = reservation.TimeSlotId,
            FullName = reservation.FullName,
            Phone = reservation.Phone,
            Notes = reservation.Notes
        }, reservation.TimeSlot);
    }

    [HttpPost]
    public Task<IActionResult> Edit(int id, ReservationForm model) => SaveAsync(model, id);

    private async Task<IActionResult> SaveAsync(ReservationForm model, int? id = null)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        Reservation reservation;
        if (id.HasValue)
        {
            var existing = await Editable().Include(r => r.TimeSlot).SingleOrDefaultAsync(r => r.Id == id);
            if (existing is null) return NotFound();
            reservation = existing;
            model.Id = id;
        }
        else
        {
            reservation = new Reservation { UserId = users.GetUserId(User)! };
        }

        var slot = await GetSlotAsync(model.TimeSlotId, id);
        if (slot is null) return Unavailable();
        if (id.HasValue && reservation.TimeSlot.ServiceId != slot.ServiceId) return BadRequest();
        if (!ModelState.IsValid) return await FormAsync(model, slot);

        reservation.TimeSlotId = slot.Id;
        reservation.FullName = model.FullName.Trim();
        reservation.Phone = model.Phone.Trim();
        reservation.Notes = model.Notes?.Trim();
        reservation.Status = Pending;
        if (!id.HasValue) db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = id.HasValue
            ? "Zapisano zmiany. Rezerwacja czeka na ponowne zatwierdzenie."
            : "Rezerwacja czeka na zatwierdzenie przez klub.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var changed = await Editable().Where(r => r.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(r => r.Status, Cancelled));
        if (changed == 0) return NotFound();
        TempData["Success"] = "Rezerwacja została anulowana.";
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<Reservation> Editable()
    {
        var userId = users.GetUserId(User);
        var now = ClubClock.Now;
        return db.Reservations.Where(r => r.UserId == userId && r.TimeSlot.Start > now &&
            (r.Status == Pending || r.Status == Approved));
    }

    private Task<TimeSlot?> GetSlotAsync(int slotId, int? editingId = null) =>
        db.TimeSlots.AsNoTracking().Available(editingId).Include(t => t.Service)
            .SingleOrDefaultAsync(t => t.Id == slotId);

    private async Task<IActionResult> FormAsync(ReservationForm model, TimeSlot slot)
    {
        model.Slot = slot;
        model.Options = await db.TimeSlots.AsNoTracking().Available(model.Id)
            .Where(t => t.ServiceId == slot.ServiceId)
            .OrderBy(t => t.Start).ToListAsync();
        if (!model.Options.Any(t => t.Id == slot.Id)) return Unavailable();
        return View("Form", model);
    }

    private IActionResult Unavailable()
    {
        TempData["Error"] = "Ta godzina nie jest już dostępna. Wybierz inny termin.";
        return RedirectToAction("Index", "Home");
    }
}
