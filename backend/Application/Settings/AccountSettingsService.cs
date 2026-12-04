using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Services;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Settings;

public sealed class AccountSettingsService(IAccountSettingsStore store)
{
    public async Task<AccountSettingsDto> GetAsync(string ownerId, CancellationToken token)
    {
        var settings = await store.GetAsync(ownerId, token) ?? new AccountSettings(ownerId);
        return new(SpendingCategories.Label(settings.DefaultCategory), settings.StartPage, settings.KeepOriginalFiles);
    }

    public async Task SaveAsync(string ownerId, AccountSettingsInput input, CancellationToken token)
    {
        var category = SpendingCategories.FromLabel(input.DefaultCategory);
        if (category is null || input.StartPage is not { } startPage || !Enum.IsDefined(startPage))
            throw new LedgerRequestException("Válassz érvényes alapértelmezett kategóriát és kezdőoldalt.");

        var settings = await store.GetAsync(ownerId, token) ?? new AccountSettings(ownerId);
        settings.ChangePreferences(category.Value, startPage, input.KeepOriginalFiles ?? settings.KeepOriginalFiles);
        await store.SaveAsync(settings, token);
    }
}
