using System.Net;
using Microsoft.EntityFrameworkCore;
using static Kortly.Tests.TestApplication;

namespace Kortly.Tests;

public class AccountTests
{
    [Fact]
    public async Task Admin_panel_requires_an_administrator()
    {
        using var app = new TestApplication();
        using var visitor = app.Browser();
        var login = await visitor.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/Account/Login", login.Headers.Location?.AbsolutePath);

        using var player = await app.SignInAsync();
        var denied = await player.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, denied.StatusCode);
        Assert.Equal("/Account/AccessDenied", denied.Headers.Location?.AbsolutePath);

        using var admin = await app.SignInAsync(admin: true);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Admin")).StatusCode);
    }

    [Fact]
    public async Task Registration_cannot_grant_admin_rights_or_access_to_another_players_reservation()
    {
        using var app = new TestApplication();
        using var client = app.Browser();
        var response = await PostAsync(client, "/Account/Register", new()
        {
            ["Email"] = "drugi@kortly.test",
            ["FullName"] = "Ewa Nowak",
            ["Password"] = "Testowe123",
            ["ConfirmPassword"] = "Testowe123",
            ["Role"] = "Admin",
            ["ReturnUrl"] = "https://example.org"
        }, "/Account/Register");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);

        var role = await app.ReadAsync(db =>
            (from user in db.Users
             join membership in db.UserRoles on user.Id equals membership.UserId
             join groupRole in db.Roles on membership.RoleId equals groupRole.Id
             where user.Email == "drugi@kortly.test"
             select groupRole.Name).SingleAsync());
        Assert.Equal("User", role);

        var reservation = await app.ReadAsync(db => db.Reservations
            .FirstAsync(r => r.Status == Models.ReservationStatus.Pending));
        var edit = await client.GetAsync($"/Reservations/Edit/{reservation.Id}");
        Assert.Equal(HttpStatusCode.NotFound, edit.StatusCode);
        var cancel = await PostAsync(client, $"/Reservations/Cancel/{reservation.Id}", new());
        Assert.Equal(HttpStatusCode.NotFound, cancel.StatusCode);
    }

    [Fact]
    public async Task Missing_antiforgery_token_blocks_a_post()
    {
        using var app = new TestApplication();
        using var client = await app.SignInAsync();
        var response = await client.PostAsync("/Account/Logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
