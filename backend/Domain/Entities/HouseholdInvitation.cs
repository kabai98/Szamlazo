using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain.Entities;

public sealed class HouseholdInvitation
{
    private HouseholdInvitation() { }
    public HouseholdInvitation(Guid householdId, string tokenHash, HouseholdRole role, DateTime expiresAtUtc)
    {
        if (role is not (HouseholdRole.Member or HouseholdRole.Viewer))
            throw new ArgumentException("Meghívóval tag vagy megtekintő csatlakozhat.");
        Id = Guid.NewGuid();
        HouseholdId = householdId;
        TokenHash = tokenHash;
        Role = role;
        ExpiresAtUtc = expiresAtUtc;
    }
    public Guid Id { get; private set; }
    public Guid HouseholdId { get; private set; }
    public string TokenHash { get; private set; } = "";
    public HouseholdRole Role { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }
    public string? AcceptedBy { get; private set; }
    public bool IsAvailable(DateTime nowUtc) => ClosedAtUtc is null && ExpiresAtUtc > nowUtc;
    public void Revoke(DateTime nowUtc) { ClosedAtUtc ??= nowUtc; }
    public void Accept(string accountId, DateTime nowUtc)
    {
        if (!IsAvailable(nowUtc)) throw new InvalidOperationException("A meghívó lejárt, visszavont vagy már felhasznált.");
        AcceptedBy = accountId;
        ClosedAtUtc = nowUtc;
    }
}
