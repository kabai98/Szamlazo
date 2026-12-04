using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain.Entities;

public sealed class AccountSettings
{
    private AccountSettings() { }

    public AccountSettings(string ownerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        OwnerId = ownerId;
    }

    public string OwnerId { get; private set; } = "";
    public SpendingCategory DefaultCategory { get; private set; } = SpendingCategory.Other;
    public StartPage StartPage { get; private set; } = StartPage.Overview;
    public bool KeepOriginalFiles { get; private set; }

    public void ChangePreferences(SpendingCategory defaultCategory, StartPage startPage, bool keepOriginalFiles = false)
    {
        if (!Enum.IsDefined(defaultCategory)) throw new ArgumentOutOfRangeException(nameof(defaultCategory));
        if (!Enum.IsDefined(startPage)) throw new ArgumentOutOfRangeException(nameof(startPage));
        DefaultCategory = defaultCategory;
        StartPage = startPage;
        KeepOriginalFiles = keepOriginalFiles;
    }
}
