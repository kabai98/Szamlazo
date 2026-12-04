using Szamlazo.Application.Contracts;
using Szamlazo.Application.Dtos;
using Szamlazo.Domain.Entities;

namespace Szamlazo.Application.Importing;

public sealed class ImportService(IDocumentReader reader, IAccountSettingsStore settings, IOriginalUploadStore originals)
{
    public async Task<ImportPreview> PreviewAsync(string uploaderId, string filename, Stream stream, CancellationToken token)
    {
        var keep = (await settings.GetAsync(uploaderId, token))?.KeepOriginalFiles ?? false;
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, token)) != 0)
        {
            if (buffer.Length + read > StoredDocument.MaximumBytes) throw new InvalidDataException("A fájl legfeljebb 12 MB lehet.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), token);
        }
        if (buffer.Length == 0) throw new InvalidDataException("A fájl üres.");
        var bytes = buffer.GetBuffer().AsMemory(0, (int)buffer.Length);
        // A reader may close its input; retain an independent view of the bounded original buffer.
        using var input = new MemoryStream(buffer.GetBuffer(), 0, (int)buffer.Length, writable: false);
        var preview = await reader.ReadAsync(filename, input, token);
        if (!keep || preview.Rows.Count == 0) return preview;
        var document = await originals.RetainAsync(uploaderId, filename, bytes, token);
        return preview with
        {
            Rows = preview.Rows.Select(row => row with { StoredDocumentId = document.Id }).ToList(),
            Document = new RetainedDocumentDto(document.Id, document.OriginalName, document.SizeBytes)
        };
    }
    public Task DiscardAsync(string uploaderId, Guid id, CancellationToken token) => originals.DiscardPendingAsync(uploaderId, id, token);
}
