using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Szamlazo.Api.Dtos;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure.Persistence;
using Xunit;

namespace Szamlazo.Tests;

public sealed class OriginalUploadTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };
    private static readonly byte[] Csv = Encoding.UTF8.GetBytes("Név,Dátum,Összeg\nTesztbolt,2026-12-01,1234\nMásik bolt,2026-12-02,500\n");

    [Fact]
    public async Task Original_files_are_opt_in_and_disabling_retention_only_affects_new_uploads()
    {
        await using var app = new UploadApplication();
        using var owner = await AccountAsync(app);
        var defaults = await owner.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json);
        Assert.False(defaults!.KeepOriginalFiles);
        var withoutFile = await PreviewAsync(owner);
        Assert.Null(withoutFile.Document);
        Assert.Empty(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));

        await EnableAsync(owner, true);
        var preview = await PreviewAsync(owner, "../../family.csv");
        var document = Assert.IsType<RetainedDocumentDto>(preview.Document);
        Assert.Equal("family.csv", document.Filename);
        Assert.All(preview.Rows, row => Assert.Equal(document.Id, row.StoredDocumentId));
        Assert.Equal(Csv.Length, document.SizeBytes);
        var path = Assert.Single(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));
        Assert.Equal(Csv, await File.ReadAllBytesAsync(path));
        Assert.DoesNotContain("family", Path.GetFileName(path));

        var rows = Inputs(preview);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync("/api/expenses", rows, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync("/api/expenses", rows, Json)).StatusCode);
        var saved = (await owner.GetFromJsonAsync<DashboardDto>("/api/dashboard?month=2026-12", Json))!;
        Assert.Equal(2, saved.Expenses.Count);
        Assert.All(saved.Expenses, value => Assert.Equal(document.Id, value.StoredDocumentId));
        // A delayed cancel after a lost save response must leave the attached original intact.
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/import/{document.Id}/original")).StatusCode);
        Assert.True(File.Exists(path));

        await EnableAsync(owner, false);
        Assert.Null((await PreviewAsync(owner)).Document);
        Assert.True(File.Exists(path));
        using var legacy = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "Egyéb", startPage = "expenses" });
        legacy.EnsureSuccessStatusCode();
        Assert.False((await owner.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json))!.KeepOriginalFiles);
        await EnableAsync(owner, true);
        using var legacyEnabled = await owner.PutAsJsonAsync("/api/settings", new { defaultCategory = "Egyéb", startPage = "overview" });
        legacyEnabled.EnsureSuccessStatusCode();
        Assert.True((await owner.GetFromJsonAsync<AccountSettingsDto>("/api/settings", Json))!.KeepOriginalFiles);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/originals/" + Path.GetFileName(Path.GetDirectoryName(path)) + "/" + Path.GetFileName(path))).StatusCode);
    }

    [Fact]
    public async Task An_original_cannot_be_cancelled_or_attached_by_another_account_or_moved_between_scopes()
    {
        await using var app = new UploadApplication();
        using var owner = await AccountAsync(app);
        using var other = await AccountAsync(app);
        await EnableAsync(owner, true);
        var preview = await PreviewAsync(owner);
        var id = preview.Document!.Id;
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/import/{id}/original")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await other.PostAsJsonAsync("/api/expenses", Inputs(preview), Json)).StatusCode);
        using var created = await owner.PostAsJsonAsync("/api/households", new { name = "Család" });
        var household = (await created.Content.ReadFromJsonAsync<Identifier>())!.Id;
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync($"/api/households/{household}/expenses", Inputs(preview), Json)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/expenses", Inputs(preview), Json)).StatusCode);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDb>();
        var document = await db.StoredDocuments.SingleAsync();
        Assert.Equal(StoredDocumentState.Attached, document.State);
        Assert.Equal(household, document.HouseholdId);
        Assert.Equal(2, await db.Expenses.CountAsync());
    }

    [Fact]
    public async Task Cancelled_failed_and_expired_previews_do_not_leave_original_files()
    {
        await using var app = new UploadApplication();
        using var owner = await AccountAsync(app);
        await EnableAsync(owner, true);
        var cancelled = await PreviewAsync(owner);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/import/{cancelled.Document!.Id}/original")).StatusCode);
        Assert.Empty(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));

        using var invalidForm = Form("bad.exe", Csv);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/import", invalidForm)).StatusCode);
        var expired = await PreviewAsync(owner);
        app.Clock.Advance(TimeSpan.FromHours(25));
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsJsonAsync("/api/expenses", Inputs(expired), Json)).StatusCode);
        using var scope = app.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<IOriginalUploadStore>().CleanupAsync(default));
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<LedgerDb>().StoredDocuments.ToListAsync());
        Assert.Empty(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task A_shared_original_survives_until_its_last_expense_is_deleted()
    {
        await using var app = new UploadApplication();
        using var owner = await AccountAsync(app);
        await EnableAsync(owner, true);
        var preview = await PreviewAsync(owner);
        var rows = Inputs(preview);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PostAsJsonAsync("/api/expenses", rows, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync("/api/expenses/" + rows[0].Id)).StatusCode);
        using (var scope = app.Services.CreateScope())
            Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<IOriginalUploadStore>().CleanupAsync(default));
        Assert.Single(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync("/api/expenses/" + rows[1].Id)).StatusCode);
        using (var scope = app.Services.CreateScope())
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<IOriginalUploadStore>().CleanupAsync(default));
        Assert.Empty(Directory.GetFiles(app.Directory, "*.csv", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task File_write_failure_is_recoverable_without_leaving_a_usable_document()
    {
        await using var app = new UploadApplication();
        using var owner = await AccountAsync(app);
        await EnableAsync(owner, true);
        var blocker = Path.Combine(app.Directory, "originals");
        await File.WriteAllTextAsync(blocker, "Simulated unavailable storage");
        using var form = Form("sample.csv", Csv);
        Assert.Equal(HttpStatusCode.BadRequest, (await owner.PostAsync("/api/import", form)).StatusCode);
        using var scope = app.Services.CreateScope();
        var document = await scope.ServiceProvider.GetRequiredService<LedgerDb>().StoredDocuments.SingleOrDefaultAsync();
        if (document is not null) Assert.Equal(StoredDocumentState.Deleting, document.State);
        File.Delete(blocker);
        await scope.ServiceProvider.GetRequiredService<IOriginalUploadStore>().CleanupAsync(default);
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<LedgerDb>().StoredDocuments.ToListAsync());
    }

    private static List<ExpenseInput> Inputs(ImportPreview preview) => preview.Rows.Select(row => new ExpenseInput(Guid.NewGuid(), row.Merchant,
        row.Date, row.Amount, row.Category, row.Source, row.Items.Select(item => (ItemInput?)item).ToList(),
        StoredDocumentId: preview.Document?.Id)).ToList();
    private static async Task<ImportPreview> PreviewAsync(HttpClient client, string filename = "sample.csv")
    {
        using var form = Form(filename, Csv);
        using var response = await client.PostAsync("/api/import", form);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ImportPreview>(Json))!;
    }
    private static MultipartFormDataContent Form(string filename, byte[] bytes)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(bytes), "file", filename);
        return form;
    }
    private static async Task EnableAsync(HttpClient client, bool enabled)
    {
        using var response = await client.PutAsJsonAsync("/api/settings", new { defaultCategory = "Egyéb", startPage = "overview", keepOriginalFiles = enabled });
        response.EnsureSuccessStatusCode();
    }
    private static async Task<HttpClient> AccountAsync(UploadApplication app)
    {
        var client = app.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        await CsrfAsync(client);
        using var response = await client.PostAsJsonAsync("/api/register", new { email = Guid.NewGuid() + "@example.test", password = "Upload-Tests-Only-2026" });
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
    private sealed class UploadApplication : WebApplicationFactory<Program>
    {
        public string Directory { get; } = System.IO.Directory.CreateTempSubdirectory("szamlazo-originals-").FullName;
        public UploadClock Clock { get; } = new();
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("Storage:Directory", Directory);
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services => { services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(Clock); });
        }
        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            System.IO.Directory.Delete(Directory, recursive: true);
        }
    }
    private sealed class UploadClock : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan duration) => _now += duration;
    }
}
