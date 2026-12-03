using System.Security.Cryptography;
using System.Text;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Households;

public sealed class HouseholdService(IHouseholdStore store, TimeProvider clock)
{
    public Task<HouseholdPageDto> ListAsync(string accountId, int page, int pageSize, CancellationToken token)
    {
        if (page is < 1 or > 10000 || pageSize is < 1 or > 50) throw new HouseholdProblem("Érvénytelen lapozás.");
        return store.ListAsync(accountId, page, pageSize, token);
    }
    public Task<HouseholdDetailsDto> GetAsync(string accountId, Guid id, CancellationToken token) => store.GetAsync(accountId, id, token);
    public async Task<Guid> CreateAsync(string accountId, HouseholdNameInput input, CancellationToken token)
    {
        var household = new Household(Guid.NewGuid(), ValidName(input.Name), accountId, clock.GetUtcNow().UtcDateTime);
        await store.CreateAsync(household, token);
        return household.Id;
    }
    public Task RenameAsync(string accountId, Guid id, HouseholdNameInput input, CancellationToken token) => store.RenameAsync(accountId, id, ValidName(input.Name), token);
    public async Task<CreatedInvitationDto> InviteAsync(string accountId, Guid id, HouseholdRoleInput input, CancellationToken token)
    {
        if (input.Role is not (HouseholdRole.Member or HouseholdRole.Viewer)) throw new HouseholdProblem("Tag vagy megtekintő hívható meg.");
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var now = clock.GetUtcNow().UtcDateTime;
        var invitation = new HouseholdInvitation(id, Hash(rawToken), input.Role, now.AddDays(7));
        await store.InviteAsync(accountId, invitation, now, token);
        return new CreatedInvitationDto(invitation.Id, rawToken, invitation.ExpiresAtUtc);
    }
    public Task<Guid> AcceptAsync(string accountId, AcceptInvitationInput input, CancellationToken token)
    {
        if (input.Token is not { Length: 64 } raw || raw.Any(character => !Uri.IsHexDigit(character))) throw new HouseholdProblem("Érvénytelen meghívó.");
        return store.AcceptAsync(accountId, Hash(raw.ToUpperInvariant()), clock.GetUtcNow().UtcDateTime, token);
    }
    public Task RevokeAsync(string accountId, Guid id, Guid invitationId, CancellationToken token) => store.RevokeAsync(accountId, id, invitationId, clock.GetUtcNow().UtcDateTime, token);
    public Task ChangeRoleAsync(string accountId, Guid id, string memberId, HouseholdRoleInput input, CancellationToken token)
    {
        if (!Enum.IsDefined(input.Role)) throw new HouseholdProblem("Ismeretlen szerepkör.");
        return store.ChangeRoleAsync(accountId, id, memberId, input.Role, token);
    }
    public Task RemoveMemberAsync(string accountId, Guid id, string memberId, CancellationToken token) => store.RemoveMemberAsync(accountId, id, memberId, token);
    private static string ValidName(string? name)
    {
        name = name?.Trim();
        if (name is not { Length: > 0 and <= 120 } || name.Any(char.IsControl)) throw new HouseholdProblem("A háztartás neve 1–120 karakter lehet.");
        return name;
    }
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
