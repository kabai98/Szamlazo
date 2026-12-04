using Microsoft.EntityFrameworkCore;
using Szamlazo.Application.Contracts;
using Szamlazo.Domain.Entities;

namespace Szamlazo.Infrastructure.Persistence;

internal sealed class EfAccountSettingsStore(LedgerDb db) : IAccountSettingsStore
{
    public Task<AccountSettings?> GetAsync(string ownerId, CancellationToken token) =>
        db.AccountSettings.AsNoTracking().SingleOrDefaultAsync(settings => settings.OwnerId == ownerId, token);

    public async Task SaveAsync(AccountSettings settings, CancellationToken token)
    {
        // One atomic upsert also handles simultaneous first saves from web and mobile.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "AccountSettings" ("OwnerId", "DefaultCategory", "StartPage", "KeepOriginalFiles")
            VALUES ({settings.OwnerId}, {(int)settings.DefaultCategory}, {(int)settings.StartPage}, {settings.KeepOriginalFiles})
            ON CONFLICT("OwnerId") DO UPDATE SET
                "DefaultCategory" = excluded."DefaultCategory", "StartPage" = excluded."StartPage",
                "KeepOriginalFiles" = excluded."KeepOriginalFiles";
            """, token);
    }
}
