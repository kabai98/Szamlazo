using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Szamlazo.Infrastructure;
using Szamlazo.Infrastructure.Persistence;
using Xunit;

namespace Szamlazo.Tests;

public sealed class HouseholdMigrationTests
{
    [Fact]
    public async Task Existing_expenses_remain_personal_when_household_schema_is_added()
    {
        var directory = Directory.CreateTempSubdirectory("szamlazo-household-migration-").FullName;
        try
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructure(directory);
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<LedgerDb>();
            await db.GetService<IMigrator>().MigrateAsync("20261201003320_AddAccountSettings");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO Expenses (OwnerId, Id, Merchant, Date, AmountMinor, Category, Source)
                VALUES ('legacy', '00000000-0000-0000-0000-000000000001', 'Régi bolt', '2026-12-01', 123400, 'Egyéb', 'manual');
                """);
            await DatabaseSetup.MigrateAsync(db);
            var expense = await db.Expenses.SingleAsync();
            Assert.Null(expense.HouseholdId);
            Assert.Equal(123400, expense.AmountMinor);
            Assert.Empty(await db.Households.ToListAsync());
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Directory.Delete(directory, recursive: true);
        }
    }
}
