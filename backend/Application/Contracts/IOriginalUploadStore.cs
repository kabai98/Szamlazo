using Szamlazo.Domain.Entities;

namespace Szamlazo.Application.Contracts;

public interface IOriginalUploadStore
{
    Task<StoredDocument> RetainAsync(string uploaderId, string filename, ReadOnlyMemory<byte> bytes, CancellationToken token);
    Task DiscardPendingAsync(string uploaderId, Guid id, CancellationToken token);
    Task<int> CleanupAsync(CancellationToken token);
}
