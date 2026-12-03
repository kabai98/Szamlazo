using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Application.Services;
using Szamlazo.Domain;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Households;

public sealed class HouseholdLedgerService(IHouseholdLedgerStore store)
{
    public async Task<DashboardDto> DashboardAsync(string accountId, Guid householdId, string? month, CancellationToken token)
    {
        if (!LedgerService.TryMonth(month, out var start)) throw new HouseholdProblem("A hónap formátuma ÉÉÉÉ-HH.");
        var snapshot = await store.LoadAsync(accountId, householdId, start, start.AddMonths(1), month!, token);
        var dashboard = DashboardBuilder.Build(month!, start, snapshot.Expenses, snapshot.Previous, snapshot.Budget);
        var expenses = snapshot.Expenses.Select(expense => ExpenseMapping.ToDto(expense) with
        {
            HouseholdId = householdId,
            RecordedBy = snapshot.Creators.GetValueOrDefault(expense.OwnerId, "Korábbi tag"),
            CanEdit = HouseholdPermissions.CanEdit(snapshot.Role, accountId, expense.OwnerId)
        }).ToArray();
        return dashboard with { Expenses = expenses };
    }

    public Task SaveAsync(string accountId, Guid householdId, List<ExpenseInput?> input, CancellationToken token)
    {
        if (input.Count is < 1 or > 200 || input.Any(value => value is null) || input.Select(value => value!.Id).Distinct().Count() != input.Count)
            throw new HouseholdProblem("Egyszerre 1–200 különböző kiadás menthető.");
        var expenses = input.Select(value => ExpenseMapping.Create(value!, accountId, value!.Id)).ToArray();
        foreach (var expense in expenses) expense.HouseholdId = householdId;
        return store.InsertAsync(accountId, householdId, expenses, token);
    }

    public Task UpdateAsync(string accountId, Guid householdId, Guid expenseId, ExpenseInput input, CancellationToken token)
    {
        var expense = ExpenseMapping.Create(input, accountId, expenseId);
        expense.HouseholdId = householdId;
        return store.UpdateAsync(accountId, householdId, expense, token);
    }
    public Task DeleteAsync(string accountId, Guid householdId, Guid expenseId, CancellationToken token) => store.DeleteAsync(accountId, householdId, expenseId, token);
    public Task BudgetAsync(string accountId, Guid householdId, BudgetInput input, CancellationToken token)
    {
        if (!LedgerService.TryMonth(input.Month, out _) || input.Amount is { } amount && !Money.IsValid(amount, positive: true))
            throw new HouseholdProblem("Adj meg egy érvényes hónapot és pozitív forintösszeget.");
        return store.SetBudgetAsync(accountId, householdId, input.Month!, input.Amount.HasValue ? Money.ToMinor(input.Amount.Value) : null, token);
    }
}
