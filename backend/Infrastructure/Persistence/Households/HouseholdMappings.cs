using Microsoft.EntityFrameworkCore;
using Szamlazo.Domain.Entities;
using Szamlazo.Infrastructure.Identity;

namespace Szamlazo.Infrastructure.Persistence.Households;

internal static class HouseholdMappings
{
    public static void ConfigureHouseholds(this ModelBuilder model)
    {
        var households = model.Entity<Household>();
        households.HasKey(value => value.Id);
        households.Property(value => value.Name).HasMaxLength(120);
        households.HasMany(value => value.Members).WithOne().HasForeignKey(value => value.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        var members = model.Entity<HouseholdMembership>();
        members.HasKey(value => new { value.HouseholdId, value.AccountId });
        members.HasIndex(value => new { value.AccountId, value.HouseholdId });
        members.HasOne<Account>().WithMany().HasForeignKey(value => value.AccountId).OnDelete(DeleteBehavior.Restrict);
        var invitations = model.Entity<HouseholdInvitation>();
        invitations.HasKey(value => value.Id);
        invitations.HasIndex(value => value.TokenHash).IsUnique();
        invitations.Property(value => value.TokenHash).HasMaxLength(64);
        invitations.HasIndex(value => new { value.HouseholdId, value.ExpiresAtUtc });
        invitations.HasOne<Household>().WithMany().HasForeignKey(value => value.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        var budgets = model.Entity<HouseholdBudget>();
        budgets.HasKey(value => new { value.HouseholdId, value.Month });
        budgets.HasOne<Household>().WithMany().HasForeignKey(value => value.HouseholdId).OnDelete(DeleteBehavior.Cascade);
        var expenses = model.Entity<Expense>();
        expenses.HasIndex(value => new { value.HouseholdId, value.Date });
        expenses.HasIndex(value => new { value.HouseholdId, value.Id }).IsUnique();
        expenses.HasOne<Household>().WithMany().HasForeignKey(value => value.HouseholdId).OnDelete(DeleteBehavior.Restrict);
    }
}
