using Microsoft.EntityFrameworkCore;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Households;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Infrastructure.Persistence.Households;

internal sealed class EfHouseholdStore(LedgerDb db) : IHouseholdStore
{
    public async Task<HouseholdPageDto> ListAsync(string accountId, int page, int pageSize, CancellationToken token)
    {
        var query = db.HouseholdMemberships.AsNoTracking().Where(member => member.AccountId == accountId)
            .Join(db.Households, member => member.HouseholdId, household => household.Id, (member, household) => new { member, household });
        var count = await query.CountAsync(token);
        var items = await query.OrderBy(value => value.household.Name).ThenBy(value => value.household.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(value => new HouseholdSummaryDto(value.household.Id, value.household.Name, value.member.Role,
                value.household.Members.Count, value.household.CreatedAtUtc)).ToListAsync(token);
        return new HouseholdPageDto(items, count, page, pageSize);
    }
    public async Task<HouseholdDetailsDto> GetAsync(string accountId, Guid id, CancellationToken token)
    {
        var household = await AccessibleAsync(accountId, id, token);
        var role = household.Members.Single(value => value.AccountId == accountId).Role;
        var memberIds = household.Members.Select(value => value.AccountId).ToArray();
        var names = await db.Users.Where(value => memberIds.Contains(value.Id)).ToDictionaryAsync(value => value.Id, value => value.Email ?? "Tag", token);
        var members = household.Members.OrderBy(value => value.Role).ThenBy(value => names.GetValueOrDefault(value.AccountId))
            .Select(value => new HouseholdMemberDto(value.AccountId, names.GetValueOrDefault(value.AccountId, "Tag"), value.Role, value.AccountId == accountId)).ToArray();
        var invitations = role == HouseholdRole.Owner ? await db.HouseholdInvitations.AsNoTracking().Where(value => value.HouseholdId == id)
            .OrderBy(value => value.ClosedAtUtc != null).ThenByDescending(value => value.ExpiresAtUtc).Take(50)
            .Select(value => new HouseholdInvitationDto(value.Id, value.Role, value.ExpiresAtUtc, value.ClosedAtUtc, value.AcceptedBy != null)).ToListAsync(token) : [];
        return new HouseholdDetailsDto(id, household.Name, role, members, invitations);
    }
    public async Task CreateAsync(Household household, CancellationToken token)
    {
        db.Households.Add(household);
        await db.SaveChangesAsync(token);
    }
    public async Task RenameAsync(string accountId, Guid id, string name, CancellationToken token)
    {
        await MutateAsync(accountId, id, household => { Owner(household, accountId); household.Rename(name); }, token);
    }
    public async Task InviteAsync(string accountId, HouseholdInvitation invitation, DateTime nowUtc, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        Owner(await AccessibleAsync(accountId, invitation.HouseholdId, token), accountId);
        if (await db.HouseholdInvitations.CountAsync(value => value.HouseholdId == invitation.HouseholdId && value.ClosedAtUtc == null && value.ExpiresAtUtc > nowUtc, token) >= 20)
            throw new HouseholdProblem("Legfeljebb 20 aktív meghívó lehet; előbb vonj vissza egyet.");
        db.HouseholdInvitations.Add(invitation);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
    public async Task<Guid> AcceptAsync(string accountId, string tokenHash, DateTime nowUtc, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var invitation = await db.HouseholdInvitations.SingleOrDefaultAsync(value => value.TokenHash == tokenHash, token);
        if (invitation is null || !invitation.IsAvailable(nowUtc)) throw new HouseholdProblem("A meghívó lejárt, visszavont vagy már felhasznált.");
        var household = await db.Households.Include(value => value.Members).SingleAsync(value => value.Id == invitation.HouseholdId, token);
        if (household.Members.Any(value => value.AccountId == accountId)) throw new HouseholdProblem("Már tagja vagy ennek a háztartásnak; a meghívót nem használtuk fel.");
        try { household.AddMember(accountId, invitation.Role); invitation.Accept(accountId, nowUtc); }
        catch (InvalidOperationException exception) { throw new HouseholdProblem(exception.Message, HouseholdProblemKind.Conflict); }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return household.Id;
    }
    public async Task RevokeAsync(string accountId, Guid id, Guid invitationId, DateTime nowUtc, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        Owner(await AccessibleAsync(accountId, id, token), accountId);
        var invitation = await db.HouseholdInvitations.SingleOrDefaultAsync(value => value.Id == invitationId && value.HouseholdId == id, token) ?? throw HouseholdProblem.Missing();
        invitation.Revoke(nowUtc);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
    public Task ChangeRoleAsync(string accountId, Guid id, string memberId, HouseholdRole role, CancellationToken token) =>
        MutateAsync(accountId, id, household => { Owner(household, accountId); Member(household, memberId); household.ChangeRole(memberId, role); }, token);
    public Task RemoveMemberAsync(string accountId, Guid id, string memberId, CancellationToken token) =>
        MutateAsync(accountId, id, household => { if (accountId != memberId) Owner(household, accountId); Member(household, memberId); household.RemoveMember(memberId); }, token);

    private async Task MutateAsync(string accountId, Guid id, Action<Household> change, CancellationToken token)
    {
        // SQLite's write transaction keeps role checks and the last-owner invariant atomic.
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var household = await AccessibleAsync(accountId, id, token);
        try { change(household); }
        catch (InvalidOperationException exception) { throw new HouseholdProblem(exception.Message, HouseholdProblemKind.Conflict); }
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
    private async Task<Household> AccessibleAsync(string accountId, Guid id, CancellationToken token) =>
        await db.Households.Include(value => value.Members).SingleOrDefaultAsync(value => value.Id == id && value.Members.Any(member => member.AccountId == accountId), token)
        ?? throw HouseholdProblem.Missing();
    private static void Owner(Household household, string accountId)
    {
        if (household.Members.Single(value => value.AccountId == accountId).Role != HouseholdRole.Owner) throw HouseholdProblem.Forbidden();
    }
    private static void Member(Household household, string memberId)
    {
        if (!household.Members.Any(value => value.AccountId == memberId)) throw HouseholdProblem.Missing();
    }
}
