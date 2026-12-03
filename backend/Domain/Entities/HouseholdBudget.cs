namespace Szamlazo.Domain.Entities;

public sealed class HouseholdBudget
{
    private HouseholdBudget() { }
    public HouseholdBudget(Guid householdId, string month, long amountMinor)
    {
        if (householdId == Guid.Empty) throw new ArgumentException("Hiányzó háztartásazonosító.");
        if (!DateOnly.TryParseExact(month + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var date) || date.Year is < 1900 or > 2099)
            throw new ArgumentException("Érvénytelen hónap.");
        HouseholdId = householdId;
        Month = month;
        ChangeAmount(amountMinor);
    }
    public Guid HouseholdId { get; private set; }
    public string Month { get; private set; } = "";
    public long AmountMinor { get; private set; }
    public void ChangeAmount(long amountMinor)
    {
        if (!Money.IsValid(Money.FromMinor(amountMinor), positive: true)) throw new ArgumentOutOfRangeException(nameof(amountMinor));
        AmountMinor = amountMinor;
    }
}
