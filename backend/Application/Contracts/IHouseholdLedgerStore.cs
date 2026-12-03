using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Contracts;

public sealed record HouseholdLedgerSnapshot(IReadOnlyList<Expense> Expenses, long Previous, long? Budget,
    IReadOnlyDictionary<string, string> Creators, HouseholdRole Role);

public interface IHouseholdLedgerStore
{
    Task<HouseholdLedgerSnapshot> LoadAsync(string accountId, Guid householdId, DateOnly start, DateOnly end, string month, CancellationToken token);
    Task InsertAsync(string accountId, Guid householdId, IReadOnlyList<Expense> expenses, CancellationToken token);
    Task UpdateAsync(string accountId, Guid householdId, Expense updated, CancellationToken token);
    Task DeleteAsync(string accountId, Guid householdId, Guid expenseId, CancellationToken token);
    Task SetBudgetAsync(string accountId, Guid householdId, string month, long? amountMinor, CancellationToken token);
}
