using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Szamlazo.Infrastructure.Persistence;
using Szamlazo.Api.Dtos;
using Szamlazo.Application.Dtos;
using Xunit;

namespace Szamlazo.Tests;

public sealed class HouseholdApiTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    [Fact]
    public async Task Invitations_roles_shared_expenses_and_personal_data_remain_isolated()
    {
        await using var app = new HouseholdApplication();
        using var owner = await NewAccountAsync(app);
        using var member = await NewAccountAsync(app);
        using var viewer = await NewAccountAsync(app);
        using var outsider = await NewAccountAsync(app);
        var created = await owner.PostAsJsonAsync("/api/households", new { name = "Család" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<Identifier>())!.Id;
        var path = "/api/households/" + id;

        using var privateSave = await owner.PostAsJsonAsync("/api/expenses", new[] { Row(Guid.NewGuid(), 500) });
        Assert.Equal(HttpStatusCode.NoContent, privateSave.StatusCode);
        var ownerExpenseId = Guid.NewGuid();
        using var sharedSave = await owner.PostAsJsonAsync(path + "/expenses", new[] { Row(ownerExpenseId, 1000) });
        Assert.Equal(HttpStatusCode.NoContent, sharedSave.StatusCode);

        var invitation = await InviteAsync(owner, path, "member");
        using var accepted = await member.PostAsJsonAsync("/api/households/invitations/accept", new { token = invitation.Token });
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        using var reused = await outsider.PostAsJsonAsync("/api/households/invitations/accept", new { token = invitation.Token });
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.PutAsJsonAsync(path, new { name = "Tiltott átnevezés" })).StatusCode);

        var memberExpenseId = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.NoContent, (await member.PostAsJsonAsync(path + "/expenses", new[] { Row(memberExpenseId, 700) })).StatusCode);
        var shared = await member.GetFromJsonAsync<DashboardDto>(path + "/dashboard?month=2026-12", Json);
        Assert.Equal(1700m, shared!.Total);
        Assert.False(shared.Expenses.Single(value => value.Id == ownerExpenseId).CanEdit);
        Assert.True(shared.Expenses.Single(value => value.Id == memberExpenseId).CanEdit);
        Assert.Equal(HttpStatusCode.Forbidden, (await member.DeleteAsync(path + "/expenses/" + ownerExpenseId)).StatusCode);
        Assert.Equal(500m, (await owner.GetFromJsonAsync<DashboardDto>("/api/dashboard?month=2026-12", Json))!.Total);
        Assert.Empty((await member.GetFromJsonAsync<DashboardDto>("/api/dashboard?month=2026-12", Json))!.Expenses);

        var viewerInvitation = await InviteAsync(owner, path, "viewer");
        Assert.Equal(HttpStatusCode.OK, (await viewer.PostAsJsonAsync("/api/households/invitations/accept", new { token = viewerInvitation.Token })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(path + "/expenses", new[] { Row(Guid.NewGuid(), 200) })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PutAsJsonAsync(path + "/budget", new { month = "2026-12", amount = 10000 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(path + "/budget", new { month = "2026-12", amount = 10000 })).StatusCode);
        Assert.Equal(10000m, (await viewer.GetFromJsonAsync<DashboardDto>(path + "/dashboard?month=2026-12", Json))!.Budget);

        var ownerDetails = (await owner.GetFromJsonAsync<HouseholdDetailsDto>(path, Json))!;
        var ownerId = ownerDetails.Members.Single(value => value.IsCurrentAccount).AccountId;
        Assert.Equal(HttpStatusCode.Conflict, (await owner.PutAsJsonAsync(path + "/members/" + ownerId, new { role = "member" })).StatusCode);
        var memberDetails = (await member.GetFromJsonAsync<HouseholdDetailsDto>(path, Json))!;
        var memberId = memberDetails.Members.Single(value => value.IsCurrentAccount).AccountId;
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path + "/members/" + memberId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync(path + "/dashboard?month=2026-12")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await member.DeleteAsync("/api/expenses/" + memberExpenseId)).StatusCode);
        Assert.Equal(1700m, (await owner.GetFromJsonAsync<DashboardDto>(path + "/dashboard?month=2026-12", Json))!.Total);

        var revoked = await InviteAsync(owner, path, "member");
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(path + "/invitations/" + revoked.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await outsider.PostAsJsonAsync("/api/households/invitations/accept", new { token = revoked.Token })).StatusCode);
        var second = await owner.PostAsJsonAsync("/api/households", new { name = "Albérlet" });
        var secondId = (await second.Content.ReadFromJsonAsync<Identifier>())!.Id;
        Assert.Empty((await owner.GetFromJsonAsync<DashboardDto>($"/api/households/{secondId}/dashboard?month=2026-12", Json))!.Expenses);
        Assert.Equal(2, (await owner.GetFromJsonAsync<HouseholdPageDto>("/api/households", Json))!.TotalCount);
    }

    [Fact]
    public async Task Household_endpoints_require_authentication_csrf_and_valid_input()
    {
        await using var app = new HouseholdApplication();
        using var anonymous = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/households")).StatusCode);
        using var owner = await NewAccountAsync(app);
        owner.DefaultRequestHeaders.Remove("X-Szamlazo-Csrf");
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/households", new { name = "Család" })).StatusCode);
        await CsrfAsync(owner);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/households", new { name = "  " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.GetAsync("/api/households?page=0")).StatusCode);
        var response = await owner.PostAsJsonAsync("/api/households", new { name = "Család" });
        var id = (await response.Content.ReadFromJsonAsync<Identifier>())!.Id;
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync($"/api/households/{id}/invitations", new { role = "owner" })).StatusCode);
    }

    [Fact]
    public async Task Expired_invitation_is_rejected_and_only_its_hash_is_stored()
    {
        await using var app = new HouseholdApplication();
        using var owner = await NewAccountAsync(app);
        using var guest = await NewAccountAsync(app);
        var response = await owner.PostAsJsonAsync("/api/households", new { name = "Család" });
        var id = (await response.Content.ReadFromJsonAsync<Identifier>())!.Id;
        var invitation = await InviteAsync(owner, $"/api/households/{id}", "member");
        using (var scope = app.Services.CreateScope())
        {
            var stored = await scope.ServiceProvider.GetRequiredService<LedgerDb>().HouseholdInvitations.SingleAsync();
            Assert.NotEqual(invitation.Token, stored.TokenHash);
            Assert.Equal(64, stored.TokenHash.Length);
        }
        app.Clock.Advance(TimeSpan.FromDays(8));
        Assert.Equal(HttpStatusCode.BadRequest, (await guest.PostAsJsonAsync("/api/households/invitations/accept", new { token = invitation.Token })).StatusCode);
        Assert.Empty((await guest.GetFromJsonAsync<HouseholdPageDto>("/api/households", Json))!.Items);
    }

    [Fact]
    public async Task Concurrent_acceptance_creates_exactly_one_new_membership()
    {
        await using var app = new HouseholdApplication();
        using var owner = await NewAccountAsync(app);
        using var first = await NewAccountAsync(app);
        using var second = await NewAccountAsync(app);
        var response = await owner.PostAsJsonAsync("/api/households", new { name = "Család" });
        var id = (await response.Content.ReadFromJsonAsync<Identifier>())!.Id;
        var invitation = await InviteAsync(owner, $"/api/households/{id}", "member");
        var responses = await Task.WhenAll(
            first.PostAsJsonAsync("/api/households/invitations/accept", new { token = invitation.Token }),
            second.PostAsJsonAsync("/api/households/invitations/accept", new { token = invitation.Token }));
        Assert.Single(responses, value => value.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, value => value.StatusCode == HttpStatusCode.BadRequest);
        Assert.Equal(2, (await owner.GetFromJsonAsync<HouseholdDetailsDto>($"/api/households/{id}", Json))!.Members.Count);
        foreach (var result in responses) result.Dispose();
    }

    private static object Row(Guid id, decimal amount) => new
    { id, merchant = "Tesztbolt", date = "2026-12-01", amount, category = "Egyéb", source = "manual", items = new[] { new { name = "Tej", amount } } };
    private static async Task<CreatedInvitationDto> InviteAsync(HttpClient client, string path, string role)
    {
        using var response = await client.PostAsJsonAsync(path + "/invitations", new { role });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedInvitationDto>())!;
    }
    private static async Task<HttpClient> NewAccountAsync(HouseholdApplication app)
    {
        var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        await CsrfAsync(client);
        using var response = await client.PostAsJsonAsync("/api/register", new { email = Guid.NewGuid() + "@example.test", password = "Household-Tests-Only-2026" });
        response.EnsureSuccessStatusCode();
        await CsrfAsync(client);
        return client;
    }
    private static async Task CsrfAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<SessionDto>("/api/session");
        client.DefaultRequestHeaders.Remove("X-Szamlazo-Csrf");
        client.DefaultRequestHeaders.Add("X-Szamlazo-Csrf", session!.Csrf);
    }
    private sealed record Identifier(Guid Id);
    private sealed class HouseholdApplication : WebApplicationFactory<Program>
    {
        private readonly string _directory = Directory.CreateTempSubdirectory("szamlazo-households-").FullName;
        public ControlledClock Clock { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Storage:Directory", _directory);
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services => { services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(Clock); });
        }
        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(_directory, recursive: true);
        }
    }
    private sealed class ControlledClock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now += duration;
    }
}
