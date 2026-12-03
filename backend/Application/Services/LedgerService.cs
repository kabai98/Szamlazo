using System.Globalization;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Domain;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Services;

public sealed class LedgerService(ILedgerStore store)
{
    public async Task<DashboardDto> GetDashboardAsync(string owner, string? month, CancellationToken token)
    {
        if (!TryMonth(month, out var start))
            throw new LedgerRequestException("A hónap formátuma ÉÉÉÉ-HH.");

        var current = await store.LoadMonthAsync(owner, start, start.AddMonths(1), token);
        var previous = await store.TotalAsync(owner, start.AddMonths(-1), start, token);
        var budget = await store.GetBudgetAsync(owner, month!, token);
        return DashboardBuilder.Build(month!, start, current, previous, budget);
    }

    public Task SaveExpensesAsync(string owner, List<ExpenseInput?>? input, CancellationToken token)
    {
        if (input is not { Count: > 0 and <= 200 })
            throw new LedgerRequestException("Egyszerre 1–200 kiadás menthető.");

        var expenses = new List<Expense>();
        var ids = new HashSet<Guid>();
        foreach (var row in input)
        {
            if (row is null || !ids.Add(row.Id))
                throw InvalidExpense();

            expenses.Add(ExpenseMapping.Create(row, owner, row.Id));
        }

        return store.InsertNewAsync(owner, expenses, token);
    }

    public async Task UpdateExpenseAsync(string owner, Guid id, ExpenseInput input, CancellationToken token)
    {
        var expense = ExpenseMapping.Create(input, owner, id);
        if (!await store.UpdateAsync(expense, token))
            throw LedgerRequestException.NotFound();
    }

    public async Task DeleteExpenseAsync(string owner, Guid id, CancellationToken token)
    {
        if (!await store.DeleteAsync(owner, id, token))
            throw LedgerRequestException.NotFound();
    }

    public Task SetBudgetAsync(string owner, BudgetInput input, CancellationToken token)
    {
        if (!TryMonth(input.Month, out _) || input.Amount is { } amount && !Money.IsValid(amount, positive: true))
            throw new LedgerRequestException("Adj meg egy érvényes hónapot és pozitív forintösszeget.");

        return store.SetBudgetAsync(owner, input.Month!, input.Amount.HasValue ? Money.ToMinor(input.Amount.Value) : null, token);
    }

    internal static bool TryMonth(string? month, out DateOnly start) =>
        DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out start)
            && start.Year is >= 1900 and <= 2099;

    private static LedgerRequestException InvalidExpense() => new(
        "Ellenőrizd a nevet, dátumot, kategóriát és a pozitív forintösszeget. A tételekhez is szükséges név és összeg.");
}
