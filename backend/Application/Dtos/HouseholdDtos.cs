using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Dtos;

public sealed record HouseholdNameInput(string? Name);
public sealed record HouseholdRoleInput(HouseholdRole Role);
public sealed record AcceptInvitationInput(string? Token);
public sealed record HouseholdSummaryDto(Guid Id, string Name, HouseholdRole Role, int MemberCount, DateTime CreatedAtUtc);
public sealed record HouseholdPageDto(IReadOnlyList<HouseholdSummaryDto> Items, int TotalCount, int Page, int PageSize);
public sealed record HouseholdMemberDto(string AccountId, string DisplayName, HouseholdRole Role, bool IsCurrentAccount);
public sealed record HouseholdInvitationDto(Guid Id, HouseholdRole Role, DateTime ExpiresAtUtc, DateTime? ClosedAtUtc, bool Accepted);
public sealed record HouseholdDetailsDto(Guid Id, string Name, HouseholdRole Role, IReadOnlyList<HouseholdMemberDto> Members,
    IReadOnlyList<HouseholdInvitationDto> Invitations);
public sealed record CreatedInvitationDto(Guid Id, string Token, DateTime ExpiresAtUtc);
