using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Szamlazo.Application.Contracts;
using Szamlazo.Application.Services;
using Szamlazo.Domain.Entities;
using Szamlazo.Domain.Enums;
using Szamlazo.Infrastructure.Persistence;

namespace Szamlazo.Infrastructure.Documents;

internal sealed class EfOriginalUploadStore(LedgerDb db, PrivateOriginalFiles files, TimeProvider clock, ILogger<EfOriginalUploadStore> logger) : IOriginalUploadStore
{
    public async Task<StoredDocument> RetainAsync(string uploaderId, string filename, ReadOnlyMemory<byte> bytes, CancellationToken token)
    {
        if (bytes.Length <= 0 || bytes.Length > StoredDocument.MaximumBytes) throw new InvalidDataException("Egy legfeljebb 12 MB-os fájl őrizhető meg.");
        var type = OriginalFilePolicy.Inspect(filename, bytes.Span);
        var document = new StoredDocument(Guid.NewGuid(), uploaderId, type.Name, type.Extension, type.ContentType, bytes.Length, type.Source, clock.GetUtcNow().UtcDateTime);
        // Persist the pending row first so even a process crash during file writing is recoverable.
        db.StoredDocuments.Add(document);
        await db.SaveChangesAsync(token);
        try { await files.WriteAsync(document, bytes, token); return document; }
        catch (Exception exception)
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                document.MarkDeleting();
                await db.SaveChangesAsync(deadline.Token);
                await CompleteDeletionAsync(document, deadline.Token);
            }
            catch (Exception cleanup) { logger.LogWarning(cleanup, "Original document cleanup deferred for {DocumentId}", document.Id); }
            if (exception is IOException or UnauthorizedAccessException)
                throw new InvalidDataException("Az eredeti fájl megőrzése nem sikerült. Próbáld újra a feltöltést.", exception);
            throw;
        }
    }
    public async Task DiscardPendingAsync(string uploaderId, Guid id, CancellationToken token)
    {
        await using (var transaction = await db.Database.BeginTransactionAsync(token))
        {
            var document = await db.StoredDocuments.SingleOrDefaultAsync(value => value.Id == id && value.UploaderId == uploaderId, token)
                ?? throw new LedgerRequestException("Az ideiglenes fájl nem található.", missing: true);
            // A late cancel after a successfully committed save must never delete the attachment.
            if (document.State == StoredDocumentState.Attached) return;
            document.MarkDeleting();
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        var pending = await db.StoredDocuments.SingleOrDefaultAsync(value => value.Id == id, token);
        if (pending is not null) await CompleteDeletionAsync(pending, token);
    }
    public async Task<int> CleanupAsync(CancellationToken token)
    {
        List<StoredDocument> candidates;
        var now = clock.GetUtcNow().UtcDateTime;
        await using (var transaction = await db.Database.BeginTransactionAsync(token))
        {
            candidates = await db.StoredDocuments.Where(value => value.State == StoredDocumentState.Deleting ||
                value.State == StoredDocumentState.Pending && value.ExpiresAtUtc <= now ||
                value.State == StoredDocumentState.Attached && !db.Expenses.Any(expense => expense.StoredDocumentId == value.Id))
                .OrderBy(value => value.CreatedAtUtc).Take(100).ToListAsync(token);
            foreach (var document in candidates) document.MarkDeleting();
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
        }
        var deleted = 0;
        foreach (var document in candidates)
        {
            try { await CompleteDeletionAsync(document, token); deleted++; }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
            { logger.LogWarning(exception, "Cannot remove original document {DocumentId}; retrying later", document.Id); }
        }
        return deleted;
    }
    private async Task CompleteDeletionAsync(StoredDocument document, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        files.Delete(document);
        await db.StoredDocuments.Where(value => value.Id == document.Id && value.State == StoredDocumentState.Deleting)
            .ExecuteDeleteAsync(token);
        db.Entry(document).State = EntityState.Detached;
    }
}
