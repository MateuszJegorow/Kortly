using Kortly.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kortly.Data;

public static class DatabaseSeed
{
    public static async Task InitializeAsync(IServiceProvider services, bool demo)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<AppUser>>();

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var role in new[] { "Admin", "User" })
        {
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        }

        AppUser? player = null;
        if (demo)
        {
            await CreateAccountAsync(users, "admin@kortly.test", "KortAdmin!26", "Anna Nowak", "Admin");
            player = await CreateAccountAsync(users, "gracz@kortly.test", "KortGracz!26", "Jan Kowalski", "User");
        }
        else
        {
            var config = services.GetRequiredService<IConfiguration>();
            if (config["Admin:Email"] is { Length: > 0 } email && config["Admin:Password"] is { Length: > 0 } password)
                await CreateAccountAsync(users, email, password, "Administrator", "Admin");
        }

        if (!await db.Services.AnyAsync())
        {
            AddCourts(db, player);
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }

    private static void AddCourts(ApplicationDbContext db, AppUser? player)
    {
        var courts = new[]
        {
            new Service
            {
                Name = "Kort ziemny", Price = 60, Image = "clay",
                Description = "Odkryty kort z mączką ceglaną, idealny do długich wymian."
            },
            new Service
            {
                Name = "Kort twardy", Price = 90, Image = "hard",
                Description = "Kryty kort akrylowy do gry niezależnie od pogody."
            },
            new Service
            {
                Name = "Kort trawiasty", Price = 75, Image = "grass",
                Description = "Odkryty kort ze sztuczną trawą dla miłośników szybkiej gry."
            }
        };
        var today = ClubClock.Now.Date;
        for (int i = 0; i < courts.Length; i++)
        {
            for (int day = 0; day < 30; day++)
            {
                for (int hour = 8; hour <= 21; hour++)
                {
                    if ((hour + day + i * 2) % 5 == 0) continue;
                    courts[i].TimeSlots.Add(new TimeSlot { Start = today.AddDays(day).AddHours(hour) });
                }
            }
        }
        db.Services.AddRange(courts);
        if (player is null) return;

        AddExample(courts[0], 1, 18, ReservationStatus.Approved);
        AddExample(courts[1], 2, 17, ReservationStatus.Pending);
        AddExample(courts[2], 3, 10, ReservationStatus.Pending);
        AddExample(courts[0], 4, 12, ReservationStatus.Cancelled);

        void AddExample(Service court, int day, int hour, ReservationStatus status)
        {
            var slot = court.TimeSlots.First(t => t.Start >= today.AddDays(day).AddHours(hour));
            slot.Reservations.Add(new Reservation
            {
                User = player, FullName = player.FullName, Phone = "500 100 200", Status = status
            });
        }
    }

    private static async Task<AppUser> CreateAccountAsync(UserManager<AppUser> users,
        string email, string password, string name, string role)
    {
        var existing = await users.FindByEmailAsync(email);
        if (existing != null) return existing;

        var user = new AppUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
        Check(await users.CreateAsync(user, password));
        Check(await users.AddToRoleAsync(user, role));
        return user;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
