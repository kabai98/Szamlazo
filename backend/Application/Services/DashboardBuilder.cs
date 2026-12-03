using Szamlazo.Application.Dtos;
using Szamlazo.Domain;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Services;

internal static class DashboardBuilder
{
    public static DashboardDto Build(string month, DateOnly start, IReadOnlyList<Expense> current, long previous, long? budget)
    {
        var days = Enumerable.Range(0, DateTime.DaysInMonth(start.Year, start.Month))
            .GroupJoin(current, day => start.AddDays(day), expense => expense.Date,
                (day, group) => new DailySpending(day + 1, Money.FromMinor(group.Sum(expense => expense.AmountMinor))))
            .ToArray();

        var weekdays = Enumerable.Range(0, 7).Select(index =>
        {
            var weekday = (DayOfWeek)((index + 1) % 7);
            var matchingDays = days.Where(day => start.AddDays(day.Day - 1).DayOfWeek == weekday);
            return new WeekdaySpending(index, Math.Round(matchingDays.Average(day => day.Amount), 2));
        }).ToArray();

        var categories = current.GroupBy(expense => expense.Category)
            .Select(group => new CategorySpending(SpendingCategories.Label(group.Key),
                Money.FromMinor(group.Sum(expense => expense.AmountMinor))))
            .OrderByDescending(category => category.Amount)
            .ToArray();

        return new DashboardDto(month!, Money.FromMinor(current.Sum(expense => expense.AmountMinor)),
            Money.FromMinor(previous), budget.HasValue ? Money.FromMinor(budget.Value) : null, days, weekdays,
            categories, current.Select(ExpenseMapping.ToDto).ToArray());
    }
}
