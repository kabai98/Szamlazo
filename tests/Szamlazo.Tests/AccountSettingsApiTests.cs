using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Szamlazo.Api.Dtos;
using Szamlazo.Application.Dtos;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure.Persistence;
using Xunit;

namespace Szamlazo.Tests;

public sealed class AccountSettingsApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        await using var app = new SettingsApplication();
        using var client = app.NewClient();

        using var read = await client.GetAsync("/api/settings");
        using var write = await client.PutAsJsonAsync("/api/settings", new { defaultCategory = "Egyéb", startPage = "overview" });

        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, write.StatusCode);
    }

    [Fact]
    public async Task Settings_require_csrf_persist_across_login_and_are_isolated_by_authenticated_account()
    {
        await using var app = new SettingsApplication();
        using var owner = app.NewClient();
        using var other = app.NewClient();
        await RegisterAsync(owner, "owner@example.test");
        await RegisterAsync(other, "other@example.test");
        var initial = await owner.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json);
        Assert.Equal(new AccountSettingsDto("Egyéb", StartPage.Overview), initial);
        using var uncached = await owner.GetAsync("/api/settings");
        Assert.True(uncached.Headers.CacheControl?.NoStore);

        owner.DefaultRequestHeaders.Remove("X-Szamlazo-Csrf");
        using var missingCsrf = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "Lakhatás", startPage = "expenses" });
        Assert.Equal(HttpStatusCode.BadRequest, missingCsrf.StatusCode);
        await RefreshCsrfAsync(owner);
        using var saved = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "Lakhatás", startPage = "expenses", ownerId = "other" });
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
        Assert.Equal(initial, await other.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json));

        using var invalidCategory = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "ismeretlen", startPage = "overview" });
        using var invalidEnum = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "Egyéb", startPage = "admin" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCategory.StatusCode);
        var problem = await invalidCategory.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(400, problem!.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail));
        Assert.Equal(HttpStatusCode.BadRequest, invalidEnum.StatusCode);
        using var logout = await owner.PostAsync("/api/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await RefreshCsrfAsync(owner);
        using var login = await owner.PostAsJsonAsync("/api/login", new { email = "owner@example.test", password = "Settings-Tests-Only-2026" });
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        Assert.Equal(new AccountSettingsDto("Lakhatás", StartPage.Expenses), await owner.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json));
    }

    private static async Task RegisterAsync(HttpClient client, string email)
    {
        await RefreshCsrfAsync(client);
        using var response = await client.PostAsJsonAsync("/api/register", new { email, password = "Settings-Tests-Only-2026" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await RefreshCsrfAsync(client);
    }

    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<SessionDto>("/api/session");
        client.DefaultRequestHeaders.Remove("X-Szamlazo-Csrf");
        client.DefaultRequestHeaders.Add("X-Szamlazo-Csrf", session!.Csrf);
    }

    private sealed class SettingsApplication : WebApplicationFactory<Program>
    {
        private readonly string _directory = Directory.CreateTempSubdirectory("szamlazo-settings-api-").FullName;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Storage:Directory", _directory);
            builder.ConfigureLogging(logging => logging.ClearProviders());
        }

        public HttpClient NewClient()
        {
            var client = CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            using var scope = Services.CreateScope();
            Assert.Equal(Path.Combine(_directory, "ledger.db"), scope.ServiceProvider.GetRequiredService<LedgerDb>().Database.GetDbConnection().DataSource);
            return client;
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_directory, recursive: true);
        }
    }
}
