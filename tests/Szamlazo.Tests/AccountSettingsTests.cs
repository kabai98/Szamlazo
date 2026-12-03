using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Services;
using Szamlazo.Application.Settings;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure;
using Szamlazo.Infrastructure.Identity;
using Szamlazo.Infrastructure.Persistence;
using Xunit;

namespace Szamlazo.Tests;

public sealed class AccountSettingsTests
{
    [Fact]
    public void Domain_rejects_unknown_preferences_without_changing_existing_values()
    {
        var settings = new AccountSettings("owner");
        settings.ChangePreferences(SpendingCategory.Groceries, StartPage.Expenses);

        Assert.Throws<ArgumentOutOfRangeException>(() => settings.ChangePreferences((SpendingCategory)100, StartPage.Overview));
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.ChangePreferences(SpendingCategory.Other, (StartPage)100));

        Assert.Equal(SpendingCategory.Groceries, settings.DefaultCategory);
        Assert.Equal(StartPage.Expenses, settings.StartPage);
    }

    [Fact]
    public async Task Unsaved_account_gets_defaults_without_creating_a_database_row()
    {
        await using var fixture = await SettingsDatabase.CreateAsync();

        var settings = await fixture.Service.GetAsync("owner", default);

        Assert.Equal(new AccountSettingsDto("Egyéb", StartPage.Overview), settings);
        Assert.Empty(await fixture.Db.AccountSettings.ToListAsync());
    }

    [Fact]
    public async Task Updates_survive_reload_and_do_not_change_another_account()
    {
        await using var fixture = await SettingsDatabase.CreateAsync();

        await fixture.Service.SaveAsync("owner", new("Élelmiszer", StartPage.Expenses), default);
        await fixture.Service.SaveAsync("other", new("Közlekedés", StartPage.Overview), default);
        await fixture.Service.SaveAsync("owner", new("Egészség", StartPage.Overview), default);
        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(new AccountSettingsDto("Egészség", StartPage.Overview), await fixture.Service.GetAsync("owner", default));
        Assert.Equal(new AccountSettingsDto("Közlekedés", StartPage.Overview), await fixture.Service.GetAsync("other", default));
        Assert.Equal(2, await fixture.Db.AccountSettings.CountAsync());
    }

    [Theory]
    [InlineData("ismeretlen", StartPage.Overview)]
    [InlineData(null, StartPage.Overview)]
    [InlineData("Élelmiszer", null)]
    [InlineData("Élelmiszer", (StartPage)99)]
    public async Task Invalid_request_does_not_replace_saved_settings(string? category, StartPage? startPage)
    {
        await using var fixture = await SettingsDatabase.CreateAsync();
        await fixture.Service.SaveAsync("owner", new("Lakhatás", StartPage.Expenses), default);

        await Assert.ThrowsAsync<LedgerRequestException>(() =>
            fixture.Service.SaveAsync("owner", new(category, startPage), default));

        Assert.Equal(new AccountSettingsDto("Lakhatás", StartPage.Expenses), await fixture.Service.GetAsync("owner", default));
    }

    [Fact]
    public async Task Migration_preserves_existing_expenses_and_downgrade_only_removes_preferences()
    {
        await using var fixture = await SettingsDatabase.CreateAsync();
        var migrator = fixture.Db.GetService<IMigrator>();
        const string previous = "20261122200113_AddExpenseItemKind";
        await migrator.MigrateAsync(previous);
        // Seed the historical schema directly: the current EF model includes later columns.
        await fixture.Db.Database.ExecuteSqlRawAsync("""
            INSERT INTO Expenses (OwnerId, Id, Merchant, Date, AmountMinor, Category, Source)
            VALUES ('owner', '00000000-0000-0000-0000-000000000001', 'Meglévő bolt', '2026-11-01', 40000, 'Élelmiszer', 'manual');
            INSERT INTO ExpenseItem (OwnerId, ExpenseId, Id, Name, AmountMinor, Kind)
            VALUES ('owner', '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000002', 'Tej', 50000, 0),
                   ('owner', '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000003', 'Akció', -10000, 1);
            """);

        await DatabaseSetup.MigrateAsync(fixture.Db);
        await fixture.Service.SaveAsync("owner", new("Egészség", StartPage.Expenses), default);
        await migrator.MigrateAsync(previous);
        await DatabaseSetup.MigrateAsync(fixture.Db);
        fixture.Db.ChangeTracker.Clear();

        var ledger = new LedgerService(fixture.Provider.GetRequiredService<ILedgerStore>());
        var expense = Assert.Single((await ledger.GetDashboardAsync("owner", "2026-11", default)).Expenses);
        Assert.Equal(400m, expense.Amount);
        Assert.Equal(2, expense.Items.Count);
        Assert.Contains(expense.Items, item => item.Kind == ExpenseItemKind.Discount && item.Amount == -100);
        Assert.Equal(new AccountSettingsDto("Egyéb", StartPage.Overview), await fixture.Service.GetAsync("owner", default));
    }

    private sealed class SettingsDatabase(ServiceProvider provider, string directory) : IAsyncDisposable
    {
        public ServiceProvider Provider => provider;
        public LedgerDb Db => provider.GetRequiredService<LedgerDb>();
        public AccountSettingsService Service => new(provider.GetRequiredService<IAccountSettingsStore>());

        public static async Task<SettingsDatabase> CreateAsync()
        {
            var directory = Directory.CreateTempSubdirectory("szamlazo-settings-").FullName;
            var services = new ServiceCollection().AddLogging().AddInfrastructure(directory);
            var fixture = new SettingsDatabase(services.BuildServiceProvider(), directory);
            await DatabaseSetup.MigrateAsync(fixture.Db);
            fixture.Db.Users.AddRange(new Account { Id = "owner", UserName = "owner" }, new Account { Id = "other", UserName = "other" });
            await fixture.Db.SaveChangesAsync();
            return fixture;
        }

        public async ValueTask DisposeAsync()
        {
            await provider.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }
}
