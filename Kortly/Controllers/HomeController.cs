using Kortly.Data;
using Kortly.Models;
using Kortly.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kortly.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? date) => View(await ScheduleAsync(date));

    [HttpGet]
    public async Task<IActionResult> Availability(DateTime? date) =>
        PartialView("_Courts", await ScheduleAsync(date));

    private async Task<ScheduleViewModel> ScheduleAsync(DateTime? date)
    {
        var now = ClubClock.Now;
        var day = date?.Date ?? now.Date.AddDays(now.Hour >= 16 ? 1 : 0);
        if (day < now.Date || day > now.Date.AddYears(5)) day = now.Date;

        var nextDay = day.AddDays(1);
        var courts = await db.Services.AsNoTracking().Where(s => s.IsActive)
            .OrderBy(s => s.Id).ToListAsync();
        var slots = await db.TimeSlots.AsNoTracking().Available()
            .Where(t => t.Start >= day && t.Start < nextDay)
            .OrderBy(t => t.Start).ToListAsync();

        foreach (var court in courts)
            court.TimeSlots = slots.Where(t => t.ServiceId == court.Id).ToList();
        return new ScheduleViewModel { Date = day, Services = courts };
    }

    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error() => View();
}
