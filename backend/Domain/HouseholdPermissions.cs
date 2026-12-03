using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain;

public static class HouseholdPermissions
{
    public static bool CanWrite(HouseholdRole role) => role is HouseholdRole.Owner or HouseholdRole.Member;
    public static bool CanEdit(HouseholdRole role, string actorId, string creatorId) =>
        role == HouseholdRole.Owner || role == HouseholdRole.Member && actorId == creatorId;
}
