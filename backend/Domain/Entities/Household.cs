using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain.Entities;

public sealed class Household
{
    public const int MaximumMembers = 100;
    private readonly List<HouseholdMembership> _members = [];
    private Household() { }

    public Household(Guid id, string name, string ownerId, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Hiányzó háztartásazonosító.", nameof(id));
        Id = id;
        Rename(name);
        CreatedAtUtc = createdAtUtc;
        _members.Add(new HouseholdMembership(id, ownerId, HouseholdRole.Owner));
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<HouseholdMembership> Members => _members;

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        if (name.Length is < 1 or > 120 || name.Any(char.IsControl))
            throw new ArgumentException("A háztartás neve 1–120 karakter lehet.", nameof(name));
        Name = name;
    }

    public void AddMember(string accountId, HouseholdRole role)
    {
        if (Members.Any(member => member.AccountId == accountId)) throw new InvalidOperationException("A fiók már tagja ennek a háztartásnak.");
        if (Members.Count >= MaximumMembers) throw new InvalidOperationException("Egy háztartásban legfeljebb 100 tag lehet.");
        _members.Add(new HouseholdMembership(Id, accountId, role));
    }

    public void ChangeRole(string accountId, HouseholdRole role)
    {
        var member = Members.Single(value => value.AccountId == accountId);
        EnsureOwnerRemains(member, role == HouseholdRole.Owner);
        member.ChangeRole(role);
    }

    public void RemoveMember(string accountId)
    {
        var member = Members.Single(value => value.AccountId == accountId);
        EnsureOwnerRemains(member, remainsOwner: false);
        _members.Remove(member);
    }

    private void EnsureOwnerRemains(HouseholdMembership member, bool remainsOwner)
    {
        if (member.Role == HouseholdRole.Owner && !remainsOwner && Members.Count(value => value.Role == HouseholdRole.Owner) == 1)
            throw new InvalidOperationException("Az utolsó tulajdonos előbb adja át a tulajdonosi szerepet egy másik tagnak.");
    }
}
