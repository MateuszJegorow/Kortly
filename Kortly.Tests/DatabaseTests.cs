using Kortly.Data;
using Kortly.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kortly.Tests;

public class DatabaseTests
{
    [Fact]
    public async Task Startup_applies_migrations_and_seeds_a_separate_demo_database()
    {
        using var app = new TestApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(app.DatabasePath, db.Database.GetDbConnection().DataSource);
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(3, await db.Services.CountAsync());
        Assert.Equal(2, await db.Roles.CountAsync());
        Assert.Equal(2, await db.Users.CountAsync());
        Assert.True(await db.TimeSlots.Available().AnyAsync());
    }

    [Fact]
    public async Task Database_refuses_a_second_active_reservation_even_without_the_controller()
    {
        using var app = new TestApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var taken = await db.Reservations.FirstAsync(r => r.Status == ReservationStatus.Approved);
        db.Reservations.Add(new Reservation { TimeSlotId = taken.TimeSlotId, UserId = taken.UserId });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("Reservations.TimeSlotId", error.InnerException?.Message);
    }
}
