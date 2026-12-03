using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain.Entities;

public sealed class HouseholdMembership
{
    private HouseholdMembership() { }
    public HouseholdMembership(Guid householdId, string accountId, HouseholdRole role)
    {
        if (householdId == Guid.Empty) throw new ArgumentException("Hiányzó háztartásazonosító.", nameof(householdId));
        ArgumentException.ThrowIfNullOrWhiteSpace(accountId);
        HouseholdId = householdId;
        AccountId = accountId;
        ChangeRole(role);
    }
    public Guid HouseholdId { get; private set; }
    public string AccountId { get; private set; } = "";
    public HouseholdRole Role { get; private set; }
    internal void ChangeRole(HouseholdRole role)
    {
        if (!Enum.IsDefined(role)) throw new ArgumentOutOfRangeException(nameof(role));
        Role = role;
    }
}
