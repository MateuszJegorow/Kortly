using System.Net;
using Kortly.Data;
using Kortly.Models;
using Microsoft.EntityFrameworkCore;
using static Kortly.Models.ReservationStatus;
using static Kortly.Tests.TestApplication;

namespace Kortly.Tests;

public class ReservationTests
{
    private static Dictionary<string, string> Booking(int slotId) => new()
    {
        ["FullName"] = "Jan Kowalski",
        ["Phone"] = "+48 500 100 200",
        ["TimeSlotId"] = slotId.ToString()
    };

    [Fact]
    public async Task Two_submissions_for_the_same_slot_create_one_booking()
    {
        using var app = new TestApplication();
        using var first = await app.SignInAsync();
        using var second = await app.SignInAsync();
        var slot = await app.ReadAsync(db => db.TimeSlots.Available()
            .FirstAsync(t => t.Start > ClubClock.Now.Date.AddDays(1) && !t.Reservations.Any()));

        var responses = await Task.WhenAll(
            PostAsync(first, "/Reservations/Create", Booking(slot.Id)),
            PostAsync(second, "/Reservations/Create", Booking(slot.Id)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.Redirect, response.StatusCode));
        Assert.Single(responses, r => r.Headers.Location?.OriginalString == "/Reservations");
        Assert.Single(responses, r => r.Headers.Location?.OriginalString == "/");
        var saved = await app.ReadAsync(db => db.Reservations.SingleAsync(r => r.TimeSlotId == slot.Id));
        Assert.Equal(Pending, saved.Status);
    }

    [Fact]
    public async Task Rejection_releases_the_slot_and_keeps_the_old_record()
    {
        using var app = new TestApplication();
        using var admin = await app.SignInAsync(admin: true);
        using var player = await app.SignInAsync();
        var pending = await app.ReadAsync(db => db.Reservations.Include(r => r.TimeSlot)
            .FirstAsync(r => r.Status == Pending));
        var url = $"/Home/Availability?date={pending.TimeSlot.Start:yyyy-MM-dd}";
        var link = $"slotId={pending.TimeSlotId}\"";
        Assert.DoesNotContain(link, await player.GetStringAsync(url));

        var rejection = await PostAsync(admin, $"/Admin/Reservations/Reject/{pending.Id}",
            new() { ["TimeSlotId"] = pending.TimeSlotId.ToString() });
        Assert.Equal(HttpStatusCode.Redirect, rejection.StatusCode);
        Assert.Contains(link, await player.GetStringAsync(url));

        await PostAsync(player, "/Reservations/Create", Booking(pending.TimeSlotId));
        var statuses = await app.ReadAsync(db => db.Reservations
            .Where(r => r.TimeSlotId == pending.TimeSlotId)
            .OrderBy(r => r.Id).Select(r => r.Status).ToListAsync());
        Assert.Equal([Rejected, Pending], statuses);
    }

    [Fact]
    public async Task Changing_a_confirmed_booking_requires_new_approval_and_cancellation_releases_the_hour()
    {
        using var app = new TestApplication();
        using var admin = await app.SignInAsync(admin: true);
        using var player = await app.SignInAsync();
        var original = await app.ReadAsync(db => db.Reservations.Include(r => r.TimeSlot)
            .FirstAsync(r => r.Status == Pending));
        var alternative = await app.ReadAsync(db => db.TimeSlots.Available()
            .FirstAsync(t => t.ServiceId == original.TimeSlot.ServiceId && t.Start > original.TimeSlot.Start));
        Task<ReservationStatus> Status() => app.ReadAsync(db => db.Reservations
            .Where(r => r.Id == original.Id).Select(r => r.Status).SingleAsync());

        var decision = $"/Admin/Reservations/Approve/{original.Id}";
        await PostAsync(admin, decision, new() { ["TimeSlotId"] = original.TimeSlotId.ToString() });
        Assert.Equal(Approved, await Status());
        await PostAsync(player, $"/Reservations/Edit/{original.Id}", Booking(alternative.Id));
        Assert.Equal(Pending, await Status());
        Assert.True(await app.ReadAsync(db => db.TimeSlots.Available().AnyAsync(t => t.Id == original.TimeSlotId)));

        // Decyzja wysłana ze starej karty przeglądarki dotyczy poprzedniej godziny.
        await PostAsync(admin, decision, new() { ["TimeSlotId"] = original.TimeSlotId.ToString() });
        Assert.Equal(Pending, await Status());

        await PostAsync(player, $"/Reservations/Cancel/{original.Id}", new());
        Assert.Equal(Cancelled, await Status());
        Assert.True(await app.ReadAsync(db => db.TimeSlots.Available().AnyAsync(t => t.Id == alternative.Id)));
    }

    [Fact]
    public async Task Rescheduling_a_free_slot_invalidates_the_old_booking_form()
    {
        using var app = new TestApplication();
        using var admin = await app.SignInAsync(admin: true);
        using var player = await app.SignInAsync();
        var court = new Dictionary<string, string>
        {
            ["Name"] = "Kort treningowy", ["Description"] = "Kort na zajęcia indywidualne.",
            ["Price"] = "70", ["Image"] = "clay"
        };
        await PostAsync(admin, "/Admin/Services/Create", court);
        var service = await app.ReadAsync(db => db.Services.SingleAsync(s => s.Name == court["Name"]));
        court["Price"] = "65";
        await PostAsync(admin, $"/Admin/Services/Edit/{service.Id}", court);
        Assert.Equal(65, await app.ReadAsync(db => db.Services.Where(s => s.Id == service.Id)
            .Select(s => s.Price).SingleAsync()));

        var hour = new Dictionary<string, string>
        {
            ["ServiceId"] = service.Id.ToString(), ["Date"] = ClubClock.Now.AddDays(1).ToString("yyyy-MM-dd"),
            ["Time"] = "12:00"
        };
        await PostAsync(admin, "/Admin/TimeSlots/Create", hour);
        hour["Time"] = "12:30";
        var overlap = await PostAsync(admin, "/Admin/TimeSlots/Create", hour);
        Assert.Equal(HttpStatusCode.OK, overlap.StatusCode);
        var slot = await app.ReadAsync(db => db.TimeSlots.SingleAsync(t => t.ServiceId == service.Id));
        Assert.Equal(12, slot.Start.Hour);
        await player.GetStringAsync($"/Reservations/Create?slotId={slot.Id}");

        hour["Time"] = "15:00";
        await PostAsync(admin, $"/Admin/TimeSlots/Edit/{slot.Id}", hour);
        var changed = await app.ReadAsync(db => db.TimeSlots.Available().SingleAsync(t => t.ServiceId == service.Id));
        Assert.Equal(15, changed.Start.Hour);
        Assert.NotEqual(slot.Id, changed.Id);
        var attempt = await PostAsync(player, "/Reservations/Create", Booking(slot.Id));
        Assert.Equal("/", attempt.Headers.Location?.OriginalString);

        await PostAsync(admin, $"/Admin/Services/Delete/{service.Id}", new());
        Assert.False(await app.ReadAsync(db => db.Services.AnyAsync(s => s.Id == service.Id)));
        Assert.False(await app.ReadAsync(db => db.TimeSlots.AnyAsync(t => t.ServiceId == service.Id)));
    }

    [Fact]
    public async Task Invalid_contact_data_does_not_block_the_hour()
    {
        using var app = new TestApplication();
        using var player = await app.SignInAsync();
        var slot = await app.ReadAsync(db => db.TimeSlots.Available()
            .FirstAsync(t => t.Start > ClubClock.Now.Date.AddDays(1)));
        var form = Booking(slot.Id);
        form["Phone"] = "123";
        var response = await PostAsync(player, "/Reservations/Create", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await app.ReadAsync(db => db.TimeSlots.Available().AnyAsync(t => t.Id == slot.Id)));
    }
}
