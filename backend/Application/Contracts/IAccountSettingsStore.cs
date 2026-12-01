using Szamlazo.Domain.Entities;

namespace Szamlazo.Application.Contracts;

public interface IAccountSettingsStore
{
    Task<AccountSettings?> GetAsync(string ownerId, CancellationToken token);
    Task SaveAsync(AccountSettings settings, CancellationToken token);
}
