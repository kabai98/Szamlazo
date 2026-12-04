using Microsoft.EntityFrameworkCore;
using Szamlazo.Application.Services;
using Szamlazo.Domain.Entities;
using Szamlazo.Infrastructure.Persistence;

namespace Szamlazo.Infrastructure.Documents;

internal sealed class DocumentAttachmentRules(LedgerDb db, TimeProvider clock)
{
    public async Task AttachAsync(string uploaderId, Guid? householdId, IReadOnlyList<Expense> expenses, CancellationToken token)
    {
        var ids = expenses.Where(value => value.StoredDocumentId != null).Select(value => value.StoredDocumentId!.Value).Distinct().ToArray();
        if (ids.Length == 0) return;
        // Called inside the ledger write transaction, after household permission checks.
        var documents = await db.StoredDocuments.Where(value => ids.Contains(value.Id) && value.UploaderId == uploaderId).ToDictionaryAsync(value => value.Id, token);
        foreach (var id in ids)
        {
            if (!documents.TryGetValue(id, out var document) || expenses.Any(value => value.StoredDocumentId == id && value.Source != document.Source))
                throw new LedgerRequestException("Az eredeti fájl nem érhető el ehhez a feltöltéshez.");
            try { document.Attach(householdId, clock.GetUtcNow().UtcDateTime); }
            catch (InvalidOperationException exception) { throw new LedgerRequestException(exception.Message); }
        }
    }
}
