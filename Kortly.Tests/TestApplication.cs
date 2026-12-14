using System.Text.RegularExpressions;
using Kortly.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Kortly.Tests;

internal class TestApplication : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"kortly-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection",
            $"Data Source={DatabasePath};Pooling=False;Foreign Keys=True");
    }

    public HttpClient Browser() => CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false
    });

    public async Task<HttpClient> SignInAsync(bool admin = false)
    {
        var client = Browser();
        var response = await PostAsync(client, "/Account/Login", new()
        {
            ["Email"] = admin ? "admin@kortly.test" : "gracz@kortly.test",
            ["Password"] = admin ? "KortAdmin!26" : "KortGracz!26"
        }, "/Account/Login");
        Assert.Equal(System.Net.HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path,
        Dictionary<string, string> fields, string page = "/")
    {
        var html = await client.GetStringAsync(page);
        var token = Regex.Match(html, """name="__RequestVerificationToken"[^>]+value="([^"]+)""");
        Assert.True(token.Success, $"Brak tokenu CSRF na stronie {page}.");
        fields["__RequestVerificationToken"] = token.Groups[1].Value;
        return await client.PostAsync(path, new FormUrlEncodedContent(fields));
    }

    public async Task<T> ReadAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) File.Delete(DatabasePath);
    }
}
