using Szamlazo.Domain;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Xunit;

namespace Szamlazo.Tests;

public sealed class HouseholdDomainTests
{
    [Fact]
    public void Last_owner_cannot_leave_or_be_demoted_until_another_owner_exists()
    {
        var household = new Household(Guid.NewGuid(), "Család", "owner", DateTime.UtcNow);
        household.AddMember("member", HouseholdRole.Member);

        Assert.Throws<InvalidOperationException>(() => household.RemoveMember("owner"));
        Assert.Throws<InvalidOperationException>(() => household.ChangeRole("owner", HouseholdRole.Viewer));
        Assert.Throws<InvalidOperationException>(() => household.AddMember("member", HouseholdRole.Viewer));

        household.ChangeRole("member", HouseholdRole.Owner);
        household.RemoveMember("owner");
        Assert.Equal(HouseholdRole.Owner, Assert.Single(household.Members).Role);
    }

    [Theory]
    [InlineData(HouseholdRole.Owner, true, true)]
    [InlineData(HouseholdRole.Member, true, false)]
    [InlineData(HouseholdRole.Viewer, false, false)]
    [InlineData((HouseholdRole)99, false, false)]
    public void Editing_depends_on_role_and_creator(HouseholdRole role, bool own, bool other)
    {
        Assert.Equal(own, HouseholdPermissions.CanEdit(role, "actor", "actor"));
        Assert.Equal(other, HouseholdPermissions.CanEdit(role, "actor", "someone-else"));
        Assert.Equal(own, HouseholdPermissions.CanWrite(role));
    }

    [Fact]
    public void Invitations_expire_and_can_only_be_accepted_once()
    {
        var now = DateTime.UtcNow;
        var invitation = new HouseholdInvitation(Guid.NewGuid(), "hash", HouseholdRole.Member, now.AddDays(7));
        invitation.Accept("new-member", now);
        Assert.False(invitation.IsAvailable(now));
        Assert.Throws<InvalidOperationException>(() => invitation.Accept("other", now));
        var expired = new HouseholdInvitation(Guid.NewGuid(), "hash2", HouseholdRole.Viewer, now);
        Assert.Throws<InvalidOperationException>(() => expired.Accept("member", now));
        var revoked = new HouseholdInvitation(Guid.NewGuid(), "hash3", HouseholdRole.Viewer, now.AddDays(7));
        revoked.Revoke(now);
        Assert.Throws<InvalidOperationException>(() => revoked.Accept("member", now));
    }
}
