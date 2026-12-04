using Microsoft.EntityFrameworkCore;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Households;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Szamlazo.Domain;
using Szamlazo.Infrastructure.Documents;
using Szamlazo.Application.Services;

namespace Szamlazo.Infrastructure.Persistence.Households;

internal sealed class EfHouseholdLedgerStore(LedgerDb db, DocumentAttachmentRules documents) : IHouseholdLedgerStore
{
    public async Task<HouseholdLedgerSnapshot> LoadAsync(string accountId, Guid householdId, DateOnly start, DateOnly end, string month, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var role = await RoleAsync(accountId, householdId, token);
        var current = await db.Expenses.AsNoTracking().Where(value => value.HouseholdId == householdId && value.Date >= start && value.Date < end)
            .OrderByDescending(value => value.Date).ThenBy(value => value.Id).ToListAsync(token);
        var previousStart = start.AddMonths(-1);
        var previous = await db.Expenses.Where(value => value.HouseholdId == householdId && value.Date >= previousStart && value.Date < start)
            .SumAsync(value => value.AmountMinor, token);
        var budget = await db.HouseholdBudgets.Where(value => value.HouseholdId == householdId && value.Month == month)
            .Select(value => (long?)value.AmountMinor).SingleOrDefaultAsync(token);
        var creators = current.Select(value => value.OwnerId).Distinct().ToArray();
        var names = await db.Users.Where(value => creators.Contains(value.Id)).ToDictionaryAsync(value => value.Id, value => value.Email ?? "Tag", token);
        await transaction.CommitAsync(token);
        return new HouseholdLedgerSnapshot(current, previous, budget, names, role);
    }

    public async Task InsertAsync(string accountId, Guid householdId, IReadOnlyList<Expense> expenses, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        Writable(await RoleAsync(accountId, householdId, token));
        var ids = expenses.Select(value => value.Id).ToArray();
        if (await db.Expenses.AnyAsync(value => value.OwnerId == accountId && ids.Contains(value.Id) && value.HouseholdId != householdId, token))
            throw new HouseholdProblem("Egy meglévő kiadás célja nem változtatható meg.", HouseholdProblemKind.Conflict);
        var saved = await db.Expenses.Where(value => value.HouseholdId == householdId && ids.Contains(value.Id))
            .Select(value => new { value.Id, value.OwnerId }).ToListAsync(token);
        if (saved.Any(value => value.OwnerId != accountId)) throw new HouseholdProblem("A kiadás azonosítója már foglalt.", HouseholdProblemKind.Conflict);
        var savedIds = saved.Select(value => value.Id).ToHashSet();
        var added = expenses.Where(value => !savedIds.Contains(value.Id)).ToArray();
        await documents.AttachAsync(accountId, householdId, added, token);
        db.Expenses.AddRange(added);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task UpdateAsync(string accountId, Guid householdId, Expense updated, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var role = await RoleAsync(accountId, householdId, token);
        var expense = await db.Expenses.SingleOrDefaultAsync(value => value.HouseholdId == householdId && value.Id == updated.Id, token) ?? throw HouseholdProblem.Missing();
        Editable(role, accountId, expense);
        if (updated.StoredDocumentId is not null && updated.StoredDocumentId != expense.StoredDocumentId)
            throw new LedgerRequestException("Az eredeti dokumentum kapcsolata szerkesztéskor nem módosítható.");
        expense.Merchant = updated.Merchant;
        expense.Date = updated.Date;
        expense.AmountMinor = updated.AmountMinor;
        expense.Category = updated.Category;
        expense.PaymentMethod = updated.PaymentMethod;
        expense.TransactionTime = updated.TransactionTime;
        expense.Items.Clear();
        expense.Items.AddRange(updated.Items);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task DeleteAsync(string accountId, Guid householdId, Guid expenseId, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var role = await RoleAsync(accountId, householdId, token);
        var expense = await db.Expenses.SingleOrDefaultAsync(value => value.HouseholdId == householdId && value.Id == expenseId, token) ?? throw HouseholdProblem.Missing();
        Editable(role, accountId, expense);
        db.Expenses.Remove(expense);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task SetBudgetAsync(string accountId, Guid householdId, string month, long? amountMinor, CancellationToken token)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        Writable(await RoleAsync(accountId, householdId, token));
        var budget = await db.HouseholdBudgets.FindAsync([householdId, month], token);
        if (amountMinor is null) { if (budget is not null) db.HouseholdBudgets.Remove(budget); }
        else if (budget is not null) budget.ChangeAmount(amountMinor.Value);
        else db.HouseholdBudgets.Add(new HouseholdBudget(householdId, month, amountMinor.Value));
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    private async Task<HouseholdRole> RoleAsync(string accountId, Guid householdId, CancellationToken token) =>
        await db.HouseholdMemberships.Where(value => value.HouseholdId == householdId && value.AccountId == accountId)
            .Select(value => (HouseholdRole?)value.Role).SingleOrDefaultAsync(token) ?? throw HouseholdProblem.Missing();
    private static void Writable(HouseholdRole role) { if (!HouseholdPermissions.CanWrite(role)) throw HouseholdProblem.Forbidden(); }
    private static void Editable(HouseholdRole role, string accountId, Expense expense)
    {
        Writable(role);
        if (!HouseholdPermissions.CanEdit(role, accountId, expense.OwnerId)) throw HouseholdProblem.Forbidden();
    }
}
