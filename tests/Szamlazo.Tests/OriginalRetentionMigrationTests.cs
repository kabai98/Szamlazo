using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure;
using Szamlazo.Infrastructure.Identity;
using Szamlazo.Infrastructure.Persistence;
using Xunit;

namespace Szamlazo.Tests;

public sealed class OriginalRetentionMigrationTests
{
    [Fact]
    public async Task Existing_preferences_and_shared_expenses_survive_with_retention_disabled()
    {
        var directory = Directory.CreateTempSubdirectory("szamlazo-retention-migration-").FullName;
        try
        {
            var services = new ServiceCollection().AddLogging().AddInfrastructure(directory);
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<LedgerDb>();
            await db.GetService<IMigrator>().MigrateAsync("20261203171404_AddHouseholdSharing");
            db.Users.Add(new Account { Id = "owner", UserName = "owner" });
            await db.SaveChangesAsync();
            var householdId = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO AccountSettings (OwnerId, DefaultCategory, StartPage) VALUES ('owner', {(int)SpendingCategory.Groceries}, {(int)StartPage.Expenses});
                INSERT INTO Households (Id, Name, CreatedAtUtc) VALUES ({householdId}, 'Régi háztartás', {DateTime.UtcNow});
                INSERT INTO HouseholdMemberships (HouseholdId, AccountId, Role) VALUES ({householdId}, 'owner', {(int)HouseholdRole.Owner});
                INSERT INTO Expenses (OwnerId, Id, Merchant, Date, AmountMinor, Category, Source, HouseholdId)
                VALUES ('owner', {Guid.NewGuid()}, 'Régi bolt', '2026-12-01', 123400, 'Egyéb', 'pdf', {householdId});
                """);
            await DatabaseSetup.MigrateAsync(db);
            var settings = await db.AccountSettings.SingleAsync();
            Assert.False(settings.KeepOriginalFiles);
            Assert.Equal(SpendingCategory.Groceries, settings.DefaultCategory);
            Assert.Equal(StartPage.Expenses, settings.StartPage);
            var expense = await db.Expenses.SingleAsync();
            Assert.Null(expense.StoredDocumentId);
            Assert.Equal(householdId, expense.HouseholdId);
            Assert.Equal(123400, expense.AmountMinor);
            Assert.Single(await db.HouseholdMemberships.ToListAsync());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }
}
