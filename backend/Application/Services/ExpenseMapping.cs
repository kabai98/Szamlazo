using Szamlazo.Application.Dtos;
using Szamlazo.Domain;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;

namespace Szamlazo.Application.Services;

internal static class ExpenseMapping
{
    public static Expense Create(ExpenseInput input, string owner, Guid id)
    {
        var merchant = input.Merchant?.Trim();
        var category = SpendingCategories.FromLabel(input.Category);
        if (id == Guid.Empty || merchant is not { Length: > 0 and <= 160 } ||
            input.Date is not { Year: >= 1900 and <= 2099 } date ||
            input.Amount is not { } amount || !Money.IsValid(amount, positive: true) ||
            category is null || input.Source is not { } source || !Enum.IsDefined(source) ||
            input.Items is { Count: > 100 } || input.StoredDocumentId == Guid.Empty)
            throw InvalidExpense();

        var items = new List<ExpenseItem>();
        foreach (var item in input.Items ?? [])
        {
            var name = item?.Name?.Trim();
            if (name is not { Length: > 0 and <= 160 } || item?.Amount is not { } price || !ExpenseItemRules.IsValidAmount(price, item.Kind))
                throw InvalidExpense();

            if (item.Quantity is <= 0 or > 100000 || item.Unit is { Length: > 12 } ||
                item.UnitPrice is { } unitPrice && !Money.IsValid(unitPrice, positive: true))
                throw InvalidExpense();
            items.Add(new ExpenseItem { Name = name, AmountMinor = Money.ToMinor(price),
                Quantity = item.Quantity, Unit = item.Unit, UnitPrice = item.UnitPrice, Kind = item.Kind });
        }

        return new Expense
        {
            OwnerId = owner, Id = id, Merchant = merchant, Date = date, AmountMinor = Money.ToMinor(amount),
            Category = category.Value, Source = source, Items = items,
            PaymentMethod = input.PaymentMethod is { Length: <= 40 } ? input.PaymentMethod : null,
            TransactionTime = input.TransactionTime, StoredDocumentId = input.StoredDocumentId
        };
    }

    public static ExpenseDto ToDto(Expense expense) =>
        new(expense.Id, expense.Merchant, expense.Date, SpendingCategories.Label(expense.Category), expense.Source,
            Money.FromMinor(expense.AmountMinor), expense.Items.Select(item =>
                new ItemDto(item.Name, Money.FromMinor(item.AmountMinor), item.Quantity, item.Unit, item.UnitPrice, item.Kind)).ToArray(),
            expense.PaymentMethod, expense.TransactionTime, StoredDocumentId: expense.StoredDocumentId);

    private static LedgerRequestException InvalidExpense() => new(
        "Ellenőrizd a nevet, dátumot, kategóriát és a pozitív forintösszeget. A tételekhez is szükséges név és összeg.");
}
