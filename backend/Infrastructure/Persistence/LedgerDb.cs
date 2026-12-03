using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure.Identity;
using Szamlazo.Infrastructure.Persistence.Households;

namespace Szamlazo.Infrastructure.Persistence;

public sealed class LedgerDb(DbContextOptions<LedgerDb> options) : IdentityDbContext<Account>(options)
{
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<AccountSettings> AccountSettings => Set<AccountSettings>();
    public DbSet<Household> Households => Set<Household>();
    public DbSet<HouseholdMembership> HouseholdMemberships => Set<HouseholdMembership>();
    public DbSet<HouseholdInvitation> HouseholdInvitations => Set<HouseholdInvitation>();
    public DbSet<HouseholdBudget> HouseholdBudgets => Set<HouseholdBudget>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.ConfigureHouseholds();

        var expenses = model.Entity<Expense>();
        expenses.HasKey(expense => new { expense.OwnerId, expense.Id });
        expenses.HasIndex(expense => new { expense.OwnerId, expense.Date });
        expenses.Property(expense => expense.Category)
            .HasConversion(value => SpendingCategories.Label(value), label => SpendingCategories.Parse(label));
        expenses.Property(expense => expense.Source)
            .HasConversion(value => value.ToString().ToLowerInvariant(), label => Enum.Parse<ExpenseSource>(label, true));
        expenses.OwnsMany(expense => expense.Items, items =>
        {
            items.Property(item => item.Id).ValueGeneratedNever();
            items.WithOwner().HasForeignKey("OwnerId", "ExpenseId");
            items.HasKey("OwnerId", "ExpenseId", nameof(ExpenseItem.Id));
        });

        model.Entity<Budget>().HasKey(budget => new { budget.OwnerId, budget.Month });

        var settings = model.Entity<AccountSettings>();
        settings.HasKey(value => value.OwnerId);
        settings.HasOne<Account>().WithOne().HasForeignKey<AccountSettings>(value => value.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
