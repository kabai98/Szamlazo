using Szamlazo.Application.Dtos;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Contracts;

public interface IHouseholdStore
{
    Task<HouseholdPageDto> ListAsync(string accountId, int page, int pageSize, CancellationToken token);
    Task<HouseholdDetailsDto> GetAsync(string accountId, Guid id, CancellationToken token);
    Task CreateAsync(Household household, CancellationToken token);
    Task RenameAsync(string accountId, Guid id, string name, CancellationToken token);
    Task InviteAsync(string accountId, HouseholdInvitation invitation, DateTime nowUtc, CancellationToken token);
    Task<Guid> AcceptAsync(string accountId, string tokenHash, DateTime nowUtc, CancellationToken token);
    Task RevokeAsync(string accountId, Guid id, Guid invitationId, DateTime nowUtc, CancellationToken token);
    Task ChangeRoleAsync(string accountId, Guid id, string memberId, HouseholdRole role, CancellationToken token);
    Task RemoveMemberAsync(string accountId, Guid id, string memberId, CancellationToken token);
}
