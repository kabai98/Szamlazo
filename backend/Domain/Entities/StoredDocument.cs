using Szamlazo.Domain.Enums;

namespace Szamlazo.Domain.Entities;

public sealed class StoredDocument
{
    public const long MaximumBytes = 12 * 1024 * 1024;
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromHours(24);
    private StoredDocument() { }

    public StoredDocument(Guid id, string uploaderId, string originalName, string extension, string contentType,
        long sizeBytes, ExpenseSource source, DateTime createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Hiányzó fájlazonosító.");
        ArgumentException.ThrowIfNullOrWhiteSpace(uploaderId);
        if (originalName.Length is < 1 or > 255 || originalName.Any(char.IsControl)) throw new ArgumentException("Érvénytelen fájlnév.");
        if (sizeBytes is <= 0 or > MaximumBytes) throw new ArgumentOutOfRangeException(nameof(sizeBytes));
        if (source is not (ExpenseSource.Image or ExpenseSource.Pdf or ExpenseSource.Spreadsheet)) throw new ArgumentException("Érvénytelen dokumentumtípus.");
        Id = id; UploaderId = uploaderId; OriginalName = originalName; Extension = extension;
        ContentType = contentType; SizeBytes = sizeBytes; Source = source; CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = createdAtUtc.Add(PendingLifetime);
    }

    public Guid Id { get; private set; }
    public string UploaderId { get; private set; } = "";
    public string OriginalName { get; private set; } = "";
    public string Extension { get; private set; } = "";
    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public ExpenseSource Source { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public Guid? HouseholdId { get; private set; }
    public StoredDocumentState State { get; private set; }

    public void Attach(Guid? householdId, DateTime nowUtc)
    {
        if (State is not (StoredDocumentState.Pending or StoredDocumentState.Attached) || State == StoredDocumentState.Pending && nowUtc >= ExpiresAtUtc)
            throw new InvalidOperationException("Az ideiglenes fájl lejárt. Töltsd fel újra.");
        if (State == StoredDocumentState.Attached && HouseholdId != householdId)
            throw new InvalidOperationException("Az eredeti dokumentum már másik személyes vagy közös kiadáshoz tartozik.");
        HouseholdId = householdId;
        State = StoredDocumentState.Attached;
    }
    public void MarkDeleting() => State = StoredDocumentState.Deleting;
}
