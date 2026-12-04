using Szamlazo.Domain.Entities;

namespace Szamlazo.Infrastructure.Documents;

internal sealed class PrivateOriginalFiles(string storage)
{
    private readonly string _root = Path.GetFullPath(Path.Combine(storage, "originals"));

    public async Task WriteAsync(StoredDocument document, ReadOnlyMemory<byte> bytes, CancellationToken token)
    {
        var path = PathFor(document);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using (var stream = new FileStream(path + ".partial", FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous))
            await stream.WriteAsync(bytes, token);
        token.ThrowIfCancellationRequested();
        File.Move(path + ".partial", path);
    }
    public void Delete(StoredDocument document)
    {
        var path = PathFor(document);
        DeleteIfPresent(path + ".partial");
        DeleteIfPresent(path);
    }
    internal string PathFor(StoredDocument document)
    {
        if (!OriginalFilePolicy.IsAllowedExtension(document.Extension)) throw new InvalidDataException("Érvénytelen tárolt fájltípus.");
        var id = document.Id.ToString("N");
        // Client filenames and account identifiers never participate in a filesystem path.
        return Path.Combine(_root, id[..2], id + document.Extension);
    }
    private static void DeleteIfPresent(string path)
    {
        try { File.Delete(path); }
        // A crash before directory/file creation still leaves a recoverable pending metadata row.
        catch (DirectoryNotFoundException) { }
    }
}
