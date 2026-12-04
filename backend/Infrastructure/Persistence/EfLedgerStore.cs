using Microsoft.EntityFrameworkCore;
using Szamlazo.Application.Contracts;
using Szamlazo.Domain.Entities;
using Szamlazo.Application.Services;
using Szamlazo.Infrastructure.Documents;

namespace Szamlazo.Infrastructure.Persistence;

internal sealed class EfLedgerStore(LedgerDb db, DocumentAttachmentRules documents) : ILedgerStore
{
    public async Task<IReadOnlyList<Expense>> LoadMonthAsync(string owner, DateOnly start, DateOnly end, CancellationToken token) =>
        await ForPeriod(owner, start, end).OrderByDescending(expense => expense.Date)
            .ThenByDescending(expense => expense.Id).ToListAsync(token);

    public Task<long> TotalAsync(string owner, DateOnly start, DateOnly end, CancellationToken token) =>
        ForPeriod(owner, start, end).SumAsync(expense => expense.AmountMinor, token);

    public Task<long?> GetBudgetAsync(string owner, string month, CancellationToken token) =>
        db.Budgets.Where(budget => budget.OwnerId == owner && budget.Month == month)
            .Select(budget => (long?)budget.AmountMinor).SingleOrDefaultAsync(token);

    public async Task InsertNewAsync(string owner, IReadOnlyList<Expense> expenses, CancellationToken token)
    {
        var identifiers = expenses.Select(expense => expense.Id).ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(token);

        if (await db.Expenses.AnyAsync(expense => expense.OwnerId == owner && identifiers.Contains(expense.Id) && expense.HouseholdId != null, token))
            throw new LedgerRequestException("Ez az azonosító már egy közös kiadáshoz tartozik. A cél utólag nem változtatható.");

        // The client retains these identifiers when retrying a save.
        var saved = await db.Expenses.Where(expense => expense.OwnerId == owner && identifiers.Contains(expense.Id))
            .Select(expense => expense.Id).ToHashSetAsync(token);
        var added = expenses.Where(expense => !saved.Contains(expense.Id)).ToArray();
        await documents.AttachAsync(owner, null, added, token);
        db.Expenses.AddRange(added);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }

    public async Task<bool> UpdateAsync(Expense updated, CancellationToken token)
    {
        var expense = await db.Expenses.SingleOrDefaultAsync(value => value.OwnerId == updated.OwnerId && value.Id == updated.Id && value.HouseholdId == null, token);
        if (expense is null)
            return false;

        if (updated.StoredDocumentId is not null && updated.StoredDocumentId != expense.StoredDocumentId)
            throw new LedgerRequestException("Az eredeti dokumentum kapcsolata szerkesztéskor nem módosítható.");

        expense.PaymentMethod = updated.PaymentMethod;
        expense.TransactionTime = updated.TransactionTime;
        expense.Merchant = updated.Merchant;
        expense.Date = updated.Date;
        expense.AmountMinor = updated.AmountMinor;
        expense.Category = updated.Category;
        expense.Items.Clear();
        expense.Items.AddRange(updated.Items);
        await db.SaveChangesAsync(token);
        return true;
    }

    public async Task<bool> DeleteAsync(string owner, Guid id, CancellationToken token)
    {
        var expense = await db.Expenses.SingleOrDefaultAsync(value => value.OwnerId == owner && value.Id == id && value.HouseholdId == null, token);
        if (expense is null)
            return false;

        db.Expenses.Remove(expense);
        await db.SaveChangesAsync(token);
        return true;
    }

    public async Task SetBudgetAsync(string owner, string month, long? amountMinor, CancellationToken token)
    {
        if (amountMinor is null)
        {
            await db.Budgets.Where(budget => budget.OwnerId == owner && budget.Month == month).ExecuteDeleteAsync(token);
            return;
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO Budgets (OwnerId, Month, AmountMinor) VALUES ({owner}, {month}, {amountMinor})
            ON CONFLICT (OwnerId, Month) DO UPDATE SET AmountMinor = excluded.AmountMinor
            """, token);
    }

    private IQueryable<Expense> ForPeriod(string owner, DateOnly start, DateOnly end) =>
        db.Expenses.AsNoTracking().Where(expense => expense.OwnerId == owner && expense.HouseholdId == null && expense.Date >= start && expense.Date < end);
}
